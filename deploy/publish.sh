#!/usr/bin/env bash
# Builds the release artifacts for a Linux x64 server into ./artifacts (or the folder given as $1):
#   artifacts/backoffice  SimplCommerce.BackOfficeHost (API + admin app)
#   artifacts/frontstore  SimplCommerce.FrontStoreWeb (storefront)
#   artifacts/migrations  SimplCommerce.Migrations (applies EF migrations, run before starting the hosts)
set -euo pipefail
cd "$(dirname "$0")/.."
OUT="${1:-artifacts}"
RID="${RID:-linux-x64}"

(cd src/BackOffice/backoffice-web && npm ci && npm run build)

for project in src/BackOffice/SimplCommerce.BackOfficeHost:backoffice \
               src/FrontStore/SimplCommerce.FrontStoreWeb:frontstore \
               src/Core/SimplCommerce.Migrations:migrations; do
  path="${project%%:*}"; name="${project##*:}"
  dotnet publish "$path" -c Release -r "$RID" --self-contained false -o "$OUT/$name"
done

echo "Published to $OUT"
