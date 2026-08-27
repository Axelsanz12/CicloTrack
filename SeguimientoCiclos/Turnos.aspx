<%@ Page Title="Turnos" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    MaintainScrollPositionOnPostBack="true"
    CodeBehind="Turnos.aspx.cs" Inherits="SeguimientoCiclos.Turnos" %>

<asp:Content ID="Contenido" ContentPlaceHolderID="MainContent" runat="server">
    <h1 class="h2">Turnos</h1>
    <p class="text-muted">
        Asignación de turnos por analista, APM y frecuencia de entrega.
    </p>

    <input type="hidden" name="filtroDinamico" value="" />
    <input type="hidden" id="urlGuardarTurno" data-url="<%: ResolveUrl("~/Turnos.aspx/GuardarTurnoAjax") %>" />
    <asp:Panel ID="pnlMensaje" runat="server" Visible="false" role="alert">
        <asp:Label ID="lblMensaje" runat="server" />
    </asp:Panel>

    <div class="card shadow-sm mb-4">
        <div class="card-body">
            <div class="row g-3">
                <div class="col-md-2">
                    <label class="form-label">Programa</label>
                    <asp:DropDownList ID="ddlPrograma" runat="server"
                        CssClass="form-select" Enabled="false" />
                </div>
                <div class="col-md-2">
                    <label class="form-label">Ciclo</label>
                    <asp:DropDownList ID="ddlCiclo" runat="server" CssClass="form-select"
                        data-filtro-dinamico="true" />
                </div>
                <div class="col-md-2">
                    <label class="form-label">Analista</label>
                    <asp:DropDownList ID="ddlAnalista" runat="server" CssClass="form-select"
                        data-filtro-dinamico="true" />
                </div>
                <div class="col-md-3">
                    <label class="form-label">Día planificado</label>
                    <asp:DropDownList ID="ddlDia" runat="server" CssClass="form-select"
                        data-filtro-dinamico="true" />
                </div>
                <div class="col-md-3">
                    <label class="form-label">Estado de turno</label>
                    <asp:DropDownList ID="ddlEstado" runat="server" CssClass="form-select"
                        data-filtro-dinamico="true">
                        <asp:ListItem Text="Todos" Value="" />
                        <asp:ListItem Text="Pendiente" Value="Pendiente" />
                        <asp:ListItem Text="Espera de confirmación"
                            Value="Espera de confirmación" />
                        <asp:ListItem Text="Turnado" Value="Turnado" />
                        <asp:ListItem Text="Entregado" Value="Entregado" />
                    </asp:DropDownList>
                </div>
            </div>
            <asp:Button ID="btnExportar" runat="server"
                CssClass="btn btn-outline-success mt-3"
                Text="Exportar a Excel"
                OnClick="btnExportar_Click" />
            <asp:Button ID="btnExportarCompleto" runat="server"
                CssClass="btn btn-success mt-3 ms-2"
                Text="Exportar turnos completo"
                OnClick="btnExportarCompleto_Click" />
            <asp:Panel ID="pnlReturnado" runat="server" CssClass="border-top mt-3 pt-3">
                <div class="row g-2 align-items-end">
                    <div class="col-md-4">
                        <label class="form-label">Buscar APM para returnar</label>
                        <asp:TextBox ID="txtBuscarApmReturnado" runat="server"
                            CssClass="form-control"
                            placeholder="Escriba nombre o código"
                            autocomplete="off" />
                    </div>
                    <div class="col-md-5">
                        <label class="form-label">APM seleccionado</label>
                        <asp:DropDownList ID="ddlApmReturnado" runat="server"
                            CssClass="form-select" />
                    </div>
                    <div class="col-md-3">
                        <asp:Button ID="btnReturnar" runat="server"
                            CssClass="btn btn-warning w-100"
                            Text="Returnar"
                            CausesValidation="false"
                            OnClick="btnReturnar_Click" />
                    </div>
                    <div class="col-12">
                        <label class="form-label">Observación del Returnado</label>
                        <asp:TextBox ID="txtObservacionReturnado" runat="server"
                            CssClass="form-control" TextMode="MultiLine" Rows="2"
                            MaxLength="500" placeholder="Obligatoria al confirmar" />
                    </div>
                </div>
                <div class="form-text">
                    Solo se habilitan la fecha y el horario de turnos asignados que todavía no fueron entregados.
                </div>
            </asp:Panel>
            <asp:Panel ID="pnlExportarHistorial" runat="server" CssClass="border-top mt-3 pt-3">
                <div class="row g-2 align-items-end">
                    <div class="col-md-5"><label class="form-label">Contraseña del histórico</label>
                        <asp:TextBox ID="txtPasswordHistorial" runat="server" CssClass="form-control"
                            TextMode="Password" autocomplete="new-password" /></div>
                    <div class="col-md-4"><asp:Button ID="btnExportarHistorial" runat="server"
                        CssClass="btn btn-outline-dark w-100" Text="Exportar histórico de Returnados"
                        OnClick="btnExportarHistorial_Click" /></div>
                </div>
            </asp:Panel>
        </div>
    </div>

    <asp:Panel ID="pnlIndicadoresTurnos" runat="server" CssClass="row g-3 mb-4">
        <div class="col-6 col-lg">
            <div class="card shadow-sm h-100 indicador-card"><div class="card-body">
                <div class="text-muted small">Total</div>
                <asp:Label ID="lblTotalTurnos" runat="server" CssClass="fs-3 fw-semibold" Text="0" />
            </div></div>
        </div>
        <div class="col-6 col-lg">
            <div class="card shadow-sm h-100 indicador-card"><div class="card-body">
                <div class="text-muted small">Pendientes</div>
                <asp:Label ID="lblTurnosPendientes" runat="server" CssClass="fs-3 fw-semibold text-secondary" Text="0" />
            </div></div>
        </div>
        <div class="col-6 col-lg">
            <div class="card shadow-sm h-100 indicador-card"><div class="card-body">
                <div class="text-muted small">En espera</div>
                <asp:Label ID="lblTurnosEnEspera" runat="server" CssClass="fs-3 fw-semibold text-warning" Text="0" />
            </div></div>
        </div>
        <div class="col-6 col-lg">
            <div class="card shadow-sm h-100 indicador-card"><div class="card-body">
                <div class="text-muted small">Turnados</div>
                <asp:Label ID="lblTurnosTurnados" runat="server" CssClass="fs-3 fw-semibold text-primary" Text="0" />
            </div></div>
        </div>
        <div class="col-6 col-lg">
            <div class="card shadow-sm h-100 indicador-card"><div class="card-body">
                <div class="text-muted small">Entregados</div>
                <asp:Label ID="lblTurnosEntregados" runat="server" CssClass="fs-3 fw-semibold text-success" Text="0" />
            </div></div>
        </div>
    </asp:Panel>

    <div class="table-responsive grid-contenedor">
        <asp:GridView ID="gvTurnos" runat="server"
            AutoGenerateColumns="false"
            DataKeyNames="PedidoId,ClienteCodigo,FechaTurno,FranjaHoraria,EstadoTurno"
            CssClass="table table-striped table-hover align-middle mb-0 grid-turnos"
            AllowPaging="true"
            PageSize="20"
            OnPageIndexChanging="gvTurnos_PageIndexChanging"
            OnRowDataBound="gvTurnos_RowDataBound"
            EmptyDataText="No hay pedidos para los filtros seleccionados.">
            <Columns>
                <asp:TemplateField HeaderText="Estado de turno">
                    <ItemTemplate>
                        <asp:DropDownList ID="ddlEstadoTurno" runat="server" CssClass="form-select form-select-sm"
                            data-turno-automatico="true" data-turno-campo="estado">
                            <asp:ListItem Text="Pendiente" Value="Pendiente" />
                            <asp:ListItem Text="Espera de confirmación" Value="Espera de confirmación" />
                            <asp:ListItem Text="Turnado" Value="Turnado" />
                            <asp:ListItem Text="Entregado" Value="Entregado" />
                        </asp:DropDownList>
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Disponible desde">
                    <ItemTemplate><asp:Label ID="lblDisponibleDesde" runat="server" /></ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Turno">
                    <ItemTemplate><asp:DropDownList ID="ddlFechaTurno" runat="server" CssClass="form-select form-select-sm"
                        data-turno-automatico="true" data-turno-campo="fecha" /></ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Horario">
                    <ItemTemplate><asp:DropDownList ID="ddlFranja" runat="server" CssClass="form-select form-select-sm"
                        data-turno-automatico="true" data-turno-campo="franja" /></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="Analista" HeaderText="Analista" />
                <asp:BoundField DataField="ClienteCodigo" HeaderText="Cliente" />
                <asp:BoundField DataField="Apm" HeaderText="APM" />
                <asp:BoundField DataField="CantidadReturnados" HeaderText="Returnados" />
                <asp:BoundField DataField="UltimaObservacion" HeaderText="Última observación" />
                <asp:BoundField DataField="Provincia" HeaderText="Provincia" />
                <asp:BoundField DataField="Localidad" HeaderText="Localidad" />
                <asp:BoundField DataField="FrecuenciaEntrega" HeaderText="Frecuencia" />
                <asp:BoundField DataField="FechaPlanificada"
                    HeaderText="Día planificado"
                    DataFormatString="{0:dd/MM/yyyy}" />
                <asp:BoundField DataField="NumeroEntrega" HeaderText="Nro. entrega" />
                <asp:BoundField DataField="Remito" HeaderText="Remito" />
            </Columns>
            <PagerStyle CssClass="pagination-container" />
        </asp:GridView>
    </div>
</asp:Content>

<asp:Content ID="ScriptsPagina" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: ResolveUrl("~/Scripts/filtros-dinamicos.js?v=20260819b") %>"></script>
    <script>
        (function () {
            "use strict";
            document.addEventListener("DOMContentLoaded", function () {
                var buscar = document.getElementById("<%= txtBuscarApmReturnado.ClientID %>");
                var lista = document.getElementById("<%= ddlApmReturnado.ClientID %>");
                if (!buscar || !lista) return;

                var opciones = Array.prototype.map.call(lista.options, function (opcion) {
                    return { value: opcion.value, text: opcion.text };
                });

                buscar.addEventListener("input", function () {
                    var texto = (buscar.value || "").toLocaleLowerCase();
                    var seleccionado = lista.value;
                    lista.options.length = 0;
                    opciones.forEach(function (opcion) {
                        if (!texto || opcion.text.toLocaleLowerCase().indexOf(texto) >= 0) {
                            lista.add(new Option(opcion.text, opcion.value));
                        }
                    });
                    if (Array.prototype.some.call(lista.options, function (opcion) {
                        return opcion.value === seleccionado;
                    })) lista.value = seleccionado;
                });
            });
        }());
    </script>
</asp:Content>
