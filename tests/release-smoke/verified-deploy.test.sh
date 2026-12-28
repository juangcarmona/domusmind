#!/usr/bin/env bash
set -Eeuo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
scratch=$(mktemp -d)
trap 'python3 -c "import shutil,sys; shutil.rmtree(sys.argv[1])" "$scratch"' EXIT
cd "$scratch"
export DOCKER_LOG="$scratch/docker.log"
export EXPECTED_COMMIT=0123456789abcdef0123456789abcdef01234567
export CORE_REF=ghcr.io/example/domusmind@sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa
export AGENTS_REF=ghcr.io/example/domusmind-agents@sha256:bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb

mkdir bin
export PATH="$scratch/bin:$PATH"
cat > bin/docker <<'MOCK'
#!/usr/bin/env bash
set -eu
printf '%s\n' "$*" >> "$DOCKER_LOG"
case "$1 $2" in
    'image inspect')
        if [[ $4 == *revision* ]]; then
            echo "${IMAGE_REVISION:-$EXPECTED_COMMIT}"
        elif [[ $5 == "$CORE_REF" ]]; then
            echo core-id
        else
            echo agents-id
        fi
        ;;
    'inspect --format')
        case "$4" in
            core) echo "core-id ${CORE_HEALTH:-healthy}" ;;
            agents) echo "agents-id healthy" ;;
            *) exit 99 ;;
        esac
        ;;
    'compose -f')
        case "$6" in
            config) test -f "$5" ;;
            up) test -f "$5" ;;
            ps)
                case "$8" in
                    domusmind) echo core ;;
                    agents-host) echo agents ;;
                    *) exit 99 ;;
                esac
                ;;
            *) exit 99 ;;
        esac
        ;;
    "pull $CORE_REF"|"pull $AGENTS_REF") ;;
    *) exit 99 ;;
esac
MOCK
cat > bin/curl <<'MOCK'
#!/usr/bin/env bash
echo "${HTTP_STATUS:-200}"
MOCK
chmod +x bin/*

deploy() {
    "$root/deploy/verified-deploy.sh" "$EXPECTED_COMMIT" "$CORE_REF" "$AGENTS_REF" https://example.test/api/system/ping -- -f docker-compose.yml
}

# Wrong revision is refused before making any change to the Compose project.
if IMAGE_REVISION=bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb deploy; then exit 1; fi
test ! -e verified-images.yml
! grep -q '^compose ' "$DOCKER_LOG"

# The wrong runtime state fails the deployment and keeps the selected pins.
if CORE_HEALTH=unhealthy deploy; then exit 1; fi
test -s verified-images.yml
grep -Fq "$AGENTS_REF" verified-images.yml

# The public proxy must report HTTP 200 without redirects.
if HTTP_STATUS=302 deploy; then exit 1; fi
deploy

# Other processes for the same installation cannot update it concurrently.
exec 8>.verified-deploy.lock
flock -n 8
if deploy; then exit 1; fi
