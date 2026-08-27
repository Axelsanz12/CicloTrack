from copy import deepcopy
from pathlib import Path
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Pt, Inches, RGBColor

SOURCE = Path(r"C:\Users\sanza\Desktop\HLchip\SeguimientoCiclos\.doc-work\ieee830\Modelo-IEEE830.docx")
OUTPUT = Path(r"C:\Users\sanza\Desktop\HLchip\SeguimientoCiclos\Documentacion\Especificacion-Requerimientos-CicloTrack-IEEE830.docx")


def set_font(run, name="Times New Roman", size=12, bold=None, italic=None, color=None):
    run.font.name = name
    run._element.get_or_add_rPr().rFonts.set(qn("w:ascii"), name)
    run._element.get_or_add_rPr().rFonts.set(qn("w:hAnsi"), name)
    run.font.size = Pt(size)
    if bold is not None:
        run.bold = bold
    if italic is not None:
        run.italic = italic
    if color is not None:
        run.font.color.rgb = RGBColor(*color)


def set_cell_shading(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = tc_pr.find(qn("w:shd"))
    if shd is None:
        shd = OxmlElement("w:shd")
        tc_pr.append(shd)
    shd.set(qn("w:fill"), fill)


def set_cell_width(cell, twips):
    tc_pr = cell._tc.get_or_add_tcPr()
    tc_w = tc_pr.find(qn("w:tcW"))
    if tc_w is None:
        tc_w = OxmlElement("w:tcW")
        tc_pr.append(tc_w)
    tc_w.set(qn("w:w"), str(twips))
    tc_w.set(qn("w:type"), "dxa")


def add_body(doc, text="", bold=False, italic=False, before=0, after=5, keep=False):
    p = doc.add_paragraph(style="Normal")
    p.paragraph_format.space_before = Pt(before)
    p.paragraph_format.space_after = Pt(after)
    p.paragraph_format.line_spacing = 1.08
    p.paragraph_format.keep_with_next = keep
    r = p.add_run(text)
    set_font(r, bold=bold, italic=italic)
    return p


def add_labeled(doc, label, text):
    p = doc.add_paragraph(style="Normal")
    p.paragraph_format.space_after = Pt(5)
    p.paragraph_format.line_spacing = 1.08
    r = p.add_run(label + ": ")
    set_font(r, bold=True)
    r = p.add_run(text)
    set_font(r)
    return p


def add_bullets(doc, items):
    for item in items:
        p = doc.add_paragraph(style="Normal")
        p_pr = p._p.get_or_add_pPr()
        num_pr = OxmlElement("w:numPr")
        ilvl = OxmlElement("w:ilvl")
        ilvl.set(qn("w:val"), "0")
        num_id = OxmlElement("w:numId")
        num_id.set(qn("w:val"), str(BULLET_NUM_ID))
        num_pr.append(ilvl)
        num_pr.append(num_id)
        p_pr.append(num_pr)
        p.paragraph_format.left_indent = Inches(0.28)
        p.paragraph_format.first_line_indent = Inches(-0.18)
        p.paragraph_format.space_after = Pt(3)
        p.paragraph_format.line_spacing = 1.05
        set_font(p.add_run(item))


def heading(doc, text, level=2):
    style = "Heading 2" if level == 2 else "Heading 3"
    p = doc.add_paragraph(style=style)
    p.paragraph_format.space_before = Pt(10 if level == 2 else 8)
    p.paragraph_format.space_after = Pt(5)
    p.paragraph_format.keep_with_next = True
    p.paragraph_format.left_indent = Inches(0)
    p.paragraph_format.first_line_indent = Inches(0)
    r = p.add_run(text)
    set_font(r, size=14 if level == 2 else 12, bold=True)
    return p


def ensure_bullet_numbering(doc):
    numbering = doc.part.numbering_part.element
    abstract_ids = [int(el.get(qn("w:abstractNumId"))) for el in numbering.findall(qn("w:abstractNum"))]
    num_ids = [int(el.get(qn("w:numId"))) for el in numbering.findall(qn("w:num"))]
    abstract_id = max(abstract_ids or [0]) + 1
    num_id_value = max(num_ids or [0]) + 1

    abstract = OxmlElement("w:abstractNum")
    abstract.set(qn("w:abstractNumId"), str(abstract_id))
    multi = OxmlElement("w:multiLevelType")
    multi.set(qn("w:val"), "singleLevel")
    abstract.append(multi)
    level = OxmlElement("w:lvl")
    level.set(qn("w:ilvl"), "0")
    start = OxmlElement("w:start")
    start.set(qn("w:val"), "1")
    num_fmt = OxmlElement("w:numFmt")
    num_fmt.set(qn("w:val"), "bullet")
    lvl_text = OxmlElement("w:lvlText")
    lvl_text.set(qn("w:val"), "•")
    level.append(start)
    level.append(num_fmt)
    level.append(lvl_text)
    abstract.append(level)
    numbering.append(abstract)

    num = OxmlElement("w:num")
    num.set(qn("w:numId"), str(num_id_value))
    abstract_ref = OxmlElement("w:abstractNumId")
    abstract_ref.set(qn("w:val"), str(abstract_id))
    num.append(abstract_ref)
    numbering.append(num)
    return num_id_value


def add_requirement(doc, code, title, intro, inputs, process, outputs, errors):
    heading(doc, f"{code} {title}", 3)
    last_paragraph = None
    for label, text in (
        ("Introducción", intro),
        ("Entradas", inputs),
        ("Procesamiento", process),
        ("Salidas", outputs),
        ("Manejo de errores", errors),
    ):
        last_paragraph = add_labeled(doc, label, text)
        last_paragraph.paragraph_format.keep_together = True
    return last_paragraph


doc = Document()
body = doc._element.body
for child in list(body):
    if child.tag != qn("w:sectPr"):
        body.remove(child)

# Replica la geometría A4 y la jerarquía tipográfica de la plantilla antigua
# sobre un paquete DOCX limpio para evitar sus defectos de compatibilidad.
section = doc.sections[0]
section.page_width = Inches(8.27)
section.page_height = Inches(11.69)
section.left_margin = Inches(1.18)
section.right_margin = Inches(1.18)
section.top_margin = Inches(0.98)
section.bottom_margin = Inches(0.98)

for style_name in ("Normal", "Body Text", "Heading 2", "Heading 3"):
    style = doc.styles[style_name]
    style.font.name = "Times New Roman"
    style._element.get_or_add_rPr().rFonts.set(qn("w:ascii"), "Times New Roman")
    style._element.get_or_add_rPr().rFonts.set(qn("w:hAnsi"), "Times New Roman")
    style.font.size = Pt(14 if style_name == "Heading 2" else 12)
    if style_name.startswith("Heading"):
        style.font.bold = True

BULLET_NUM_ID = ensure_bullet_numbering(doc)

# Portada.
p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(100)
p.paragraph_format.space_after = Pt(28)
set_font(p.add_run("CicloTrack"), size=28, bold=False)

p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_after = Pt(14)
set_font(p.add_run("Sistema de Seguimiento de Ciclos"), size=20, bold=False)

p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_after = Pt(48)
set_font(p.add_run("Especificación de Requerimientos de Software"), size=18)

p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_after = Pt(6)
set_font(p.add_run("Basada en IEEE 830"), size=12, italic=True)

p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(70)
set_font(p.add_run("Versión 1.1"), size=12)
p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
set_font(p.add_run("Fecha: 27 de agosto de 2026"), size=12)
p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
set_font(p.add_run("Responsable: [Completar]"), size=12)

doc.add_page_break()

heading(doc, "Control del documento", 2)
table = doc.add_table(rows=4, cols=2)
table.alignment = WD_TABLE_ALIGNMENT.LEFT
table.autofit = False
labels = [
    ("Documento", "Especificación de Requerimientos de Software de CicloTrack"),
    ("Estado", "Versión actualizada con gestión e histórico de Returnados"),
    ("Ámbito", "Aplicación web ASP.NET Web Forms para planificación y seguimiento operativo"),
    ("Fuentes", "Código fuente, esquema SQL, reglas de negocio y configuración operativa del sistema"),
]
for row, (label, value) in zip(table.rows, labels):
    set_cell_width(row.cells[0], 2200)
    set_cell_width(row.cells[1], 7160)
    set_cell_shading(row.cells[0], "E7E6E6")
    row.cells[0].vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
    row.cells[1].vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
    p0 = row.cells[0].paragraphs[0]
    p1 = row.cells[1].paragraphs[0]
    set_font(p0.add_run(label), bold=True)
    set_font(p1.add_run(value))

heading(doc, "Propósito y alcance", 2)
add_body(doc, "Este documento especifica los requisitos funcionales y no funcionales de CicloTrack. El sistema centraliza la planificación de ciclos, el padrón de APM, la importación y seguimiento de pedidos, la asignación de turnos conforme a SLA, la generación de indicadores y la sincronización de parámetros operativos desde la planilla Canalizador.")
add_body(doc, "La especificación sirve como base para análisis, diseño, implementación, pruebas, publicación y mantenimiento. Quedan fuera del alcance la facturación, la gestión contable, el despacho físico de mercadería y la administración nativa de Google Drive.")

heading(doc, "Usuarios y perfiles", 2)
add_bullets(doc, [
    "Administrador/Seguridad: administra programas, ciclos, planificación, importaciones, seguimiento, turnos y reportes.",
    "Customer: consulta y opera las funciones habilitadas de seguimiento, turnos y reportes sin administrar la configuración crítica.",
    "Invitado: accede únicamente a vistas autorizadas de consulta; no visualiza ni ejecuta la exportación completa de Turnos.",
    "Proceso Canalizador: integración técnica autenticada que actualiza parámetros de planificación sin utilizar una sesión interactiva.",
])

heading(doc, "Requerimientos funcionales", 2)

requirements = [
    ("RF-01", "Autenticación y control de acceso",
     "El sistema deberá autenticar usuarios mediante formularios y habilitar cada módulo según el rol asignado.",
     "Nombre de usuario, contraseña y configuración de credenciales almacenada fuera del repositorio.",
     "Validar credenciales, comprobar bloqueo temporal por intentos fallidos, crear la identidad autenticada y aplicar autorización por rol en interfaz y servidor.",
     "Sesión iniciada, nombre/rol visible y menú limitado a las funciones autorizadas.",
     "Rechazar credenciales inválidas sin revelar cuál dato falló; bloquear temporalmente combinaciones usuario/IP luego del máximo permitido; registrar un mensaje comprensible."),
    ("RF-02", "Administración de programas y ciclos",
     "El sistema deberá permitir administrar programas operativos y ciclos asociados para organizar la información por período.",
     "Nombre y estado del programa; identificador, denominación, fechas y programa del ciclo.",
     "Validar datos obligatorios, mantener relaciones entre programa y ciclo y conservar un ciclo seleccionado en la sesión del usuario.",
     "Programas y ciclos disponibles en listas, filtros y pantallas operativas.",
     "Impedir identificadores inválidos, ciclos sin programa o eliminación de registros con dependencias no resueltas."),
    ("RF-03", "Gestión de planificación y padrón APM",
     "El sistema deberá administrar para cada APM los parámetros necesarios para planificar entregas.",
     "Cliente, APM/fantasía, código postal, localidad, provincia, sucursal destino, SLA en horas, frecuencia, analista, prioridad y día de preparación.",
     "Validar rangos y campos obligatorios, actualizar la base Beta y la fotografía del ciclo, y conservar ajustes manuales según las reglas de sincronización.",
     "Grilla de planificación actualizada y datos disponibles para Seguimiento y Turnos.",
     "Rechazar SLA fuera de 0 a 720 horas, códigos postales o frecuencias incompletas y modificaciones sobre ciclos/programas incompatibles."),
    ("RF-04", "Importación de planificación y pedidos",
     "El sistema deberá incorporar archivos de planificación y pedidos en formatos Excel admitidos.",
     "Archivo seleccionado, programa/ciclo destino y usuario que ejecuta la importación.",
     "Leer encabezados, normalizar valores, validar filas, relacionar pedidos con APM y ejecutar altas o actualizaciones dentro de transacciones.",
     "Resumen de filas procesadas, registros agregados/actualizados y datos disponibles en los módulos posteriores.",
     "Cancelar o revertir la transacción ante archivos corruptos, columnas obligatorias ausentes, filas incompatibles o fallas SQL; informar la causa sin exponer datos sensibles."),
    ("RF-05", "Consulta y seguimiento de pedidos",
     "El sistema deberá presentar el estado consolidado de pedidos por ciclo y permitir su análisis mediante filtros.",
     "Ciclo, día, analista, APM, estado, texto de búsqueda y datos persistidos de pedidos/guías.",
     "Combinar padrón APM, pedidos, detalles y estados; aplicar filtros y paginación; distinguir guías entregadas, pendientes y otras situaciones operativas.",
     "Grilla de seguimiento, totales, estados, datos de entrega y observaciones.",
     "Mostrar mensajes controlados si no existen datos, si el ciclo es inválido o si la consulta a la base falla."),
    ("RF-06", "Cálculo y asignación de turnos",
     "El sistema deberá calcular fechas habilitadas y permitir asignar turnos de entrega a pedidos Beta con guía.",
     "Fecha de guía, SLA en horas, frecuencia, feriados, APM, fecha de turno, franja horaria y estado.",
     "Convertir SLA a días hábiles, excluir feriados, proponer fechas válidas y limitar las franjas a 08:00 a 13:00 y 14:00 a 18:00 para todos los APM.",
     "Turno, franja y estado guardados; grilla e indicadores actualizados.",
     "Impedir fechas anteriores a la disponibilidad, estados no permitidos o modificaciones de pedidos entregados; responder de forma controlada ante concurrencia o pérdida de conexión."),
    ("RF-07", "Importación de turnos",
     "El sistema deberá permitir actualizar turnos desde una planilla con la estructura esperada.",
     "Archivo Excel con hoja de análisis, identificadores de pedidos, fechas, horarios y estados.",
     "Validar encabezados y tipos, localizar pedidos, actualizar turnos existentes o crear los faltantes y contabilizar resultados.",
     "Cantidad de turnos actualizados y detalle general de la operación.",
     "Omitir o informar filas no identificables y abortar de forma segura ante estructura inválida o error transaccional."),
    ("RF-08", "Indicadores operativos",
     "El sistema deberá calcular indicadores de planificación, pedidos, guías y turnos para apoyar el control operativo.",
     "Ciclo y filtros seleccionados, estados de guía, fechas, pedidos y turnos.",
     "Agrupar y contabilizar información persistida, aplicar las mismas reglas de estado utilizadas por los módulos operativos y presentar resultados consistentes.",
     "Tarjetas, totales y distribuciones visibles para el usuario autorizado.",
     "Mostrar cero o estado sin datos cuando corresponda y evitar resultados parciales si la consulta falla."),
    ("RF-09", "Exportaciones operativas",
     "El sistema deberá exportar los conjuntos de datos visibles o consolidados a formatos utilizables por el equipo.",
     "Ciclo, filtros aplicados —incluido APM por nombre—, tipo de reporte y datos consultados.",
     "Construir archivos con encabezados definidos, codificación UTF-8, fechas legibles y valores de texto preservados.",
     "Archivos Excel o PDF descargables con nombre fechado y columnas acordes a cada módulo.",
     "Solicitar un ciclo válido, evitar archivos incompletos y devolver un mensaje controlado si la consulta o generación falla."),
    ("RF-10", "Exportación completa de Turnos",
     "El sistema deberá generar desde Turnos un Excel operativo completo e incluir todos los APM del ciclo.",
     "Ciclo y filtros de analista, día y estado; padrón CicloApm; pedidos, guías y turnos opcionales.",
     "Partir del padrón del ciclo y realizar cruces opcionales con pedidos y turnos. Cuando un APM no tenga pedido o guía confirmada, conservar la fila, dejar vacíos los campos inexistentes y asignar estado de turno Pendiente.",
     "Excel con Remito, Cliente, Fantasía, Dirección, Localidad, Provincia, Pedido, Nro Entrega, Fecha_OL, FechaEntrega, EstadoGuía, estado de turno, turno, horario, analista y cantidad acumulada de Returnados.",
     "Ocultar y bloquear el botón para Invitado; impedir ejecución sin autenticación o ciclo seleccionado; no generar fechas ficticias para valores nulos."),
    ("RF-11", "Sincronización automática con Canalizador",
     "El sistema deberá recibir diariamente desde la planilla Google Drive Canalizador los parámetros operativos por código postal.",
     "Solicitud POST JSON con CP, SLA, sucursal destino, frecuencia y localidad; timestamp y firma HMAC-SHA256.",
     "Validar tamaño, firma y antigüedad máxima de 15 minutos; ignorar Piedra Buena según la regla vigente; actualizar la base APM Beta y los CicloApm existentes dentro de una transacción.",
     "Respuesta JSON con resultado, mensaje y cantidad de filas actualizadas.",
     "Responder 400 ante datos inválidos, 401 ante firma ausente/incorrecta, 405 ante método no permitido y 500 controlado ante fallas internas; no exponer secretos ni detalles SQL."),
    ("RF-12", "Persistencia, trazabilidad y continuidad de sesión",
     "El sistema deberá conservar la información operativa y el contexto necesario entre solicitudes de un mismo usuario.",
     "Datos ingresados/importados, usuario ejecutor, ciclo seleccionado y fecha/hora del servidor.",
     "Persistir cambios en SQL Server, registrar importaciones relevantes, mantener el ciclo seleccionado en sesión y evitar caché de información sensible o desactualizada.",
     "Datos recuperables en accesos posteriores, navegación coherente y respuestas sin almacenamiento indebido en caché.",
     "Revertir transacciones incompletas, cerrar sesiones al salir y presentar errores genéricos en producción con detalle disponible solo durante diagnóstico controlado."),
    ("RF-13", "Returnado controlado de turnos",
     "El sistema deberá permitir corregir la fecha y el horario de un APM con turno asignado sin alterar su estado ni perder el turno original.",
     "Ciclo, APM seleccionado por nombre o código de cliente, turnos asignados no entregados, nueva fecha, nueva franja horaria y observación obligatoria de hasta 500 caracteres.",
     "Habilitar temporalmente solo fecha y horario; mantener bloqueado el desplegable de estado en Turnado; solicitar confirmación; validar frecuencia, feriados y disponibilidad; guardar cada cambio como un evento histórico y volver a bloquear el APM al finalizar.",
     "Turno actualizado y bloqueado, observación más reciente visible en la grilla, contador acumulado por APM y registro histórico con analista, cliente, APM, provincia, localidad, frecuencia, remito, pedido, entrega, valores anteriores/nuevos y fecha/hora de modificación.",
     "Impedir Returnados sobre pedidos entregados, rechazar observaciones vacías o mayores a 500 caracteres, no incrementar el contador si la operación no se confirma y revertir toda la transacción ante un error."),
    ("RF-14", "Exportación histórica de Returnados",
     "El sistema deberá generar un archivo independiente con todos los eventos de Returnado, conservando una fila por modificación aun cuando un mismo APM haya sido Returnado varias veces.",
     "Ciclo y filtros actuales de Turnos —analista, estado, día y APM—, contraseña específica y registros del historial.",
     "Validar que el usuario pertenezca a Administrador/Axel, Customer o Seguridad; comprobar mediante hash la contraseña configurada fuera del repositorio; aplicar filtros y ordenar cronológicamente los eventos más recientes.",
     "Excel con fecha y hora de modificación, estado Turnado, analista, cliente, APM, provincia, localidad, frecuencia, remito, pedido, entrega, día planificado, turno/horario anterior y nuevo, observación y número acumulado de Returnado.",
     "Rechazar usuarios no autorizados, contraseña incorrecta o ciclo inválido; no almacenar la contraseña en texto plano ni incluir secretos en Git o en el archivo exportado."),
]

for index, req in enumerate(requirements):
    requirement_body = add_requirement(doc, *req)
    if index < len(requirements) - 1:
        requirement_body.add_run().add_break(WD_BREAK.PAGE)

doc.add_page_break()
heading(doc, "Requerimientos No-Funcionales", 2)

non_functional = [
    ("RNF-01 Desempeño", [
        "Las consultas paginadas deberán devolver la primera vista en un tiempo objetivo de hasta 3 segundos bajo carga operativa normal y disponibilidad del hosting.",
        "Las importaciones y exportaciones deberán procesarse sin bloquear permanentemente la sesión; el sistema deberá informar resultado o error controlado.",
        "Las consultas deberán filtrar en SQL y evitar cargar conjuntos completos cuando exista paginación.",
    ]),
    ("RNF-02 Confiabilidad", [
        "Las operaciones que actualizan múltiples registros deberán utilizar transacciones y revertirse completamente ante errores.",
        "Cada Returnado confirmado deberá producir exactamente un incremento del contador por APM y un registro histórico por pedido modificado.",
        "Los estados Entregado, Pendiente, Espera de confirmación y Turnado deberán calcularse con reglas consistentes en grillas, indicadores y exportaciones.",
        "Los valores nulos de fechas o guías deberán mantenerse vacíos y no convertirse en fechas ficticias.",
    ]),
    ("RNF-03 Disponibilidad", [
        "La aplicación deberá estar disponible durante la ventana operativa, sujeta a los límites del plan de MonsterASP y del servicio SQL contratado.",
        "El reinicio del proceso web no deberá eliminar datos persistidos, aunque podrá cerrar sesiones y limpiar bloqueos mantenidos en memoria.",
        "La sincronización de Canalizador deberá poder reintentarse manualmente si el disparador diario no se ejecuta.",
    ]),
    ("RNF-04 Seguridad", [
        "Las contraseñas de usuarios deberán almacenarse como hash y las credenciales de SQL/Web Deploy no deberán versionarse.",
        "La contraseña de exportación del histórico de Returnados deberá compararse mediante hash y mantenerse en App_Data/seguridad.config, fuera del repositorio.",
        "La aplicación deberá utilizar HTTPS, cookies HttpOnly/SameSite, autenticación de formularios protegida y encabezados de seguridad configurados en IIS.",
        "La integración Canalizador deberá autenticarse con HMAC-SHA256 y rechazar mensajes antiguos o alterados.",
        "La autorización deberá verificarse en el servidor además de ocultar controles visuales.",
        "En producción, los errores detallados deberán permanecer ocultos mediante customErrors=RemoteOnly salvo diagnóstico temporal autorizado.",
    ]),
    ("RNF-05 Mantenibilidad", [
        "La solución deberá mantener separación en capas Web, Negocio, Datos y Dominio.",
        "Las reglas de negocio deberán centralizarse y las consultas parametrizarse para reducir duplicación y riesgo de inyección SQL.",
        "Toda publicación deberá compilar sin errores y conservar Web.config y App_Data productivos mediante el perfil Web Deploy configurado.",
        "La documentación operativa deberá mantenerse sin contraseñas, hashes ni cadenas completas de conexión.",
    ]),
    ("RNF-06 Portabilidad", [
        "La aplicación deberá ejecutarse sobre IIS con .NET Framework 4.8 y SQL Server compatible con el esquema instalado.",
        "La interfaz deberá funcionar en navegadores modernos de escritorio con JavaScript habilitado.",
        "Los archivos exportados deberán abrirse con herramientas compatibles con Excel y PDF sin requerir componentes instalados en el servidor.",
    ]),
    ("RNF-07 Usabilidad y accesibilidad", [
        "Los formularios deberán utilizar etiquetas claras, mensajes en español y estados visuales consistentes.",
        "Las grillas deberán permitir filtros, paginación y lectura comprensible de fechas y estados.",
        "Las acciones restringidas no deberán mostrarse a perfiles no autorizados y los errores deberán indicar una acción posible sin exponer detalles técnicos.",
    ]),
    ("RNF-08 Respaldo y recuperación", [
        "Se deberá realizar un respaldo antes de publicaciones o cambios de esquema y mantener copias periódicas de la base según la capacidad del hosting.",
        "Los archivos productivos Web.config y App_Data/seguridad.config deberán respaldarse antes de cualquier edición directa.",
        "La recuperación deberá incluir restauración de base, conexión SQL, credenciales de aplicación y clave de Canalizador.",
    ]),
]

for title, items in non_functional:
    heading(doc, title, 3)
    add_bullets(doc, items)

doc.add_page_break()
heading(doc, "Restricciones", 2)
add_bullets(doc, [
    "La versión actual utiliza ASP.NET Web Forms sobre .NET Framework 4.8 y requiere IIS en Windows.",
    "La persistencia depende de SQL Server y del esquema incluido en la solución; las migraciones deben aplicarse en orden y con respaldo previo.",
    "El hosting MonsterASP puede imponer límites de conexiones, almacenamiento, procesos y disponibilidad propios del plan contratado.",
    "El Web.config productivo contiene configuración específica del entorno y no debe ser reemplazado por la cadena local Data Source=.\\SQLEXPRESS.",
    "App_Data/seguridad.config, contraseñas, hashes, perfiles de publicación y cadenas completas de conexión no deben almacenarse en GitHub.",
    "La sincronización Canalizador depende de Google Apps Script, de un disparador diario aproximado a las 08:00 y de una clave secreta coincidente entre Drive y la aplicación.",
    "La planificación automática se limita al programa Beta en los procesos expresamente implementados para dicho programa.",
    "Las reglas de SLA utilizan días hábiles, feriados configurados y bloques de 24 horas; todo cambio de criterio debe validarse con el área operativa.",
    "La exportación completa de Turnos está disponible para usuarios autenticados excepto Invitado; el histórico de Returnados se restringe a Administrador/Axel, Customer y Seguridad.",
    "La aplicación no reemplaza procesos externos de logística, despacho, facturación ni administración de la planilla Canalizador.",
])

heading(doc, "Criterios generales de aceptación", 2)
add_bullets(doc, [
    "La solución compila en configuración Release sin errores.",
    "Los roles pueden acceder únicamente a las funciones autorizadas.",
    "Las importaciones válidas actualizan los datos y las inválidas no dejan cambios parciales.",
    "Seguimiento, Indicadores y Turnos presentan datos consistentes para el mismo ciclo.",
    "El Excel completo incluye APM sin guía con campos vacíos y estado Pendiente.",
    "Un turno confirmado queda bloqueado; al Returnarlo solo se modifican fecha y horario, la observación es obligatoria y el estado permanece Turnado.",
    "Cada Returnado confirmado aparece como una fila independiente en el histórico y aumenta una sola vez el contador del APM.",
    "El histórico solo se exporta con un rol autorizado y la contraseña correcta, respetando los filtros activos de Turnos.",
    "Seguimiento permite filtrar por nombre de APM y Turnos muestra Remito, contador y última observación.",
    "La sincronización Canalizador válida actualiza SLA, sucursal, frecuencia y localidad; firmas inválidas son rechazadas.",
    "Una publicación conserva el Web.config y seguridad.config productivos.",
])

# Evita líneas viudas en los bloques de requisitos.
for paragraph in doc.paragraphs:
    if paragraph.style.name.startswith("Heading"):
        paragraph.paragraph_format.keep_with_next = True
        paragraph.paragraph_format.keep_together = True

OUTPUT.parent.mkdir(parents=True, exist_ok=True)
doc.save(OUTPUT)
print(OUTPUT)
