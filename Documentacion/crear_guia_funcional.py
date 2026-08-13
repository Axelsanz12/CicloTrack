from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.enum.style import WD_STYLE_TYPE
from docx.enum.section import WD_SECTION
from pathlib import Path

OUT = Path(__file__).resolve().parent / "Guia_funcional_Seguimiento_de_Ciclos.docx"

NAVY = "1F2D3D"
ORANGE = "F28C1B"
BLUE = "2E74B5"
INK = "24364B"
MUTED = "66788A"
LIGHT_BLUE = "E8EEF5"
LIGHT_ORANGE = "FFF3E5"
LIGHT_GREEN = "EAF6F0"
LIGHT_GRAY = "F2F4F7"
WHITE = "FFFFFF"


def set_cell_shading(cell, color):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = tc_pr.find(qn("w:shd"))
    if shd is None:
        shd = OxmlElement("w:shd")
        tc_pr.append(shd)
    shd.set(qn("w:fill"), color)


def set_cell_margins(cell, top=80, start=120, bottom=80, end=120):
    tc = cell._tc
    tc_pr = tc.get_or_add_tcPr()
    tc_mar = tc_pr.first_child_found_in("w:tcMar")
    if tc_mar is None:
        tc_mar = OxmlElement("w:tcMar")
        tc_pr.append(tc_mar)
    for side, value in (("top", top), ("start", start), ("bottom", bottom), ("end", end)):
        node = tc_mar.find(qn(f"w:{side}"))
        if node is None:
            node = OxmlElement(f"w:{side}")
            tc_mar.append(node)
        node.set(qn("w:w"), str(value))
        node.set(qn("w:type"), "dxa")


def set_table_geometry(table, widths):
    table.autofit = False
    table.alignment = WD_TABLE_ALIGNMENT.LEFT
    tbl_pr = table._tbl.tblPr
    tbl_w = tbl_pr.first_child_found_in("w:tblW")
    if tbl_w is None:
        tbl_w = OxmlElement("w:tblW")
        tbl_pr.append(tbl_w)
    tbl_w.set(qn("w:w"), "9360")
    tbl_w.set(qn("w:type"), "dxa")
    tbl_ind = tbl_pr.first_child_found_in("w:tblInd")
    if tbl_ind is None:
        tbl_ind = OxmlElement("w:tblInd")
        tbl_pr.append(tbl_ind)
    tbl_ind.set(qn("w:w"), "120")
    tbl_ind.set(qn("w:type"), "dxa")

    grid = table._tbl.tblGrid
    for gc, width in zip(grid.gridCol_lst, widths):
        gc.set(qn("w:w"), str(width))
    for row in table.rows:
        for cell, width in zip(row.cells, widths):
            tc_w = cell._tc.tcPr.tcW
            tc_w.set(qn("w:w"), str(width))
            tc_w.set(qn("w:type"), "dxa")
            set_cell_margins(cell)
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER


def set_repeat_table_header(row):
    tr_pr = row._tr.get_or_add_trPr()
    tbl_header = OxmlElement("w:tblHeader")
    tbl_header.set(qn("w:val"), "true")
    tr_pr.append(tbl_header)


def set_run(run, size=11, color=INK, bold=None, italic=None):
    run.font.name = "Calibri"
    run._element.rPr.rFonts.set(qn("w:ascii"), "Calibri")
    run._element.rPr.rFonts.set(qn("w:hAnsi"), "Calibri")
    run.font.size = Pt(size)
    run.font.color.rgb = RGBColor.from_string(color)
    if bold is not None:
        run.bold = bold
    if italic is not None:
        run.italic = italic


def text_in_cell(cell, text, size=10.5, color=INK, bold=False, alignment=WD_ALIGN_PARAGRAPH.LEFT):
    p = cell.paragraphs[0]
    p.alignment = alignment
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.1
    r = p.add_run(text)
    set_run(r, size=size, color=color, bold=bold)


def add_paragraph(doc, text="", style="Normal", after=6, before=0, color=INK, size=11, bold=False, italic=False, align=None):
    p = doc.add_paragraph(style=style)
    p.paragraph_format.space_after = Pt(after)
    p.paragraph_format.space_before = Pt(before)
    p.paragraph_format.line_spacing = 1.10
    if align is not None:
        p.alignment = align
    r = p.add_run(text)
    set_run(r, size=size, color=color, bold=bold, italic=italic)
    return p


def add_bullet(doc, text):
    p = doc.add_paragraph(style="List Bullet")
    p.paragraph_format.space_after = Pt(5)
    p.paragraph_format.line_spacing = 1.167
    r = p.add_run(text)
    set_run(r, size=10.7)
    return p


def add_numbered(doc, text):
    p = doc.add_paragraph(style="List Number")
    p.paragraph_format.space_after = Pt(5)
    p.paragraph_format.line_spacing = 1.167
    r = p.add_run(text)
    set_run(r, size=10.7)
    return p


def add_heading(doc, text, level=1):
    p = doc.add_paragraph(style=f"Heading {level}")
    r = p.add_run(text)
    set_run(r, size={1: 16, 2: 13, 3: 12}[level], color=BLUE if level < 3 else NAVY, bold=True)
    return p


def add_note_box(doc, label, text, fill=LIGHT_ORANGE, label_color=ORANGE):
    table = doc.add_table(rows=1, cols=1)
    set_table_geometry(table, [9360])
    cell = table.cell(0, 0)
    set_cell_shading(cell, fill)
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.13
    r = p.add_run(label + "  ")
    set_run(r, size=10.7, color=label_color, bold=True)
    r = p.add_run(text)
    set_run(r, size=10.7, color=INK)
    doc.add_paragraph().paragraph_format.space_after = Pt(1)


def add_section_break(doc):
    doc.add_page_break()


def configure_document(doc):
    sec = doc.sections[0]
    sec.top_margin = Inches(0.85)
    sec.bottom_margin = Inches(0.75)
    sec.left_margin = Inches(0.85)
    sec.right_margin = Inches(0.85)
    sec.header_distance = Inches(0.35)
    sec.footer_distance = Inches(0.35)

    styles = doc.styles
    normal = styles["Normal"]
    normal.font.name = "Calibri"
    normal._element.rPr.rFonts.set(qn("w:ascii"), "Calibri")
    normal._element.rPr.rFonts.set(qn("w:hAnsi"), "Calibri")
    normal.font.size = Pt(11)
    normal.font.color.rgb = RGBColor.from_string(INK)
    normal.paragraph_format.space_after = Pt(6)
    normal.paragraph_format.line_spacing = 1.10

    for level, size, before, after, color in ((1, 16, 16, 8, BLUE), (2, 13, 12, 6, BLUE), (3, 12, 8, 4, NAVY)):
        s = styles[f"Heading {level}"]
        s.font.name = "Calibri"
        s._element.rPr.rFonts.set(qn("w:ascii"), "Calibri")
        s._element.rPr.rFonts.set(qn("w:hAnsi"), "Calibri")
        s.font.size = Pt(size)
        s.font.bold = True
        s.font.color.rgb = RGBColor.from_string(color)
        s.paragraph_format.space_before = Pt(before)
        s.paragraph_format.space_after = Pt(after)
        s.paragraph_format.keep_with_next = True

    # Styling list paragraphs explicitly keeps the guide predictable in Word and LibreOffice.
    for name in ("List Bullet", "List Number"):
        s = styles[name]
        s.font.name = "Calibri"
        s._element.rPr.rFonts.set(qn("w:ascii"), "Calibri")
        s._element.rPr.rFonts.set(qn("w:hAnsi"), "Calibri")
        s.font.size = Pt(10.7)

    header = sec.header
    p = header.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    p.paragraph_format.space_after = Pt(0)
    r = p.add_run("SEGUIMIENTO DE CICLOS  |  GUÍA FUNCIONAL")
    set_run(r, size=8.5, color=MUTED, bold=True)

    footer = sec.footer
    p = footer.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_after = Pt(0)
    r = p.add_run("Documento de apoyo para presentación · Agosto 2026")
    set_run(r, size=8.5, color=MUTED)


def build():
    doc = Document()
    configure_document(doc)

    # Cover / editorial header
    add_paragraph(doc, "GESTIÓN OPERATIVA", after=4, color=ORANGE, size=10.5, bold=True, align=WD_ALIGN_PARAGRAPH.CENTER)
    add_paragraph(doc, "Seguimiento de Ciclos", after=4, color=NAVY, size=29, bold=True, align=WD_ALIGN_PARAGRAPH.CENTER)
    add_paragraph(doc, "Guía funcional para presentar la solución", after=18, color=MUTED, size=14, align=WD_ALIGN_PARAGRAPH.CENTER)
    add_note_box(doc, "IDEA CENTRAL", "Centralizar la planificación, las bajadas de pedidos y el seguimiento diario de los programas Beta y Austral en una única aplicación web.", fill=LIGHT_BLUE, label_color=BLUE)

    meta = doc.add_table(rows=3, cols=2)
    set_table_geometry(meta, [2700, 6660])
    pairs = [
        ("Objetivo", "Ordenar y monitorear pedidos por ciclo, fecha, prioridad y estado logístico."),
        ("Alcance", "Programas Beta y Austral; planificación, recetas/pedidos, seguimiento, replanificación y exportación."),
        ("Audiencia", "Administración, planificación, analistas y equipos operativos."),
    ]
    for row, (label, value) in zip(meta.rows, pairs):
        set_cell_shading(row.cells[0], LIGHT_GRAY)
        text_in_cell(row.cells[0], label, bold=True, color=NAVY)
        text_in_cell(row.cells[1], value)

    add_heading(doc, "1. ¿Qué problema resuelve?", 1)
    add_paragraph(doc, "La operación recibe planificaciones y bajadas de pedidos en archivos Excel. Antes, la información quedaba repartida y era difícil saber qué pedidos correspondían a cada día, cuáles ya tenían remito o entrega y cuándo era necesario reordenar el trabajo.")
    add_paragraph(doc, "Seguimiento de Ciclos transforma esos archivos en una vista operativa única. Cada ciclo conserva su planificación, sus pedidos importados y los estados logísticos para que la consulta no dependa de volver a cargar el Excel.")

    add_heading(doc, "2. Usuarios y permisos", 1)
    roles = doc.add_table(rows=1, cols=3)
    set_table_geometry(roles, [1850, 3750, 3760])
    for cell, value in zip(roles.rows[0].cells, ["Perfil", "Puede hacer", "No puede hacer"]):
        set_cell_shading(cell, NAVY)
        text_in_cell(cell, value, size=10.5, color=WHITE, bold=True, alignment=WD_ALIGN_PARAGRAPH.CENTER)
    set_repeat_table_header(roles.rows[0])
    for row_values in [
        ("Administrador", "Crear ciclos, importar planificación, importar pedidos/recetas, replanificar, consultar y exportar.", "—"),
        ("Invitado / Analista", "Importar la bajada de pedidos/recetas, consultar filtros e indicadores y exportar.", "Modificar ciclos, planificación o replanificación."),
    ]:
        row = roles.add_row()
        for i, value in enumerate(row_values):
            if i == 0:
                set_cell_shading(row.cells[i], LIGHT_BLUE)
                text_in_cell(row.cells[i], value, bold=True, color=NAVY)
            else:
                text_in_cell(row.cells[i], value)

    add_heading(doc, "3. Cómo funciona el circuito", 1)
    add_paragraph(doc, "La aplicación sigue un flujo simple. Cada etapa deja información disponible para la siguiente y se guarda en la base de datos.")
    flow = doc.add_table(rows=1, cols=5)
    set_table_geometry(flow, [1872, 1872, 1872, 1872, 1872])
    steps = [
        ("1", "Crear ciclo", "Definir programa y período."),
        ("2", "Importar planificación", "Cargar padrón y prioridad SLA."),
        ("3", "Importar recetas", "Actualizar pedidos, guías y entregas."),
        ("4", "Hacer seguimiento", "Filtrar, medir y detectar pendientes."),
        ("5", "Replanificar", "Distribuir por días según capacidad."),
    ]
    for cell, (n, title, desc) in zip(flow.rows[0].cells, steps):
        set_cell_shading(cell, LIGHT_ORANGE if n in ("1", "5") else LIGHT_BLUE)
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_after = Pt(2)
        r = p.add_run(n)
        set_run(r, size=16, color=ORANGE, bold=True)
        p = cell.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_after = Pt(2)
        r = p.add_run(title)
        set_run(r, size=10.2, color=NAVY, bold=True)
        p = cell.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_after = Pt(0)
        r = p.add_run(desc)
        set_run(r, size=8.8, color=INK)

    add_section_break(doc)

    add_heading(doc, "4. Gestión de ciclos", 1)
    add_paragraph(doc, "Un ciclo representa el período de trabajo de un programa. Puede existir un ciclo para Beta y otro para Austral en fechas similares; la aplicación avisa esa simultaneidad sin impedir la operación.")
    add_bullet(doc, "Se selecciona el programa y se define la fecha de inicio.")
    add_bullet(doc, "El cierre se calcula con días hábiles y se controla que no haya superposición dentro del mismo programa.")
    add_bullet(doc, "Cuando el ciclo se acerca al final, el seguimiento muestra una alerta discreta para anticipar el cierre.")
    add_bullet(doc, "Los ciclos, pedidos e importaciones se conservan en la base de datos; salir o cerrar el navegador no elimina la información.")

    add_heading(doc, "5. Archivos que utiliza la operación", 1)
    sources = doc.add_table(rows=1, cols=3)
    set_table_geometry(sources, [2100, 3600, 3660])
    for cell, value in zip(sources.rows[0].cells, ["Archivo", "Quién lo carga", "Qué aporta"]):
        set_cell_shading(cell, NAVY)
        text_in_cell(cell, value, size=10.5, color=WHITE, bold=True, alignment=WD_ALIGN_PARAGRAPH.CENTER)
    set_repeat_table_header(sources.rows[0])
    for vals in [
        ("Planificación / padrón", "Solo Administrador", "Base de APM, fechas, SLA y orden de prioridad del ciclo."),
        ("Bajada de recetas / pedidos", "Administrador o Invitado", "Nro. de pedido, pedido, remito, Nro. de entrega y estados actualizados."),
        ("Austral", "Administrador o Invitado", "La bajada puede venir sin ordenar; el sistema reconoce columnas y agrupa el pedido para incorporarlo al ciclo correspondiente."),
    ]:
        row = sources.add_row()
        for i, v in enumerate(vals):
            if i == 0:
                set_cell_shading(row.cells[i], LIGHT_GRAY)
                text_in_cell(row.cells[i], v, bold=True, color=NAVY)
            else:
                text_in_cell(row.cells[i], v)

    add_note_box(doc, "ACTUALIZACIÓN", "Al cargar una nueva bajada de recetas para un ciclo, la aplicación actualiza el estado operativo con la información más reciente. La planificación original se mantiene como referencia del ciclo.", fill=LIGHT_GREEN, label_color="238056")

    add_heading(doc, "6. Seguimiento diario", 1)
    add_paragraph(doc, "La pantalla Seguimiento es el tablero de trabajo diario. Permite ver la grilla y los indicadores de manera conjunta para tomar decisiones rápidas.")
    add_bullet(doc, "Indicadores: APM, pedidos asociados, sin pedido, remitidos, entregados y pendientes de entrega.")
    add_bullet(doc, "Filtros: programa, ciclo, día, estado de remito, estado de entrega, Nro. de pedido, Nro. de remito y guía gestionada.")
    add_bullet(doc, "Búsqueda de guía gestionada: identifica pedidos que ya poseen Nro. de entrega, sin confundirlo con un remito pendiente.")
    add_bullet(doc, "La grilla muestra el pedido, Nro. de remito, Nro. de entrega, APM, SLA, provincia, localidad y demás datos operativos.")
    add_bullet(doc, "Los filtros se pueden aplicar o limpiar y el resultado se puede exportar a Excel.")

    add_heading(doc, "7. Replanificación", 1)
    add_paragraph(doc, "Cuando cambia la capacidad o quedan menos días disponibles, el administrador puede indicar en cuántos días se necesita terminar el ciclo. El sistema vuelve a distribuir los pedidos sin perder la prioridad operativa.")
    repl = doc.add_table(rows=1, cols=2)
    set_table_geometry(repl, [4680, 4680])
    for cell, title in zip(repl.rows[0].cells, ["Criterios que respeta", "Resultado"]):
        set_cell_shading(cell, LIGHT_ORANGE)
        p = cell.paragraphs[0]
        p.paragraph_format.space_after = Pt(4)
        r = p.add_run(title)
        set_run(r, size=11, color=NAVY, bold=True)
        for line in (["SLA más alto primero.", "Capacidad diaria calculada automáticamente.", "Días hábiles y feriados.", "Pedidos del mismo APM juntos para evitar visitas duplicadas."] if title.startswith("Criterios") else ["Nueva asignación por día.", "Filtros, indicadores y alertas actualizados.", "Planificación más equilibrada para expedición."]):
            p = cell.add_paragraph(style="List Bullet")
            p.paragraph_format.space_after = Pt(2)
            r = p.add_run(line)
            set_run(r, size=9.8)

    add_section_break(doc)

    add_heading(doc, "8. Validaciones y alertas", 1)
    validations = doc.add_table(rows=1, cols=3)
    set_table_geometry(validations, [2700, 3300, 3360])
    for cell, value in zip(validations.rows[0].cells, ["Situación", "Control de la aplicación", "Beneficio operativo"]):
        set_cell_shading(cell, NAVY)
        text_in_cell(cell, value, size=10.5, color=WHITE, bold=True, alignment=WD_ALIGN_PARAGRAPH.CENTER)
    set_repeat_table_header(validations.rows[0])
    for vals in [
        ("Ciclo repetido o superpuesto", "Evita crear ciclos que se crucen dentro del mismo programa.", "Mantiene una planificación coherente."),
        ("Dos programas al mismo tiempo", "Muestra una alerta no invasiva de simultaneidad.", "Permite anticipar carga operativa."),
        ("Ciclo próximo a finalizar", "Advierte los días restantes del período planificado.", "Ayuda a evitar retrasos de cierre."),
        ("Archivo incompleto", "Valida columnas y datos necesarios antes de guardar.", "Evita importar información inconsistente."),
        ("Datos duplicados", "Actualiza la bajada vigente del ciclo en lugar de duplicar pedidos.", "La grilla refleja el estado más reciente."),
    ]:
        row = validations.add_row()
        for i, v in enumerate(vals):
            if i == 0:
                set_cell_shading(row.cells[i], LIGHT_GRAY)
                text_in_cell(row.cells[i], v, bold=True, color=NAVY)
            else:
                text_in_cell(row.cells[i], v)

    add_heading(doc, "9. Seguridad y continuidad", 1)
    add_bullet(doc, "Acceso con inicio de sesión y permisos diferenciados por perfil.")
    add_bullet(doc, "Bloqueo temporal ante intentos fallidos consecutivos de acceso.")
    add_bullet(doc, "La aplicación trabaja con HTTPS y cookies de sesión protegidas en producción.")
    add_bullet(doc, "Los datos se guardan en SQL Server y las importaciones se validan antes de impactar información operativa.")
    add_bullet(doc, "El módulo de Turnos quedó fuera de la navegación actual para mantener una operación más simple; sus datos se preservan para una futura evolución independiente.")

    add_heading(doc, "10. Guion sugerido para la presentación", 1)
    add_paragraph(doc, "Podés usar este orden en 5 a 7 minutos:")
    for text in [
        "Presentar el problema: archivos separados y poca visibilidad del estado diario.",
        "Mostrar que Beta y Austral se administran por ciclos independientes.",
        "Explicar que la planificación define el padrón y la bajada de recetas actualiza la realidad operativa.",
        "Abrir Seguimiento y señalar indicadores, filtros, pedido, remito y Nro. de entrega.",
        "Mostrar una replanificación y explicar que prioriza SLA, capacidad y agrupación por APM.",
        "Cerrar con los beneficios: información persistente, menos duplicaciones, decisiones más rápidas y acceso seguro por rol.",
    ]:
        add_numbered(doc, text)

    add_note_box(doc, "MENSAJE DE CIERRE", "Seguimiento de Ciclos convierte archivos operativos en una herramienta de planificación y control diario: cada pedido tiene contexto, prioridad y estado visible para el equipo.", fill=LIGHT_BLUE, label_color=BLUE)

    doc.core_properties.title = "Seguimiento de Ciclos - Guía funcional"
    doc.core_properties.subject = "Documento de apoyo para presentación funcional"
    doc.core_properties.author = "Seguimiento de Ciclos"
    doc.core_properties.keywords = "seguimiento, ciclos, beta, austral, planificación, pedidos"
    doc.save(OUT)
    print(OUT)


if __name__ == "__main__":
    build()
