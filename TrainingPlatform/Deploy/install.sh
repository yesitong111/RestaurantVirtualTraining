#!/usr/bin/env bash
# Fresh dedicated host. Run from the unpacked release directory.
set -euo pipefail
umask 077
cd "$(dirname "$0")"
domain=${1:-}
if [[ $EUID != 0 || ! $domain =~ ^[a-zA-Z0-9][-a-zA-Z0-9.]*\.[a-zA-Z]{2,}$ ]]; then
    echo "Usage: sudo bash install.sh training.example.com" >&2
    exit 1
fi
for tool in mysql dotnet caddy openssl systemctl curl; do command -v "$tool" >/dev/null; done
dotnet --list-runtimes | grep -F 'Microsoft.AspNetCore.App 10.' >/dev/null
for file in app/Training.Api.dll app/wwwroot/index.html app/Lessons.json app/schema.sql pingge.service Caddyfile; do
    test -f "$file"
done
for path in /etc/pingge.env /opt/pingge /var/lib/pingge /etc/systemd/system/pingge.service /etc/caddy/Caddyfile.before-pingge; do
    if [[ -e $path ]]; then echo "Already installed: $path" >&2; exit 1; fi
done
test -f /etc/caddy/Caddyfile
test -x /usr/bin/dotnet
systemctl start mysql
test -z "$(mysql -N -e "SHOW DATABASES LIKE 'pingge'")"
PINGGE_HOST="$domain" caddy validate --config "$PWD/Caddyfile" --adapter caddyfile
bind=$(mysql -N -e 'SELECT @@bind_address')
if [[ $bind != 127.0.0.1 ]]; then echo 'Configure MySQL loopback first' >&2; exit 1; fi
db_password=$(openssl rand -hex 24)
admin_password=$(openssl rand -hex 24)
mysql <<SQL
CREATE DATABASE pingge CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER 'pingge_app'@'127.0.0.1' IDENTIFIED BY '$db_password';
GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, REFERENCES ON pingge.* TO 'pingge_app'@'127.0.0.1';
SQL
cat > /etc/pingge.env <<ENV
PINGGE_HOST=$domain
PINGGE_DB="Server=127.0.0.1;Port=3306;Database=pingge;User ID=pingge_app;Password=$db_password"
PINGGE_INITIAL=$admin_password
ENV
id pingge >/dev/null 2>&1 || useradd --system --user-group --no-create-home --shell /usr/sbin/nologin pingge
install -d -m 755 /opt/pingge
cp -R app/. /opt/pingge/
chown -R root:pingge /opt/pingge
chmod -R u=rwX,g=rX,o= /opt/pingge
install -m 644 pingge.service /etc/systemd/system/pingge.service
systemctl daemon-reload
systemctl enable --now pingge
curl --fail --silent --show-error --retry 10 --retry-connrefused --retry-delay 2 \
    -H "Host: $domain" -H 'X-Forwarded-Proto: https' http://127.0.0.1:5186/api/health
install -d -m 755 /etc/systemd/system/caddy.service.d
printf '[Service]\nEnvironment=PINGGE_HOST=%s\n' "$domain" > /etc/systemd/system/caddy.service.d/pingge.conf
cp -p /etc/caddy/Caddyfile /etc/caddy/Caddyfile.before-pingge
install -m 644 Caddyfile /etc/caddy/Caddyfile
systemctl daemon-reload
systemctl enable caddy
systemctl restart caddy
echo "Check https://$domain/api/health"
