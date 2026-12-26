#!/usr/bin/env bash
# Backs up the RiftArena database from the running docker container to a .bak file on this machine.
# Usage: scripts/backup-db.sh [output-dir]   (default: backend-api/backups)
set -euo pipefail
umask 077 # backups hold emails and password hashes

container=riftarena-db
database=RiftArena
out_dir=${1:-"$(dirname "${BASH_SOURCE[0]}")/../backups"}
name="$database-$(date +%Y%m%d-%H%M%S).bak"
remote="/var/opt/mssql/data/$name"

if [[ "$(docker inspect -f '{{.State.Running}}' "$container" 2>/dev/null)" != true ]]; then
    echo "Container $container is not running. Start it with: docker compose start db" >&2
    exit 1
fi

mkdir -p "$out_dir"
out_dir=$(cd "$out_dir" && pwd)

# Always remove the copy inside the container; drop the local file too unless the copy completed.
partial="$out_dir/$name.partial"
trap 'docker exec "$container" rm -f "$remote" || true; rm -f "$partial"' EXIT

# The password is read from the container's own environment, so it never appears here.
# COPY_ONLY leaves any other backup chain alone; CHECKSUM + VERIFYONLY catch a damaged file.
docker exec -i "$container" bash -c '
    sqlcmd=/opt/mssql-tools18/bin/sqlcmd
    [ -x "$sqlcmd" ] || sqlcmd=/opt/mssql-tools/bin/sqlcmd
    SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" "$sqlcmd" -C -b -S localhost -U sa' <<SQL
BACKUP DATABASE [$database] TO DISK = N'$remote' WITH COPY_ONLY, COMPRESSION, CHECKSUM, INIT;
GO
RESTORE VERIFYONLY FROM DISK = N'$remote' WITH CHECKSUM;
GO
SQL

docker cp "$container:$remote" "$partial" >/dev/null
chmod 600 "$partial"
mv "$partial" "$out_dir/$name"

echo "Backup saved to $out_dir/$name ($(du -h "$out_dir/$name" | cut -f1))"
