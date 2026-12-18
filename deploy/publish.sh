#!/usr/bin/env bash
# Builds the release artifacts for a Linux x64 server into ./artifacts (or the folder given as $1):
#   artifacts/backoffice      VibeCommerce.BackOfficeApi
#   artifacts/backoffice-web  Static admin frontend
#   artifacts/frontstore  VibeCommerce.FrontStoreWeb (storefront)
#   artifacts/storeapi    VibeCommerce.FrontStoreApi (headless storefront API, /store/v1)
#   artifacts/posapi      VibeCommerce.FrontStorePosApi (cash register API, /pos/v1, for the desktop app src/FrontStorePos)
#   artifacts/migrations  VibeCommerce.Migrations (applies EF migrations, run before starting the hosts)
set -euo pipefail
cd "$(dirname "$0")/.."
OUT="${1:-artifacts}"
RID="${RID:-linux-x64}"
mkdir -p "$OUT"
OUT="$(cd "$OUT" && pwd)"

(cd src/BackOfficeWeb && npm ci && npm run build -- --outDir "$OUT/backoffice-web")

for project in src/BackOfficeApi/VibeCommerce.BackOfficeApi:backoffice \
               src/FrontStoreWeb/VibeCommerce.FrontStoreWeb:frontstore \
               src/FrontStoreApi/VibeCommerce.FrontStoreApi:storeapi \
               src/FrontStorePosApi/VibeCommerce.FrontStorePosApi:posapi \
               src/Core/VibeCommerce.Migrations:migrations; do
  path="${project%%:*}"; name="${project##*:}"
  dotnet publish "$path" -c Release -r "$RID" --self-contained false -o "$OUT/$name"
done

echo "Published to $OUT"
