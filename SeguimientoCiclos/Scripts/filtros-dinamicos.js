(function () {
    "use strict";

    function mostrarNotificacionTurnos(mensaje, correcto) {
        var notificacion = document.createElement("div");
        notificacion.className = "notificacion-turnos " +
            (correcto
                ? "notificacion-turnos-exito"
                : "notificacion-turnos-error");
        notificacion.setAttribute("role", "status");
        notificacion.textContent = mensaje;
        document.body.appendChild(notificacion);

        window.setTimeout(function () {
            notificacion.classList.add("notificacion-turnos-oculta");
            window.setTimeout(function () {
                if (notificacion.parentNode) {
                    notificacion.parentNode.removeChild(notificacion);
                }
            }, 220);
        }, 3200);
    }

    document.addEventListener("DOMContentLoaded", function () {
        var origen = document.querySelector(".notificacion-turnos-datos");
        if (origen && origen.textContent.trim()) {
            mostrarNotificacionTurnos(
                origen.textContent.trim(),
                origen.classList.contains("notificacion-turnos-exito"));
        }
    });

    function guardarTurnoEnSegundoPlano(control) {
        var fila = control.closest("tr");
        var url = document.querySelector("#urlGuardarTurno");
        if (!fila || !url || !url.getAttribute("data-url")) {
            mostrarNotificacionTurnos("No se pudo preparar el guardado del turno.", false);
            return;
        }

        var pedidoId = parseInt(control.getAttribute("data-pedido-id"), 10);
        var fecha = fila.querySelector("[data-turno-campo='fecha']");
        var franja = fila.querySelector("[data-turno-campo='franja']");
        var estado = fila.querySelector("[data-turno-campo='estado']");
        if (!pedidoId || !fecha || !franja || !estado) {
            mostrarNotificacionTurnos("No se pudo identificar el turno a guardar.", false);
            return;
        }

        var controles = fila.querySelectorAll("[data-turno-automatico='true']");
        var mantenerBloqueado = false;
        controles.forEach(function (item) { item.disabled = true; });
        window.fetch(url.getAttribute("data-url"), {
            method: "POST",
            credentials: "same-origin",
            headers: {
                "Content-Type": "application/json; charset=utf-8",
                "X-Requested-With": "XMLHttpRequest"
            },
            body: JSON.stringify({
                pedidoId: pedidoId,
                fechaTurno: fecha.value || "",
                franjaHoraria: franja.value || "",
                estado: estado.value || ""
            })
        })
        .then(function (respuesta) {
            if (!respuesta.ok) {
                throw new Error("No se pudo guardar el turno.");
            }
            return respuesta.json();
        })
        .then(function (respuesta) {
            var resultado = respuesta.d || respuesta;
            mostrarNotificacionTurnos(
                resultado.Mensaje || "Turno actualizado.",
                resultado.Correcto === true);
            mantenerBloqueado = resultado.Correcto === true &&
                estado.value === "Turnado";
        })
        .catch(function (error) {
            mostrarNotificacionTurnos(error.message || "No se pudo guardar el turno.", false);
        })
        .finally(function () {
            controles.forEach(function (item) {
                item.disabled = mantenerBloqueado;
            });
        });
    }

    document.addEventListener("change", function (evento) {
        var control = evento.target;
        if (!control || control.tagName !== "SELECT") {
            return;
        }

        var formulario = control.form;
        if (control.getAttribute("data-turno-automatico") === "true") {
            guardarTurnoEnSegundoPlano(control);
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
