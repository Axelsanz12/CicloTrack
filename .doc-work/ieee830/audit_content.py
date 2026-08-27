from docx import Document

p = r"C:\Users\sanza\Desktop\HLchip\SeguimientoCiclos\Documentacion\Especificacion-Requerimientos-CicloTrack-IEEE830.docx"
d = Document(p)
text = "\n".join(x.text for x in d.paragraphs)
text += "\n" + "\n".join(c.text for table in d.tables for row in table.rows for c in row.cells)
print("chars", len(text))
print("placeholders", [x for x in ("[Completar]", "TODO", "XXXX") if x in text])
print("secret_markers", [x for x in ("Password=", "User Id=", "pwd=", "4Mw-") if x.lower() in text.lower()])
print("RF", sum(f"RF-{i:02d}" in text for i in range(1, 15)))
print("RNF", sum(f"RNF-{i:02d}" in text for i in range(1, 9)))
