#!/usr/bin/env python3
"""Issue a private invitation for an explicitly selected existing application account."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import secrets
import subprocess
import uuid
from datetime import datetime, timezone
from urllib.parse import urlsplit


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--user-id', required=True, type=uuid.UUID)
    parser.add_argument('--database-container', default='domusmind-postgres')
    parser.add_argument('--client-config', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    if not re.fullmatch(r'[A-Za-z0-9][A-Za-z0-9_.-]*', args.database_container):
        parser.error('Invalid database container')
    config = json.loads(args.client_config.read_text())
    origin = config['origin'].rstrip('/')
    parsed = urlsplit(origin)
    if parsed.scheme != 'https' or parsed.path or parsed.query or parsed.fragment:
        parser.error('The private client handoff must contain an HTTPS origin')
    output = args.output.expanduser().resolve()
    output.parent.mkdir(parents=True, mode=0o700, exist_ok=True)
    # Reserve the protected receipt before modifying access; never overwrite another grant.
    descriptor = os.open(output, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600)
    token = secrets.token_hex(32).upper()
    digest = hashlib.sha256(token.encode()).hexdigest().upper()
    sql = f'''WITH issued AS (
INSERT INTO external_access_invitations ("UserId", "Email", "TokenHash", "ExpiresAtUtc", "Bootstrap")
SELECT "UserId", lower("Email"), '{digest}', now() + interval '2 days', false
FROM auth_users WHERE "UserId" = '{args.user_id}' AND NOT "IsDisabled" AND "ExternalSubject" IS NULL
ON CONFLICT ("UserId") DO UPDATE SET "Email" = EXCLUDED."Email", "TokenHash" = EXCLUDED."TokenHash",
"ExpiresAtUtc" = EXCLUDED."ExpiresAtUtc", "Bootstrap" = false
RETURNING "UserId", "Email", "ExpiresAtUtc") SELECT row_to_json(issued) FROM issued;'''
    try:
        result = subprocess.run(['docker', 'exec', '-i', args.database_container, 'sh', '-ec',
            'exec psql -X -qAt -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB"'],
            input=sql, text=True, capture_output=True, check=True)
        rows = [line for line in result.stdout.splitlines() if line.startswith('{')]
        if len(rows) != 1:
            raise RuntimeError('No unbound enabled account matched the exact user ID')
        receipt = json.loads(rows[0])
        receipt.update(link=origin + '/access#' + token, issuedByUid=os.getuid(),
                       issuedAtUtc=datetime.now(timezone.utc).isoformat())
        with os.fdopen(descriptor, 'w') as stream:
            descriptor = None
            json.dump(receipt, stream, indent=2)
        print('Private invitation written to:', output)
        print('Account binding and household permissions have not changed. Redeem only at cutover.')
    finally:
        if descriptor is not None:
            os.close(descriptor)
            output.unlink(missing_ok=True)


if __name__ == '__main__':
    try:
        main()
    except Exception as error:
        raise SystemExit('Invitation preparation failed: ' + type(error).__name__ + '; inspect the private host state.')
