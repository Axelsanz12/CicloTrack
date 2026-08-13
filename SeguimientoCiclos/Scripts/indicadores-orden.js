(function () {
    "use strict";
    var resumen = document.getElementById("resumenDiario");
    var cumplimiento = document.getElementById("MainContent_pnlCumplimiento");
    if (resumen && cumplimiento && cumplimiento.parentNode) {
        cumplimiento.parentNode.insertBefore(resumen, cumplimiento);
    }
}());
