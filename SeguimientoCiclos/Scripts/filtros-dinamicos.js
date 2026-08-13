(function () {
    "use strict";

    document.addEventListener("change", function (evento) {
        var control = evento.target;
        if (!control || control.tagName !== "SELECT" ||
            control.getAttribute("data-filtro-dinamico") !== "true") {
            return;
        }

        var formulario = control.form;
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
