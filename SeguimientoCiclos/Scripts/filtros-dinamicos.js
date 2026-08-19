(function () {
    "use strict";

    document.addEventListener("change", function (evento) {
        var control = evento.target;
        if (!control || control.tagName !== "SELECT") {
            return;
        }

        var formulario = control.form;
        if (control.getAttribute("data-turno-automatico") === "true") {
            var turnoAutomatico = formulario &&
                formulario.querySelector("input[name='turnoAutomatico']");
            if (turnoAutomatico) {
                var filtroDinamico = formulario.querySelector(
                    "input[name='filtroDinamico']");
                if (filtroDinamico) {
                    filtroDinamico.value = "";
                }
                turnoAutomatico.value = control.name || control.id;
                formulario.submit();
            }
            return;
        }

        if (control.getAttribute("data-filtro-dinamico") !== "true") {
            return;
        }
        var nombreMarca = control.getAttribute("data-postback-marca") ||
            "filtroDinamico";
        var marca = formulario &&
            formulario.querySelector("input[name='" + nombreMarca + "']");
        if (!marca) {
            return;
        }

        marca.value = control.name || control.id;
        formulario.submit();
    });
}());
