from pathlib import Path
from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_LEFT
from reportlab.lib.pagesizes import letter
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.units import inch
from reportlab.platypus import (
    SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak,
    KeepTogether, ListFlowable, ListItem
)

OUT = Path(__file__).resolve().parent / "Guia_funcional_Seguimiento_de_Ciclos.pdf"

NAVY = colors.HexColor("#1F2D3D")
ORANGE = colors.HexColor("#F28C1B")
BLUE = colors.HexColor("#2E74B5")
INK = colors.HexColor("#24364B")
MUTED = colors.HexColor("#66788A")
LIGHT_BLUE = colors.HexColor("#E8EEF5")
LIGHT_ORANGE = colors.HexColor("#FFF3E5")
LIGHT_GREEN = colors.HexColor("#EAF6F0")
LIGHT_GRAY = colors.HexColor("#F2F4F7")


def p(text, style):
    return Paragraph(text, style)


def footer(canvas, doc):
    canvas.saveState()
    canvas.setStrokeColor(colors.HexColor("#DDE3EA"))
    canvas.line(0.85 * inch, 0.56 * inch, 7.65 * inch, 0.56 * inch)
    canvas.setFont("Helvetica", 8)
    canvas.setFillColor(MUTED)
    canvas.drawCentredString(4.25 * inch, 0.37 * inch, "Seguimiento de Ciclos · Guía funcional para presentación · Agosto 2026")
    canvas.restoreState()


def note(label, text, styles, fill=LIGHT_ORANGE, label_color=ORANGE):
    return Table(
        [[p(f'<b><font color="{label_color.hexval()}">{label}</font></b>&nbsp;&nbsp;{text}', styles["Note"])]],
        colWidths=[6.8 * inch],
        style=TableStyle([
            ("BACKGROUND", (0, 0), (-1, -1), fill),
            ("BOX", (0, 0), (-1, -1), 0.5, fill),
            ("LEFTPADDING", (0, 0), (-1, -1), 11),
            ("RIGHTPADDING", (0, 0), (-1, -1), 11),
            ("TOPPADDING", (0, 0), (-1, -1), 9),
            ("BOTTOMPADDING", (0, 0), (-1, -1), 9),
        ]),
    )


def bullet_list(items, styles):
    return ListFlowable(
        [ListItem(p(x, styles["Body"]), leftIndent=0) for x in items],
        bulletType="bullet", leftIndent=17, bulletFontName="Helvetica", bulletFontSize=8,
        bulletColor=ORANGE, spaceAfter=5
    )


def number_list(items, styles):
    return ListFlowable(
        [ListItem(p(x, styles["Body"]), leftIndent=0) for x in items],
        bulletType="1", start="1", leftIndent=20, bulletFontName="Helvetica", bulletFontSize=9,
        bulletColor=ORANGE, spaceAfter=5
    )


def build():
    doc = SimpleDocTemplate(
        str(OUT), pagesize=letter,
        leftMargin=0.85 * inch, rightMargin=0.85 * inch,
        topMargin=0.70 * inch, bottomMargin=0.75 * inch,
        title="Seguimiento de Ciclos - Guía funcional",
        author="Seguimiento de Ciclos",
    )
    styles = getSampleStyleSheet()
    styles.add(ParagraphStyle("Kicker", parent=styles["Normal"], fontName="Helvetica-Bold", fontSize=10.5, leading=13, textColor=ORANGE, alignment=TA_CENTER, spaceAfter=3))
    styles.add(ParagraphStyle("TitleX", parent=styles["Normal"], fontName="Helvetica-Bold", fontSize=28, leading=33, textColor=NAVY, alignment=TA_CENTER, spaceAfter=4))
    styles.add(ParagraphStyle("Subtitle", parent=styles["Normal"], fontName="Helvetica", fontSize=14, leading=18, textColor=MUTED, alignment=TA_CENTER, spaceAfter=18))
    styles.add(ParagraphStyle("H1X", parent=styles["Heading1"], fontName="Helvetica-Bold", fontSize=16, leading=20, textColor=BLUE, spaceBefore=14, spaceAfter=7, keepWithNext=True))
    styles.add(ParagraphStyle("Body", parent=styles["Normal"], fontName="Helvetica", fontSize=10.7, leading=14, textColor=INK, spaceAfter=6))
    styles.add(ParagraphStyle("Small", parent=styles["Normal"], fontName="Helvetica", fontSize=9, leading=11, textColor=INK, alignment=TA_CENTER))
    styles.add(ParagraphStyle("Cell", parent=styles["Normal"], fontName="Helvetica", fontSize=9.6, leading=12, textColor=INK))
    styles.add(ParagraphStyle("CellCenter", parent=styles["Cell"], alignment=TA_CENTER))
    styles.add(ParagraphStyle("CellHead", parent=styles["CellCenter"], fontName="Helvetica-Bold", textColor=colors.white))
    styles.add(ParagraphStyle("Note", parent=styles["Normal"], fontName="Helvetica", fontSize=10.5, leading=13, textColor=INK))

    story = []
    story += [p("GESTIÓN OPERATIVA", styles["Kicker"]), p("Seguimiento de Ciclos", styles["TitleX"]), p("Guía funcional para presentar la solución", styles["Subtitle"])]
    story += [note("IDEA CENTRAL", "Centralizar la planificación, las bajadas de pedidos y el seguimiento diario de los programas Beta y Austral en una única aplicación web.", styles, LIGHT_BLUE, BLUE), Spacer(1, 14)]
    meta_rows = [
        [p("<b>Objetivo</b>", styles["Cell"]), p("Ordenar y monitorear pedidos por ciclo, fecha, prioridad y estado logístico.", styles["Cell"])],
        [p("<b>Alcance</b>", styles["Cell"]), p("Programas Beta y Austral; planificación, recetas/pedidos, seguimiento, replanificación y exportación.", styles["Cell"])],
        [p("<b>Audiencia</b>", styles["Cell"]), p("Administración, planificación, analistas y equipos operativos.", styles["Cell"])],
    ]
    t = Table(meta_rows, colWidths=[1.9 * inch, 4.9 * inch])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (0, -1), LIGHT_GRAY), ("GRID", (0, 0), (-1, -1), 0.35, colors.HexColor("#D7DEE7")),
        ("VALIGN", (0, 0), (-1, -1), "MIDDLE"), ("LEFTPADDING", (0, 0), (-1, -1), 9), ("RIGHTPADDING", (0, 0), (-1, -1), 9),
        ("TOPPADDING", (0, 0), (-1, -1), 7), ("BOTTOMPADDING", (0, 0), (-1, -1), 7),
    ]))
    story += [t, p("1. ¿Qué problema resuelve?", styles["H1X"])]
    story += [p("La operación recibe planificaciones y bajadas de pedidos en archivos Excel. Seguimiento de Ciclos transforma esos archivos en una vista operativa única para saber qué pedidos corresponden a cada día, cuáles ya tienen remito o entrega y cuándo se necesita reordenar el trabajo.", styles["Body"])]
    story += [p("Cada ciclo conserva su planificación, sus pedidos importados y los estados logísticos. Por eso, la consulta no depende de volver a cargar el Excel al cerrar o reingresar a la aplicación.", styles["Body"])]

    story += [p("2. Usuarios y permisos", styles["H1X"])]
    rows = [[p("Perfil", styles["CellHead"]), p("Puede hacer", styles["CellHead"]), p("No puede hacer", styles["CellHead"])],
            [p("<b>Administrador</b>", styles["Cell"]), p("Crear ciclos, importar planificación, importar pedidos/recetas, replanificar, consultar y exportar.", styles["Cell"]), p("—", styles["CellCenter"])],
            [p("<b>Invitado / Analista</b>", styles["Cell"]), p("Importar la bajada de pedidos/recetas, consultar filtros e indicadores y exportar.", styles["Cell"]), p("Modificar ciclos, planificación o replanificación.", styles["Cell"])] ]
    t = Table(rows, colWidths=[1.3 * inch, 2.8 * inch, 2.7 * inch], repeatRows=1)
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), NAVY), ("BACKGROUND", (0, 1), (0, -1), LIGHT_BLUE),
        ("GRID", (0, 0), (-1, -1), 0.35, colors.HexColor("#D7DEE7")), ("VALIGN", (0, 0), (-1, -1), "MIDDLE"),
        ("LEFTPADDING", (0, 0), (-1, -1), 8), ("RIGHTPADDING", (0, 0), (-1, -1), 8),
        ("TOPPADDING", (0, 0), (-1, -1), 7), ("BOTTOMPADDING", (0, 0), (-1, -1), 7),
    ]))
    story += [t, p("3. Cómo funciona el circuito", styles["H1X"]), p("Cada etapa deja información disponible para la siguiente y se guarda en la base de datos.", styles["Body"])]
    boxes = []
    for n, title, desc in [("1", "Crear ciclo", "Definir programa y período."), ("2", "Planificación", "Cargar padrón y prioridad SLA."), ("3", "Recetas", "Actualizar pedidos y entregas."), ("4", "Seguimiento", "Filtrar y medir."), ("5", "Replanificar", "Distribuir por días.")]:
        boxes.append(p(f'<font size="15" color="#F28C1B"><b>{n}</b></font><br/><b>{title}</b><br/><font size="8.5">{desc}</font>', styles["CellCenter"]))
    t = Table([boxes], colWidths=[1.36 * inch] * 5)
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), LIGHT_BLUE), ("GRID", (0, 0), (-1, -1), 0.35, colors.HexColor("#D7DEE7")),
        ("VALIGN", (0, 0), (-1, -1), "MIDDLE"), ("LEFTPADDING", (0, 0), (-1, -1), 7), ("RIGHTPADDING", (0, 0), (-1, -1), 7),
        ("TOPPADDING", (0, 0), (-1, -1), 5), ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
    ]))
    story += [t, PageBreak()]

    story += [p("4. Gestión de ciclos", styles["H1X"]), p("Un ciclo representa el período de trabajo de un programa. Puede existir un ciclo para Beta y otro para Austral en fechas similares; la aplicación avisa esa simultaneidad sin impedir la operación.", styles["Body"])]
    story += [bullet_list([
        "Se selecciona el programa y se define la fecha de inicio.",
        "El cierre se calcula con días hábiles y se controla que no haya superposición dentro del mismo programa.",
        "Cuando el ciclo se acerca al final, el seguimiento muestra una alerta discreta para anticipar el cierre.",
        "Los ciclos, pedidos e importaciones se conservan en la base de datos; salir o cerrar el navegador no elimina la información.",
    ], styles)]
    story += [p("5. Archivos que utiliza la operación", styles["H1X"])]
    rows = [[p("Archivo", styles["CellHead"]), p("Quién lo carga", styles["CellHead"]), p("Qué aporta", styles["CellHead"])],
            [p("<b>Planificación / padrón</b>", styles["Cell"]), p("Solo Administrador", styles["Cell"]), p("Base de APM, fechas, SLA y orden de prioridad del ciclo.", styles["Cell"])],
            [p("<b>Bajada de recetas / pedidos</b>", styles["Cell"]), p("Administrador o Invitado", styles["Cell"]), p("Nro. de pedido, pedido, remito, Nro. de entrega y estados actualizados.", styles["Cell"])],
            [p("<b>Austral</b>", styles["Cell"]), p("Administrador o Invitado", styles["Cell"]), p("La bajada puede venir sin ordenar; el sistema reconoce columnas y agrupa el pedido para incorporarlo al ciclo correspondiente.", styles["Cell"])]]
    t = Table(rows, colWidths=[1.6 * inch, 1.8 * inch, 3.4 * inch], repeatRows=1)
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), NAVY), ("BACKGROUND", (0, 1), (0, -1), LIGHT_GRAY),
        ("GRID", (0, 0), (-1, -1), 0.35, colors.HexColor("#D7DEE7")), ("VALIGN", (0, 0), (-1, -1), "MIDDLE"),
        ("LEFTPADDING", (0, 0), (-1, -1), 8), ("RIGHTPADDING", (0, 0), (-1, -1), 8),
        ("TOPPADDING", (0, 0), (-1, -1), 7), ("BOTTOMPADDING", (0, 0), (-1, -1), 7),
    ]))
    story += [t, Spacer(1, 10), note("ACTUALIZACIÓN", "Al cargar una nueva bajada de recetas para un ciclo, la aplicación actualiza el estado operativo con la información más reciente. La planificación original se mantiene como referencia del ciclo.", styles, LIGHT_GREEN, colors.HexColor("#238056"))]

    story += [p("6. Seguimiento diario", styles["H1X"]), p("La pantalla Seguimiento es el tablero de trabajo diario. Reúne la grilla y los indicadores para tomar decisiones rápidas.", styles["Body"])]
    story += [bullet_list([
        "Indicadores: APM, pedidos asociados, sin pedido, remitidos, entregados y pendientes de entrega.",
        "Filtros: programa, ciclo, día, estado de remito, estado de entrega, Nro. de pedido, Nro. de remito y guía gestionada.",
        "La guía gestionada identifica pedidos que ya poseen Nro. de entrega.",
        "La grilla muestra pedido, remito, Nro. de entrega, APM, SLA, provincia, localidad y demás datos operativos.",
        "Los filtros se pueden aplicar o limpiar y el resultado se puede exportar a Excel.",
    ], styles), PageBreak()]

    story += [p("7. Replanificación", styles["H1X"]), p("Cuando cambia la capacidad o quedan menos días disponibles, el administrador puede indicar en cuántos días se necesita terminar el ciclo. El sistema vuelve a distribuir los pedidos sin perder la prioridad operativa.", styles["Body"])]
    rows = [[p("<b>Criterios que respeta</b><br/>• SLA más alto primero.<br/>• Capacidad diaria calculada automáticamente.<br/>• Días hábiles y feriados.<br/>• Pedidos del mismo APM juntos para evitar visitas duplicadas.", styles["Cell"]),
             p("<b>Resultado</b><br/>• Nueva asignación por día.<br/>• Filtros, indicadores y alertas actualizados.<br/>• Planificación más equilibrada para expedición.", styles["Cell"])]]
    t = Table(rows, colWidths=[3.4 * inch, 3.4 * inch])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), LIGHT_ORANGE), ("GRID", (0, 0), (-1, -1), 0.35, colors.HexColor("#F5D6B5")),
        ("VALIGN", (0, 0), (-1, -1), "TOP"), ("LEFTPADDING", (0, 0), (-1, -1), 10), ("RIGHTPADDING", (0, 0), (-1, -1), 10),
        ("TOPPADDING", (0, 0), (-1, -1), 9), ("BOTTOMPADDING", (0, 0), (-1, -1), 9),
    ]))
    story += [t, p("8. Validaciones y alertas", styles["H1X"])]
    rows = [[p("Situación", styles["CellHead"]), p("Control de la aplicación", styles["CellHead"]), p("Beneficio operativo", styles["CellHead"])]]
    for a, b, c in [
        ("Ciclo repetido o superpuesto", "Evita crear ciclos que se crucen dentro del mismo programa.", "Mantiene una planificación coherente."),
        ("Dos programas al mismo tiempo", "Muestra una alerta no invasiva de simultaneidad.", "Permite anticipar carga operativa."),
        ("Ciclo próximo a finalizar", "Advierte los días restantes del período planificado.", "Ayuda a evitar retrasos de cierre."),
        ("Archivo incompleto", "Valida columnas y datos necesarios antes de guardar.", "Evita importar información inconsistente."),
        ("Datos duplicados", "Actualiza la bajada vigente del ciclo en lugar de duplicar pedidos.", "La grilla refleja el estado más reciente."),
    ]:
        rows.append([p(f"<b>{a}</b>", styles["Cell"]), p(b, styles["Cell"]), p(c, styles["Cell"])])
    t = Table(rows, colWidths=[1.9 * inch, 2.75 * inch, 2.15 * inch], repeatRows=1)
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), NAVY), ("BACKGROUND", (0, 1), (0, -1), LIGHT_GRAY),
        ("GRID", (0, 0), (-1, -1), 0.35, colors.HexColor("#D7DEE7")), ("VALIGN", (0, 0), (-1, -1), "MIDDLE"),
        ("LEFTPADDING", (0, 0), (-1, -1), 7), ("RIGHTPADDING", (0, 0), (-1, -1), 7),
        ("TOPPADDING", (0, 0), (-1, -1), 6), ("BOTTOMPADDING", (0, 0), (-1, -1), 6),
    ]))
    story += [t, PageBreak()]

    story += [p("9. Seguridad y continuidad", styles["H1X"])]
    story += [bullet_list([
        "Acceso con inicio de sesión y permisos diferenciados por perfil.",
        "Bloqueo temporal ante intentos fallidos consecutivos de acceso.",
        "La aplicación trabaja con HTTPS y cookies de sesión protegidas en producción.",
        "Los datos se guardan en SQL Server y las importaciones se validan antes de impactar información operativa.",
        "El módulo de Turnos quedó fuera de la navegación actual para mantener una operación más simple; sus datos se preservan para una futura evolución independiente.",
    ], styles)]
    story += [p("10. Guion sugerido para la presentación", styles["H1X"]), p("Podés usar este orden en 5 a 7 minutos:", styles["Body"])]
    story += [number_list([
        "Presentar el problema: archivos separados y poca visibilidad del estado diario.",
        "Mostrar que Beta y Austral se administran por ciclos independientes.",
        "Explicar que la planificación define el padrón y la bajada de recetas actualiza la realidad operativa.",
        "Abrir Seguimiento y señalar indicadores, filtros, pedido, remito y Nro. de entrega.",
        "Mostrar una replanificación y explicar que prioriza SLA, capacidad y agrupación por APM.",
        "Cerrar con los beneficios: información persistente, menos duplicaciones, decisiones más rápidas y acceso seguro por rol.",
    ], styles)]
    story += [note("MENSAJE DE CIERRE", "Seguimiento de Ciclos convierte archivos operativos en una herramienta de planificación y control diario: cada pedido tiene contexto, prioridad y estado visible para el equipo.", styles, LIGHT_BLUE, BLUE)]

    doc.build(story, onFirstPage=footer, onLaterPages=footer)
    print(OUT)


if __name__ == "__main__":
    build()
