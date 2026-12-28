#!/usr/bin/env python3
"""Prepare private, loopback-only OIDC qualification against a restored database copy."""
import argparse
import json
import os
from pathlib import Path
import secrets
import subprocess
from urllib.parse import urlsplit


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--image', required=True)
    p.add_argument('--database-image', required=True)
    p.add_argument('--proxy-image', required=True)
    p.add_argument('--identity-directory', type=Path, required=True)
    p.add_argument('--output', type=Path, required=True)
    args = p.parse_args()
    if not all('sha256:' in image for image in [args.image, args.database_image, args.proxy_image]):
        p.error('Use immutable local image IDs or registry digests')
    os.umask(0o077)
    directory = args.output.expanduser().resolve()
    directory.mkdir(mode=0o700, parents=True, exist_ok=True)
    if (directory/'compose.yml').exists():
        p.error('Candidate already prepared; preserve its state')
    identity = args.identity_directory.expanduser().resolve()
    client = json.loads((identity/'clients/domusmind-web.json').read_text())
    app_host, issuer_host = urlsplit(client['origin']).hostname, urlsplit(client['authority']).hostname
    if not app_host or not issuer_host or app_host == issuer_host:
        p.error('Distinct canonical application and provider hosts are required')
    password = secrets.token_hex(32)
    (directory/'db-password').write_text(password)
    (directory/'keys').mkdir(mode=0o700, exist_ok=True)
    (directory/'tls').mkdir(mode=0o700, exist_ok=True)
    (directory/'server.ext').write_text(f'subjectAltName=DNS:{app_host},DNS:{issuer_host}\nextendedKeyUsage=serverAuth\n')
    subprocess.run(['openssl','req','-new','-newkey','rsa:2048','-nodes','-keyout',str(directory/'tls/server.key'),
        '-out',str(directory/'server.csr'),'-subj','/CN=private-candidate'],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
    subprocess.run(['openssl','x509','-req','-in',str(directory/'server.csr'),'-CA',str(identity/'pki/ca.crt'),
        '-CAkey',str(identity/'pki/ca.key'),'-CAcreateserial','-out',str(directory/'tls/server.crt'),'-days','7',
        '-extfile',str(directory/'server.ext')],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
    environment = {
        'ASPNETCORE_ENVIRONMENT':'Production','Authentication__Mode':'oidc-bff',
        'Bff__Authority':client['authority'],'Bff__Origin':client['origin'],'Bff__ClientId':client['clientId'],
        'Bff__ClientSecret':client['clientSecret'],
        'ConnectionStrings__domusmind':f'Host=database;Database=domusmind;Username=domusmind_candidate;Password={password}',
        'Jwt__SigningKey':secrets.token_hex(32),'Jwt__Issuer':'candidate','Jwt__Audience':'candidate',
        'ReverseProxy__KnownProxies':'172.30.95.2','ReverseProxy__AllowedHosts':app_host,
        'SSL_CERT_FILE':'/trust/ca.crt','DataProtection__KeysPath':'/keys','BackgroundJobs__Enabled':'false',
        'Telegram__Enabled':'false','Mcp__OAuth__Enabled':'false','BootstrapAdmin__Enabled':'false',
    }
    (directory/'app.env').write_text('\n'.join(k+'='+v for k,v in environment.items())+'\n')
    nginx = '''worker_processes 1;
pid /tmp/nginx.pid;
error_log /dev/stderr warn;
events { worker_connections 128; }
http {
 access_log off; server_tokens off;
 client_body_temp_path /tmp/client; proxy_temp_path /tmp/proxy;
 fastcgi_temp_path /tmp/fastcgi; uwsgi_temp_path /tmp/uwsgi; scgi_temp_path /tmp/scgi;
 proxy_buffer_size 32k; proxy_buffers 8 32k; proxy_busy_buffers_size 64k;
 ssl_protocols TLSv1.2 TLSv1.3;
 ssl_certificate /tls/server.crt; ssl_certificate_key /tls/server.key;
 add_header X-Robots-Tag "noindex, nofollow, noarchive" always;
 add_header Referrer-Policy same-origin always;
 server { listen 8443 ssl default_server; listen 443 ssl default_server; server_name _; return 421; }
 server {
  listen 8443 ssl; listen 443 ssl; server_name @APP@;
  proxy_set_header Host @APP@; proxy_set_header X-Forwarded-Host @APP@;
  proxy_set_header X-Forwarded-Proto https; proxy_set_header X-Forwarded-For $remote_addr;
  proxy_set_header Forwarded "";
  proxy_http_version 1.1; proxy_set_header Connection "";
  proxy_buffering off; proxy_read_timeout 1800s;
  location / { proxy_pass http://app:8080; }
 }
 server {
  listen 8443 ssl; listen 443 ssl; server_name @ISSUER@;
  proxy_ssl_server_name on; proxy_ssl_name @ISSUER@;
  proxy_ssl_trusted_certificate /trust/ca.crt; proxy_ssl_verify on;
  proxy_set_header Host @ISSUER@;
  location / { proxy_pass https://household-identity-proxy-1:8443; }
 }
}
'''.replace('@APP@',app_host).replace('@ISSUER@',issuer_host)
    (directory/'nginx.conf').write_text(nginx)
    compose = {
        'name':'domusmind-identity-candidate',
        'services':{
            'database':{'image':args.database_image,'user':'1000:1000','environment':{
                'POSTGRES_USER':'domusmind_candidate','POSTGRES_DB':'domusmind','POSTGRES_PASSWORD_FILE':'/run/secrets/db-password'},
                'volumes':[str(directory/'db-password')+':/run/secrets/db-password:ro','candidate_database:/var/lib/postgresql/data'],
                'networks':['data'],'mem_limit':'512m','cpus':1.0},
            'app':{'image':args.image,'user':'1000:1000','env_file':[str(directory/'app.env')],
                'volumes':[str(directory/'keys')+':/keys',str(identity/'pki/ca.crt')+':/trust/ca.crt:ro'],
                'networks':{'data':{},'frontend':{'ipv4_address':'172.30.95.3'}},
                'cap_drop':['ALL'],'security_opt':['no-new-privileges:true'],
                'mem_limit':'768m','cpus':2.0,'read_only':True,'tmpfs':['/tmp:uid=1000,gid=1000,mode=0700']},
            'frontend':{'image':args.proxy_image,'user':'1000:1000','entrypoint':['nginx','-g','daemon off;'],
                'ports':['127.0.0.1:19445:8443'],
                'volumes':[str(directory/'nginx.conf')+':/etc/nginx/nginx.conf:ro',str(directory/'tls')+':/tls:ro',str(identity/'pki/ca.crt')+':/trust/ca.crt:ro'],
                'networks':{'frontend':{'ipv4_address':'172.30.95.2','aliases':[app_host,issuer_host]},'identity':{}},
                'cap_drop':['ALL'],'security_opt':['no-new-privileges:true'],'read_only':True,
                'tmpfs':['/tmp:uid=1000,gid=1000,mode=0700'],'mem_limit':'128m','cpus':0.5},
        },
        'networks':{'data':{'internal':True},'frontend':{'ipam':{'config':[{'subnet':'172.30.95.0/28'}]}},
            'identity':{'external':True,'name':'household-identity_proxy'}},
        'volumes':{'candidate_database':{}},
    }
    # The official database entrypoint initializes its volume before dropping to postgres.
    del compose['services']['database']['user']
    (directory/'compose.yml').write_text(json.dumps(compose,indent=2))
    print('Private candidate prepared; no live service, client or account changed.')


if __name__ == '__main__':
    main()
