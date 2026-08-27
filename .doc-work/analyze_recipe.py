from collections import defaultdict, Counter
from html.parser import HTMLParser
from pathlib import Path

SOURCE = Path(r"C:\Users\sanza\Downloads\RecetasGuias_26082026_1324.xls")


class TableParser(HTMLParser):
    def __init__(self):
        super().__init__()
        self.rows = []
        self.row = None
        self.cell = None

    def handle_starttag(self, tag, attrs):
        tag = tag.lower()
        if tag == "tr":
            self.row = []
        elif tag in ("td", "th") and self.row is not None:
            self.cell = []

    def handle_data(self, data):
        if self.cell is not None:
            self.cell.append(data)

    def handle_endtag(self, tag):
        tag = tag.lower()
        if tag in ("td", "th") and self.cell is not None:
            self.row.append("".join(self.cell).strip())
            self.cell = None
        elif tag == "tr" and self.row is not None:
            self.rows.append(self.row)
            self.row = None


parser = TableParser()
parser.feed(SOURCE.read_text(encoding="utf-8-sig", errors="replace"))
header = [x.strip() for x in parser.rows[0]]
rows = [dict(zip(header, row)) for row in parser.rows[1:] if any(x.strip() for x in row)]
client_col = next(x for x in header if x.strip().upper() == "CLIENTE")
fantasy_col = next(x for x in header if x.strip().upper().startswith("FANTASIA"))
order_col = next(x for x in header if x.strip().upper() == "NROPED")

pairs = Counter((r.get(client_col, "").strip(), r.get(fantasy_col, "").strip()) for r in rows)
codes = defaultdict(set)
fantasies = defaultdict(set)
for (code, fantasy), count in pairs.items():
    codes[code].add(fantasy)
    fantasies[fantasy.upper()].add(code)

print("headers:", header)
print("data_rows:", len(rows))
print("unique_orders:", len({r.get(order_col, "").strip() for r in rows}))
print("unique_client_codes:", len({c for c, _ in pairs if c}))
print("unique_code_fantasy_pairs:", len(pairs))
print("codes_with_multiple_fantasies:")
for code, names in sorted(codes.items()):
    if code and len(names) > 1:
        print(" ", code, sorted(names))
print("selected_rows:")
for (code, fantasy), count in sorted(pairs.items()):
    if "SCHMIDT" in fantasy.upper() or "MARTINEZ NICOLAS" in fantasy.upper() or code in {"504565", "504567"}:
        print(" ", code, fantasy, "rows=", count)
        for row in rows:
            if row.get(client_col, "").strip() == code:
                print("    order=", row.get(order_col, "").strip(),
                      "address=", row.get("Direccion", "").strip(),
                      "locality=", row.get("Localidad", "").strip(),
                      "postal=", row.get("CodPost", "").strip())
print("fantasies_with_multiple_codes_selected:")
for fantasy, found_codes in sorted(fantasies.items()):
    if ("SCHMIDT" in fantasy or "MARTINEZ NICOLAS" in fantasy) and len(found_codes) > 1:
        print(" ", fantasy, sorted(found_codes))
