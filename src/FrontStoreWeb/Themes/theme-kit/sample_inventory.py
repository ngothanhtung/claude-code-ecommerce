"""
Inventory part of the sample data sets (used by each theme's sample-data/build_sample_data.py).

A set describes its warehouses, suppliers, opening balances, stock documents (receipts, issues, transfers), stock
counts and combos; this module replays them in date order with the same rules as InventoryService (moving average
cost, reversal rows when a posted document is canceled, count differences against the snapshot taken at the start)
and writes the rows. So the sample ledger always adds up to the stocks, the documents/counts carry the costs the app
would have written, and the products' sellable cache (Product.StockQuantity) matches what the app computes.

Dates of documents and counts are relative to the moment the sample data is loaded (N days ago, store time), so the
stock report and the dashboards always have recent activity.
"""
from datetime import datetime
from decimal import ROUND_HALF_EVEN, Decimal
from zoneinfo import ZoneInfo

STORE_TZ = "Asia/Ho_Chi_Minh"

# Enums (Module.Inventory/Models)
OPENING, RECEIPT, ISSUE, TRANSFER_OUT, TRANSFER_IN, COUNT_ADJUSTMENT = 1, 10, 20, 30, 31, 60
DOC_RECEIPT, DOC_ISSUE, DOC_TRANSFER = 1, 2, 3
PURCHASE, OTHER_RECEIPT, DAMAGED, EXPIRED, INTERNAL_USE, RETURN_TO_SUPPLIER, GIFT, OTHER_ISSUE, TRANSFER = 10, 19, 20, 21, 22, 23, 24, 29, 30
DRAFT, PENDING, IN_TRANSIT, COMPLETED, CANCELLED = 10, 20, 25, 30, 40
COUNTING, COUNT_PENDING, COUNT_COMPLETED = 10, 20, 30
PREFIX = {DOC_RECEIPT: "PN", DOC_ISSUE: "PX", DOC_TRANSFER: "CK"}

WAREHOUSES = "t_vibecommerce_inventory_warehouses"
ADDRESSES = "t_vibecommerce_core_addresses"
SUPPLIERS = "t_vibecommerce_inventory_suppliers"
COMPONENTS = "t_vibecommerce_inventory_product_components"
DOCUMENTS = "t_vibecommerce_inventory_stock_documents"
DOCUMENT_ITEMS = "t_vibecommerce_inventory_stock_document_items"
COUNTS = "t_vibecommerce_inventory_stock_counts"
COUNT_ITEMS = "t_vibecommerce_inventory_stock_count_items"
STOCKS = "t_vibecommerce_inventory_stocks"
MOVEMENTS = "t_vibecommerce_inventory_stock_movements"

# Insert order of the tables this module fills (after the catalog: they reference products).
INSERT_TABLES = [SUPPLIERS, COMPONENTS, DOCUMENTS, DOCUMENT_ITEMS, COUNTS, COUNT_ITEMS, STOCKS, MOVEMENTS]

FOUR = Decimal("0.0001")
ADMIN = object()  # "written by the sample's admin account" (rows replayed from a database keep their own user, possibly none)


def r4(value):
    return Decimal(value).quantize(FOUR, rounding=ROUND_HALF_EVEN)


class Ago:
    """A moment N days before the sample data is loaded, at hh:mm store time."""

    def __init__(self, days, hour=9, minute=0):
        self.days, self.hour, self.minute = days, hour, minute

    def key(self):
        return (-self.days, self.hour, self.minute)

    def sql(self):
        return (f"((date_trunc('day', now() AT TIME ZONE '{STORE_TZ}') - interval '{self.days} days' "
                f"+ interval '{self.hour * 60 + self.minute} minutes') AT TIME ZONE '{STORE_TZ}')")

    def later(self, minutes):
        total = self.hour * 60 + self.minute + minutes
        return Ago(self.days, total // 60, total % 60)


class At:
    """A fixed moment (rows replayed from an existing database), ordered among the Ago moments."""

    def __init__(self, moment):
        self.moment = moment  # aware datetime

    def key(self):
        local = self.moment.astimezone(ZoneInfo(STORE_TZ))
        days = (datetime.now(ZoneInfo(STORE_TZ)).date() - local.date()).days
        return (-days, local.hour, local.minute, local.second, local.microsecond)

    def sql(self):
        return f"'{self.moment.isoformat()}'::timestamptz"


class Inventory:
    """Collects the inventory story of a sample set, then `build()` replays it and adds the rows."""

    def __init__(self, add, raw, boolean, opening_time, admin_id):
        self._add, self._raw, self._bool = add, raw, boolean
        self._opening_time = opening_time  # value rendered by the set script (its fixed sample timestamp)
        self._admin = admin_id
        self.warehouses = []      # (id, code, name, priority, active, address dict or None)
        self.suppliers = []
        self.components = {}      # combo id -> [(component id, units)]
        self.tracked = set()      # products with stock tracking (combo cache only counts tracked components)
        self._actions = []        # (time key, order, fn)
        self._min = {}            # (warehouse, product) -> reorder level
        self._stocks = {}         # (warehouse, product) -> [stock id, quantity, reserved, average cost]
        self._movements = 0
        self._documents = []
        self._counts = []
        self._ids = {}

    # -- master data ------------------------------------------------------------------------------------------------
    def warehouse(self, wid, code, name, priority, address=None, active=True):
        """Warehouse 1 is seeded by the migration: it is renamed, not inserted (its address is kept)."""
        self.warehouses.append((wid, code, name, priority, active, address))

    def supplier(self, sid, code, name, tax_code, contact, phone, email, address, note=None, active=True):
        self._add(SUPPLIERS, ["Id", "Code", "Name", "TaxCode", "ContactName", "Phone", "Email", "Address", "Note", "IsActive", "CreatedOn"],
                  [sid, code, name, tax_code, contact, phone, email, address, note, self._bool(active), self._raw(Ago(120).sql())])

    def combo(self, combo_id, parts):
        self.components[combo_id] = parts

    def min_quantity(self, warehouse_id, product_id, level):
        self._min[(warehouse_id, product_id)] = level

    # -- story ------------------------------------------------------------------------------------------------------
    def opening(self, warehouse_id, product_id, quantity, unit_cost):
        def run():
            self._move(None, warehouse_id, product_id, OPENING, quantity, unit_cost, False, ("system", None, "Số dư đầu kỳ"),
                       "Nhập kho dữ liệu mẫu", opening=True)
        self._schedule((-10_000, 0, 0), run)

    def document(self, doc_id, doc_type, reason, warehouse_id, day, items, status=COMPLETED, to_warehouse=None, supplier=None,
                 reference=None, note=None, received=None, cancelled=None, cancel_reason=None):
        """items: (product id, quantity, unit cost for receipts | None, line note | None).
        status: DRAFT / PENDING (nothing posted), IN_TRANSIT (transfer approved, not received), COMPLETED,
        CANCELLED (with `cancelled` = Ago: canceled after posting, by reversal rows; without: a draft dropped)."""
        number = f"{PREFIX[doc_type]}{doc_id:06d}"
        lines = [{"product": pid, "quantity": qty, "cost": r4(cost if cost is not None and doc_type == DOC_RECEIPT else 0), "note": line_note}
                 for pid, qty, cost, line_note in items]
        posted = status in (IN_TRANSIT, COMPLETED) or (status == CANCELLED and cancelled is not None)
        approved = day.later(90) if posted else None
        if doc_type == DOC_TRANSFER and status == COMPLETED and received is None:
            raise ValueError(f"{number}: a completed transfer needs its receive date")
        doc = {"id": doc_id, "number": number, "type": doc_type, "reason": reason, "status": status, "warehouse": warehouse_id,
               "to": to_warehouse, "supplier": supplier, "day": day, "reference": reference, "note": note, "lines": lines,
               "approved": approved, "received": received if doc_type == DOC_TRANSFER and posted else None,
               "cancelled": cancelled if status == CANCELLED else None, "cancel_reason": cancel_reason}
        self._documents.append(doc)
        source = ("stock-document", doc_id, number)
        if not posted:
            return

        def approve():
            for line in lines:
                if doc_type == DOC_RECEIPT:
                    self._move(approved, warehouse_id, line["product"], RECEIPT, line["quantity"], line["cost"], False, source, line["note"] or note)
                else:
                    line["cost"] = self._stock(warehouse_id, line["product"])[3]
                    kind = ISSUE if doc_type == DOC_ISSUE else TRANSFER_OUT
                    self._move(approved, warehouse_id, line["product"], kind, -line["quantity"], None, False, source, line["note"] or note)
        self._schedule(approved.key(), approve)

        if doc["received"] is not None:
            def receive():
                for line in lines:
                    self._move(doc["received"], to_warehouse, line["product"], TRANSFER_IN, line["quantity"], line["cost"], False, source, line["note"] or note)
            self._schedule(doc["received"].key(), receive)

        if doc["cancelled"] is not None:
            def cancel():
                why = f"Huỷ phiếu: {cancel_reason}"
                for line in lines:
                    if doc_type == DOC_RECEIPT:
                        self._move(cancelled, warehouse_id, line["product"], RECEIPT, -line["quantity"], line["cost"], True, source, why)
                    elif doc_type == DOC_ISSUE:
                        self._move(cancelled, warehouse_id, line["product"], ISSUE, line["quantity"], line["cost"], True, source, why)
                    else:
                        if doc["received"] is not None:
                            self._move(cancelled, to_warehouse, line["product"], TRANSFER_IN, -line["quantity"], line["cost"], True, source, why)
                        self._move(cancelled, warehouse_id, line["product"], TRANSFER_OUT, line["quantity"], line["cost"], True, source, why)
            self._schedule(cancelled.key(), cancel)

    def count(self, count_id, warehouse_id, started, products=None, differences=None, uncounted=(), status=COUNT_COMPLETED, completed=None, note=None):
        """products: what is counted (None = every product with stock in the warehouse when the count starts, as the
        admin's "count the whole warehouse"); differences: product id -> (counted − snapshot, line note | None);
        products in `uncounted` have no counted quantity yet (not adjusted); every other product was counted equal.
        status COUNTING / COUNT_PENDING / COUNT_COMPLETED (needs `completed`)."""
        number = f"KK{count_id:06d}"
        differences = differences or {}
        lines = []
        self._counts.append({"id": count_id, "number": number, "warehouse": warehouse_id, "status": status, "started": started,
                             "completed": completed if status == COUNT_COMPLETED else None, "note": note, "lines": lines})

        def snapshot():
            ids = products if products is not None else sorted(p for (w, p) in self._stocks if w == warehouse_id)
            for pid in ids:
                system = self._stock(warehouse_id, pid)[1]
                diff, line_note = differences.get(pid, (0, None))
                lines.append({"product": pid, "system": system, "counted": None if pid in uncounted else system + diff,
                              "note": line_note, "cost": r4(0)})
        self._schedule(started.key(), snapshot)
        if status != COUNT_COMPLETED:
            return

        def approve():
            for line in lines:
                if line["counted"] is None:
                    continue
                stock = self._stock(warehouse_id, line["product"])
                line["cost"] = stock[3]
                difference = line["counted"] - line["system"]
                if difference == 0:
                    continue
                change = max(difference, -stock[1])
                text = f"Đếm được {line['counted']}, sổ sách lúc bắt đầu {line['system']}" + (f": {line['note']}" if line["note"] else "")
                self._move(completed, warehouse_id, line["product"], COUNT_ADJUSTMENT, change, None, False, ("stock-count", count_id, number), text,
                           allow_below_reserved=True)
        self._schedule(completed.key(), approve)

    def order_row(self, when, warehouse_id, product_id, kind, reserved_change, source, order, note, created_by):
        """A hold / release row written from an order (replayed from an existing ledger, on-hand unchanged)."""
        self._schedule(when.key(), lambda: self._move(when, warehouse_id, product_id, kind, 0, None, False, source, note,
                                                      reserved_change=reserved_change, order=order, created_by=created_by))

    # -- replay -----------------------------------------------------------------------------------------------------
    def _schedule(self, key, fn):
        self._actions.append((key, len(self._actions), fn))

    def _stock(self, warehouse_id, product_id):
        key = (warehouse_id, product_id)
        if key not in self._stocks:
            self._stocks[key] = [len(self._stocks) + 1, 0, 0, r4(0)]
        return self._stocks[key]

    def _move(self, when, warehouse_id, product_id, kind, quantity, unit_cost, reversal, source, note, opening=False, reserved_change=0,
              order=(None, None, None), created_by=ADMIN, allow_below_reserved=False):
        """Same arithmetic and checks as StockBatch.Move."""
        if product_id in self.components:
            raise ValueError(f"combo {product_id} has no stock of its own")
        stock = self._stock(warehouse_id, product_id)
        _, on_hand, reserved_before, average = stock
        after = on_hand + quantity
        reserved = reserved_before + reserved_change
        if after < 0:
            raise ValueError(f"{source[2]}: warehouse {warehouse_id} has only {on_hand} of product {product_id}, cannot take {-quantity}")
        if reserved < 0:
            raise ValueError(f"{source[2]}: warehouse {warehouse_id} holds only {reserved_before} of product {product_id}")
        if quantity - reserved_change < 0 and after < reserved and not allow_below_reserved:
            raise ValueError(f"{source[2]}: warehouse {warehouse_id} has only {on_hand - reserved_before} of product {product_id} available")
        cost, new_average = average, average
        if quantity > 0:
            cost = r4(unit_cost) if unit_cost is not None else average
            new_average = cost if on_hand <= 0 else (on_hand * average + quantity * cost) / after
        elif quantity < 0 and unit_cost is not None:
            cost = r4(unit_cost)
            new_average = max(Decimal(0), (on_hand * average + quantity * cost) / after) if after > 0 else average
        stock[1], stock[2], stock[3] = after, reserved, r4(new_average)
        self._movements += 1
        created = self._opening_time if opening else self._raw(when.sql())
        self._add(MOVEMENTS,
                  ["Id", "CreatedOn", "WarehouseId", "ProductId", "Type", "IsReversal", "Quantity", "ReservedChange", "QuantityAfter",
                   "ReservedAfter", "UnitCost", "Value", "AverageCostAfter", "SourceType", "SourceId", "SourceNumber", "OrderId", "OrderItemId",
                   "BundleProductId", "CreatedById", "Note"],
                  [self._movements, created, warehouse_id, product_id, kind, self._bool(reversal), quantity, reserved_change, after, reserved,
                   self._dec(cost), self._dec(r4(quantity * cost)), self._dec(stock[3]), source[0], source[1], source[2], *order,
                   self._admin if created_by is ADMIN else created_by, note])

    def _dec(self, value):
        return self._raw(f"{r4(value):.4f}")

    def build(self):
        """Replays the story and adds the documents, counts, stocks and ledger rows."""
        for _key, _order, fn in sorted(self._actions, key=lambda a: (a[0], a[1])):
            fn()

        for combo_id, parts in self.components.items():
            for component_id, units in parts:
                if component_id in self.components:
                    raise ValueError("a combo cannot contain a combo")
                self._add(COMPONENTS, ["Id", "ProductId", "ComponentId", "Quantity"],
                          [self._next(COMPONENTS), combo_id, component_id, units])

        for doc in self._documents:
            day = doc["day"]
            self._add(DOCUMENTS,
                      ["Id", "Number", "Type", "Reason", "Status", "WarehouseId", "ToWarehouseId", "SupplierId", "DocumentDate", "Reference", "Note",
                       "CreatedById", "CreatedOn", "LatestUpdatedOn", "ApprovedById", "ApprovedOn", "ReceivedById", "ReceivedOn",
                       "CancelledById", "CancelledOn", "CancelReason"],
                      [doc["id"], doc["number"], doc["type"], doc["reason"], doc["status"], doc["warehouse"], doc["to"], doc["supplier"],
                       self._raw(Ago(day.days, 0).sql()), doc["reference"], doc["note"], self._admin, self._raw(day.sql()),
                       self._raw(self._latest(doc).sql()), self._admin if doc["approved"] else None, self._when(doc["approved"]),
                       self._admin if doc["received"] else None, self._when(doc["received"]),
                       self._admin if doc["status"] == CANCELLED else None,
                       self._when(doc["cancelled"] or (day.later(30) if doc["status"] == CANCELLED else None)), doc["cancel_reason"]])
            for line in doc["lines"]:
                self._add(DOCUMENT_ITEMS, ["Id", "StockDocumentId", "ProductId", "Quantity", "UnitCost", "Note"],
                          [self._next(DOCUMENT_ITEMS), doc["id"], line["product"], line["quantity"], self._dec(line["cost"]), line["note"]])

        for count in self._counts:
            latest = count["completed"] or count["started"].later(240)
            self._add(COUNTS, ["Id", "Number", "WarehouseId", "Status", "Note", "CreatedById", "CreatedOn", "LatestUpdatedOn", "CompletedById", "CompletedOn"],
                      [count["id"], count["number"], count["warehouse"], count["status"], count["note"], self._admin, self._raw(count["started"].sql()),
                       self._raw(latest.sql()), self._admin if count["completed"] else None, self._when(count["completed"])])
            for line in count["lines"]:
                self._add(COUNT_ITEMS, ["Id", "StockCountId", "ProductId", "SystemQuantity", "CountedQuantity", "UnitCost", "Note"],
                          [self._next(COUNT_ITEMS), count["id"], line["product"], line["system"], line["counted"], self._dec(line["cost"]), line["note"]])

        for (warehouse_id, product_id), (sid, quantity, reserved, average) in sorted(self._stocks.items(), key=lambda s: s[1][0]):
            self._add(STOCKS, ["Id", "ProductId", "WarehouseId", "Quantity", "ReservedQuantity", "AverageCost", "MinQuantity"],
                      [sid, product_id, warehouse_id, quantity, reserved, self._dec(average), self._min.get((warehouse_id, product_id), 0)])

    def _next(self, table):
        self._ids[table] = self._ids.get(table, 0) + 1
        return self._ids[table]

    def _when(self, ago):
        return self._raw(ago.sql()) if ago is not None else None

    @staticmethod
    def _latest(doc):
        moments = [m for m in (doc["day"], doc["approved"], doc["received"], doc["cancelled"]) if m is not None]
        return max(moments, key=lambda m: m.key())

    # -- results ----------------------------------------------------------------------------------------------------
    def sellable(self, product_id):
        """Product.StockQuantity as InventoryService computes it (available over active warehouses; combos: scarcest component)."""
        if product_id in self.components:
            parts = [(c, u) for c, u in self.components[product_id] if c in self.tracked]
            return min((max(0, self.sellable(c)) // u for c, u in parts), default=0)
        active = {w[0] for w in self.warehouses if w[4]}
        return sum(q - r for (w, p), (_sid, q, r, _a) in self._stocks.items() if p == product_id and w in active)

    def statements(self, q, table, text):
        """SQL run after the generic deletes: drops the non-vendor warehouses other than the seeded one and the
        suppliers, then writes the sample warehouses (each with its own address row)."""
        out = [
            f"DELETE FROM {table(SUPPLIERS)};",
            # Data-modifying CTE: the warehouse goes first, then its address (no other row uses a warehouse address).
            f"WITH w AS (DELETE FROM {table(WAREHOUSES)} WHERE {q('Id')} <> 1 AND {q('VendorId')} IS NULL RETURNING {q('AddressId')}) "
            f"DELETE FROM {table(ADDRESSES)} WHERE {q('Id')} IN (SELECT {q('AddressId')} FROM w);",
        ]
        for wid, code, name, priority, active, address in self.warehouses:
            flag = "true" if active else "false"
            if wid == 1:
                out.append(f"UPDATE {table(WAREHOUSES)} SET {q('Name')} = {text(name)}, {q('Code')} = {text(code)}, {q('Priority')} = {priority}, "
                           f"{q('IsActive')} = {flag} WHERE {q('Id')} = 1;")
                continue
            a = address
            district = a.get("district")
            out.append(
                f"WITH a AS (INSERT INTO {table(ADDRESSES)} ({q('ContactName')}, {q('Phone')}, {q('AddressLine1')}, {q('DistrictId')}, "
                f"{q('StateOrProvinceId')}, {q('CountryId')}) VALUES ({text(a['contact'])}, {text(a['phone'])}, {text(a['line1'])}, "
                f"{district if district else 'NULL'}, {a['province']}, 'VN') RETURNING {q('Id')}) "
                f"INSERT INTO {table(WAREHOUSES)} ({q('Id')}, {q('Name')}, {q('Code')}, {q('Priority')}, {q('IsActive')}, {q('AddressId')}, {q('VendorId')}) "
                f"SELECT {wid}, {text(name)}, {text(code)}, {priority}, {flag}, {q('Id')}, NULL FROM a;")
        out.append(f"SELECT pg_catalog.setval(pg_get_serial_sequence('{table(WAREHOUSES)}', 'Id'), (SELECT max({q('Id')}) FROM {table(WAREHOUSES)}), true);")
        return out
