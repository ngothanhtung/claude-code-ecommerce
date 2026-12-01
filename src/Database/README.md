# Optional static data (PostgreSQL)

Extra reference data that is not part of the EF seed. Run a script against the store database when
you need it, e.g. `psql "$DATABASE_URL" -f src/Database/StaticData-VN.sql`.

| Script | Content |
|---|---|
| `Countries.sql` | All countries (billing/shipping disabled; enable the ones you sell to in Admin > Countries). |
| `StaticData-VN.sql` | Vietnamese provinces and districts, plus a few vi-VN UI strings. |
| `StaticData-US.sql` | US states. |
| `StaticData-DefaultLocalization.sql` | en-US UI strings (the keys used by the storefront views). |

The scripts are idempotent: rows with an `Id` are upserted (`ON CONFLICT ("Id") DO UPDATE`), others are
skipped when they already exist, and identity sequences are moved past the inserted ids. Note that
`StaticData-VN.sql` reuses district ids 1 and 2 of the seed data for other districts, so run it on a
fresh database, before customers save addresses.

The upstream SQL Server/MySQL versions and the scripts for other countries were removed when the
project moved to PostgreSQL; they are in the git history before the F++ restructure.
