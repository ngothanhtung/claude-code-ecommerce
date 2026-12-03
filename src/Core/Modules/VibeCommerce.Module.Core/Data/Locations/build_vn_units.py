#!/usr/bin/env python3
"""Builds vn-units.json (34 provinces + wards/communes of Viet Nam) for LocationSeed.

Source: the PostgreSQL import script of the Vietnamese Provinces Database
(https://github.com/thanglequoc/vietnamese-provinces-database), file postgres_ImportData_vn_units.sql.
When a new decree changes the administrative units, download the new release and run:

    python3 build_vn_units.py <path>/postgres_ImportData_vn_units.sql

Ids in the database are the official codes (province "01" -> 1, ward "00004" -> 4), so they are
the same on every installation. Provinces go to StateOrProvince, wards/communes to District.
"""
import json
import re
import sys
from pathlib import Path

TUPLE = re.compile(r"\(((?:'(?:[^']|'')*'|[^'()])*)\)")
FIELD = re.compile(r"'((?:[^']|'')*)'|([^,\s]+)")


def rows(sql: str, table: str):
    for statement in re.findall(rf"INSERT INTO {table}\(([^)]*)\) VALUES(.*?);\s*$", sql, re.S | re.M):
        columns = [c.strip() for c in statement[0].split(",")]
        for values in TUPLE.findall(statement[1]):
            fields = [q.replace("''", "'") if q or b is None or b == "" else (None if b == "NULL" else b)
                      for q, b in FIELD.findall(values)]
            yield dict(zip(columns, fields))


def main(source: str):
    sql = Path(source).read_text(encoding="utf-8")
    units = {int(u["id"]): u["short_name"] for u in rows(sql, "administrative_units")}
    meta = next(rows(sql, "vn_provinces_metadata"))
    provinces = [{"Code": p["code"], "Name": p["name"], "Type": units[int(p["administrative_unit_id"])]}
                 for p in rows(sql, "provinces")]
    wards = [{"Code": w["code"], "Name": w["name"], "Type": units[int(w["administrative_unit_id"])],
              "Province": w["province_code"]}
             for w in rows(sql, "wards")]
    target = Path(__file__).with_name("vn-units.json")
    target.write_text(
        "{\n"
        f'"Version": {json.dumps(meta["dataset_version"])},\n'
        f'"Decree": {json.dumps(meta["latest_decree"], ensure_ascii=False)},\n'
        f'"Provinces": [\n{record_lines(provinces)}\n],\n'
        f'"Wards": [\n{record_lines(wards)}\n]\n'
        "}\n",
        encoding="utf-8")
    print(f"{target.name}: {len(provinces)} provinces, {len(wards)} wards ({meta['dataset_version']}, {meta['latest_decree']})")


def record_lines(records):
    """One record per line, so dataset updates give readable diffs."""
    return ",\n".join(json.dumps(r, ensure_ascii=False) for r in records)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    main(sys.argv[1])
