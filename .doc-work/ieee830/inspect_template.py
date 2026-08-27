from docx import Document

path = r"C:\Users\sanza\Desktop\HLchip\SeguimientoCiclos\.doc-work\ieee830\Modelo-IEEE830.docx"
doc = Document(path)

for index, paragraph in enumerate(doc.paragraphs):
    text = paragraph.text.replace("\t", " [TAB] ")
    if text.strip():
        print(f"P{index:03d} [{paragraph.style.name}] {text}")

for table_index, table in enumerate(doc.tables):
    print(f"TABLE {table_index}: {len(table.rows)}x{len(table.columns)}")
    for row_index, row in enumerate(table.rows):
        cells = [cell.text.replace("\n", " / ") for cell in row.cells]
        print(f"  R{row_index:02d}: " + " || ".join(cells))

for section_index, section in enumerate(doc.sections):
    for kind, container in (("HEADER", section.header), ("FOOTER", section.footer)):
        values = [p.text for p in container.paragraphs if p.text.strip()]
        if values:
            print(f"{kind} {section_index}: " + " | ".join(values))
