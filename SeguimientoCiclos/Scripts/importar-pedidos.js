(function () {
    function obtenerControl(sufijo) {
        return document.querySelector("[id$='" + sufijo + "']");
    }

    function actualizarCiclo() {
        var tipo = obtenerControl("ddlTipo");
        var ciclo = obtenerControl("ddlCiclo");
        var etiqueta = obtenerControl("lblCiclo");
        if (!tipo || !ciclo || !etiqueta) return;

        var requiereCiclo = tipo.value === "Pedidos" || tipo.value === "Turnos";
        ciclo.disabled = false;
        etiqueta.textContent = requiereCiclo ? "Ciclo" : "Ciclo (no requerido para el padrón)";
    }

    document.addEventListener("change", function (evento) {
        if (evento.target && evento.target.id.endsWith("ddlPrograma")) {
            var formulario = evento.target.form;
            if (formulario) formulario.submit();
            return;
        }

        if (evento.target && evento.target.id.endsWith("ddlTipo")) {
            actualizarCiclo();
        }
    });

    actualizarCiclo();
}());
