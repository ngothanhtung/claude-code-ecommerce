#!/usr/bin/env python3
"""
One-off (December 2026): puts the inventory part of the sample data on a database that already holds a sample catalog
(GreenStore or FashionStore) and real orders, without "reset to sample data" (which deletes orders, customers'
returns, carts…).

What it does, in one transaction:
- deletes the stock ledger, stocks, stock documents, counts, combos, suppliers and the non-vendor warehouses other
  than the seeded one (stock reservations of orders are kept);
- adds the set's combo products (25, 26) when they are missing, and their photos to the media folder;
- writes the set's inventory story (theme-kit/sample_inventory.py: warehouses, suppliers, opening balances, documents,
  counts, reorder levels) and replays the holds already in the ledger (rows of type Reserve/Release, same orders,
  times and notes), so what is held for open orders does not change;
- refreshes Product.StockQuantity.

It refuses to run when the catalog is not the sample one or when the ledger holds anything else than opening
balances and holds (documents, counts, sales, returns…): those are real history that must not be rewritten.

Run (dev database in the docker container used by the project):
  python3 src/FrontStoreWeb/Themes/theme-kit/apply_inventory_sample.py              # writes the SQL only (dry run)
  python3 src/FrontStoreWeb/Themes/theme-kit/apply_inventory_sample.py --apply      # writes and runs it
Options: --psql "<command reading SQL on stdin>" (default: docker exec -i vibecommerce-server psql -U postgres -d vibe_fpp),
         --media-dir <Storage:LocalPath> (default: <repo>/.data/user-content), --out <file>.
"""
import argparse
import importlib.util
import shlex
import shutil
import subprocess
import sys
from datetime import datetime
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
REPO = HERE.parents[3]
sys.path.insert(0, str(HERE))
import sample_inventory as inv  # noqa: E402

SETS = {"FS": "FashionStore", "GS": "GreenStore"}
PRODUCTS = "t_vibecommerce_catalog_products"


def load_set(name):
    path = HERE.parent / f"VibeCommerce.Theme.{name}" / "sample-data" / "build_sample_data.py"
    spec = importlib.util.spec_from_file_location(f"sample_{name}", path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


class Db:
    def __init__(self, command):
        self.command = shlex.split(command)

    def rows(self, sql):
        out = subprocess.run(self.command + ["-At", "-F", "\x1f", "-v", "ON_ERROR_STOP=1"], input=sql, capture_output=True, text=True)
        if out.returncode != 0:
            sys.exit(f"query failed: {out.stderr.strip()}")
        return [line.split("\x1f") for line in out.stdout.splitlines() if line]

    def run(self, sql):
        out = subprocess.run(self.command + ["-v", "ON_ERROR_STOP=1", "-q"], input=sql, capture_output=True, text=True)
        if out.returncode != 0:
            sys.exit(f"SQL failed, nothing was changed (single transaction):\n{out.stderr.strip()}")
        return out.stdout


def none(value):
    return None if value == "" else value


def main():
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    parser.add_argument("--psql", default="docker exec -i vibecommerce-server psql -U postgres -d vibe_fpp")
    parser.add_argument("--media-dir", default=str(REPO / ".data" / "user-content"))
    parser.add_argument("--out", default="/tmp/vibe_inventory_sample.sql")
    parser.add_argument("--apply", action="store_true", help="run the SQL (otherwise only write it)")
    args = parser.parse_args()
    db = Db(args.psql)

    # -- which sample set, and is the catalog still the sample one? ----------------------------------------------------
    catalog = {int(r[0]): (r[1], r[2] == "t", r[3] == "t") for r in db.rows(f'SELECT "Id", "Sku", "StockTrackingIsEnabled", "IsDeleted" FROM "{PRODUCTS}";')}
    prefix = (catalog.get(1, ("",))[0] or "")[:2]
    if prefix not in SETS:
        sys.exit("Product 1 is not a sample product (SKU FS-001 or GS-001): this database does not hold a sample catalog.")
    name = SETS[prefix]
    sample = load_set(name)
    sample_rows, _ = sample.build_rows()
    cols, products = sample_rows[PRODUCTS]
    sku_col = cols.index("Sku")
    expected = {p[0]: p[sku_col] for p in products}
    combo_ids = {c[0] for c in sample.COMBOS}
    wrong = [pid for pid, sku in expected.items() if pid not in combo_ids and (pid not in catalog or catalog[pid][0] != sku)]
    wrong += [pid for pid in combo_ids if pid in catalog and catalog[pid][0] != expected[pid]]
    if wrong:
        sys.exit(f"Products {wrong[:10]} differ from the {name} sample catalog (id/SKU): not applying.")

    # -- the ledger may only hold opening balances and holds ------------------------------------------------------------
    other = db.rows('SELECT "Type", count(*) FROM t_vibecommerce_inventory_stock_movements WHERE "Type" NOT IN (1, 80, 81) GROUP BY 1;')
    documents = db.rows('SELECT (SELECT count(*) FROM t_vibecommerce_inventory_stock_documents), (SELECT count(*) FROM t_vibecommerce_inventory_stock_counts), '
                        '(SELECT count(*) FROM t_vibecommerce_inventory_warehouses WHERE "Id" <> 1 AND "VendorId" IS NULL);')[0]
    if other or documents != ["0", "0", "0"]:
        sys.exit(f"The ledger already has real history (movement types {other}, documents/counts/extra warehouses {documents}): not applying.")
    reserved_rows = db.rows('SELECT "WarehouseId", "ProductId", sum("Quantity") FROM t_vibecommerce_inventory_stock_reservations GROUP BY 1, 2;')
    held = {(int(w), int(p)): int(q) for w, p, q in reserved_rows if int(q)}
    if any(w != 1 for w, _p in held):
        sys.exit("Orders hold stock in other warehouses than warehouse 1: not applying.")
    holds = db.rows('SELECT "CreatedOn", "WarehouseId", "ProductId", "Type", "ReservedChange", "SourceType", "SourceId", "SourceNumber", "OrderId", '
                    '"OrderItemId", "BundleProductId", "CreatedById", "Note" FROM t_vibecommerce_inventory_stock_movements WHERE "Type" IN (80, 81) ORDER BY "Id";')

    # -- replay -------------------------------------------------------------------------------------------------------
    rows = {}

    def add(table, columns, values):
        rows.setdefault(table, (columns, []))[1].append(values)

    i = inv.Inventory(add, sample.Raw, sample.Bool, sample.Ts(), sample.ADMIN_ID)
    i.tracked.update(pid for pid, (_sku, tracked, deleted) in catalog.items() if tracked and not deleted)
    i.tracked.update(pid for pid in expected if pid not in catalog)  # combos added below track stock
    for pid, *_rest, parts in sample.COMBOS:
        i.combo(pid, parts)
    sample.inventory_story(i)
    for created, w, p, kind, change, source_type, source_id, number, order_id, item_id, bundle_id, user, note in holds:
        moment = datetime.fromisoformat(created.replace(" ", "T") + (":00" if created[-3] in "+-" else ""))
        i.order_row(inv.At(moment), int(w), int(p), int(kind), int(change), (source_type, int(source_id) if source_id else None, number),
                    tuple(int(x) if x else None for x in (order_id, item_id, bundle_id)), none(note), int(user) if user else None)
    i.build()
    replayed = {(w, p): r for (w, p), (_sid, _q, r, _a) in i._stocks.items() if r}
    if replayed != held:
        sys.exit(f"Replayed holds {replayed} do not match the order reservations {held}: not applying.")

    # -- SQL ------------------------------------------------------------------------------------------------------------
    d = sample.DIALECTS["postgres"]
    q, table = d["q"], d["table"]

    def value(v):
        return sample.render(v, d, "postgres")

    out = ["BEGIN;"]
    for t in [inv.MOVEMENTS, inv.DOCUMENT_ITEMS, inv.DOCUMENTS, inv.COUNT_ITEMS, inv.COUNTS, inv.COMPONENTS, inv.STOCKS]:
        out.append(f"DELETE FROM {table(t)};")
    out.extend(i.statements(q, table, value))

    # Combo products (with their own photo, slug, categories) when missing.
    media_cols, media_rows = sample_rows["t_vibecommerce_core_media"]
    media_files = {m[0]: m[media_cols.index("FileName")] for m in media_rows}
    for combo in sample.COMBOS:
        pid, file = combo[0], combo[3][0]
        missing = f"NOT EXISTS (SELECT 1 FROM {table(PRODUCTS)} WHERE {q('Id')} = {pid})"
        media_id = f"(SELECT max({q('Id')}) FROM {table('t_vibecommerce_core_media')} WHERE {q('FileName')} = {value(file)})"
        out.append(f"INSERT INTO {table('t_vibecommerce_core_media')} ({q('Caption')}, {q('FileSize')}, {q('FileName')}, {q('MediaType')}) "
                   f"SELECT NULL, 0, {value(file)}, 1 WHERE {missing};")
        product = next(p for p in products if p[0] == pid)
        values = [sample.Raw(media_id) if c == "ThumbnailImageId" else v for c, v in zip(cols, product)]
        out.append(f"INSERT INTO {table(PRODUCTS)} ({', '.join(q(c) for c in cols)}) SELECT {', '.join(value(v) for v in values)} WHERE {missing};")
        for t, link in (("t_vibecommerce_core_entities", "EntityId"), ("t_vibecommerce_catalog_product_categories", "ProductId"),
                        ("t_vibecommerce_catalog_product_media", "ProductId"), ("t_vibecommerce_catalog_product_price_histories", "ProductId")):
            t_cols, t_rows = sample_rows[t]
            for r in t_rows:
                record = dict(zip(t_cols, r))
                if record[link] != pid or (t == "t_vibecommerce_core_entities" and record["EntityTypeId"] != "Product"):
                    continue
                if t == "t_vibecommerce_catalog_product_media":
                    assert media_files[record["MediaId"]] == file
                    record["MediaId"] = sample.Raw(media_id)
                del record["Id"]
                guard = f"NOT EXISTS (SELECT 1 FROM {table(t)} WHERE {q(link)} = {pid}" + (f" AND {q('EntityTypeId')} = 'Product'" if link == "EntityId" else "") + \
                        (f" AND {q('CategoryId')} = {record['CategoryId']}" if "CategoryId" in record else "") + ")"
                out.append(f"INSERT INTO {table(t)} ({', '.join(q(c) for c in record)}) SELECT {', '.join(value(v) for v in record.values())} WHERE {guard};")

    for t in inv.INSERT_TABLES:
        t_cols, t_rows = rows[t]
        for r in t_rows:
            out.append(f"INSERT INTO {table(t)} ({', '.join(q(c) for c in t_cols)}) VALUES ({', '.join(value(v) for v in r)});")
        out.append(f"SELECT pg_catalog.setval(pg_get_serial_sequence('{table(t)}', 'Id'), (SELECT max({q('Id')}) FROM {table(t)}), true);")
    for pid in sorted(expected):
        out.append(f"UPDATE {table(PRODUCTS)} SET {q('StockQuantity')} = {i.sellable(pid)} WHERE {q('Id')} = {pid};")
    out.append("COMMIT;")

    Path(args.out).write_text("\n".join(out) + "\n", encoding="utf-8")
    print(f"{name}: {len(rows[inv.MOVEMENTS][1])} ledger rows ({len(holds)} holds replayed), {len(rows[inv.DOCUMENTS][1])} documents, "
          f"{len(rows[inv.COUNTS][1])} counts, {len(rows[inv.STOCKS][1])} stocks -> {args.out}")
    if not args.apply:
        print("dry run: nothing changed (add --apply to run it)")
        return

    media_dir = Path(args.media_dir)
    images = sample.IMAGES_SRC
    for combo in sample.COMBOS:
        file, source = combo[3]
        if media_dir.is_dir() and not (media_dir / file).exists():
            shutil.copyfile(images / source, media_dir / file)
    if not media_dir.is_dir():
        print(f"media folder {media_dir} not found: copy the combo photos there yourself ({', '.join(c[3][0] for c in sample.COMBOS)})")
    db.run(Path(args.out).read_text(encoding="utf-8"))
    print("applied")


if __name__ == "__main__":
    main()
