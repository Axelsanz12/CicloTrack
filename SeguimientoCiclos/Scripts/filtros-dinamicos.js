(function () {
    "use strict";

    document.addEventListener("change", function (evento) {
        var control = evento.target;
        if (!control || control.tagName !== "SELECT" ||
            control.getAttribute("data-filtro-dinamico") !== "true") {
            return;
        }

        var formulario = control.form;
        var marca = formulario &&
            formulario.querySelector("input[name='filtroDinamico']");
        if (!marca) {
            return;
        }

        marca.value = control.id;
        formulario.submit();
    });
}());
