<%@ Page Title="Turnos" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Turnos.aspx.cs" Inherits="SeguimientoCiclos.Turnos" %>

<asp:Content ID="Contenido" ContentPlaceHolderID="MainContent" runat="server">
    <h1 class="h2">Turnos</h1>
    <p class="text-muted">
        Asignación de turnos por analista, APM y frecuencia de entrega.
    </p>

    <input type="hidden" name="filtroDinamico" value="" />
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
            CssClass="table table-striped table-hover align-middle mb-0 grid-turnos"
            DataKeyNames="PedidoId"
            AllowPaging="true"
            PageSize="20"
            OnPageIndexChanging="gvTurnos_PageIndexChanging"
            OnRowDataBound="gvTurnos_RowDataBound"
            OnRowCommand="gvTurnos_RowCommand"
            EmptyDataText="No hay pedidos para los filtros seleccionados.">
            <Columns>
                <asp:BoundField DataField="Analista" HeaderText="Analista" />
                <asp:BoundField DataField="ClienteCodigo" HeaderText="Cliente" />
                <asp:BoundField DataField="Apm" HeaderText="APM" />
                <asp:BoundField DataField="Provincia" HeaderText="Provincia" />
                <asp:BoundField DataField="Localidad" HeaderText="Localidad" />
                <asp:BoundField DataField="FrecuenciaEntrega" HeaderText="Frecuencia" />
                <asp:BoundField DataField="FechaPlanificada"
                    HeaderText="Día planificado"
                    DataFormatString="{0:dd/MM/yyyy}" />
                <asp:BoundField DataField="NumeroEntrega" HeaderText="Nro. entrega" />
                <asp:TemplateField HeaderText="Fecha de turno">
                    <ItemTemplate>
                        <asp:DropDownList ID="ddlFechaTurno" runat="server"
                            CssClass="form-select form-select-sm" />
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Rango horario">
                    <ItemTemplate>
                        <asp:DropDownList ID="ddlFranja" runat="server"
                            CssClass="form-select form-select-sm" />
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Estado de turno">
                    <ItemTemplate>
                        <asp:DropDownList ID="ddlEstadoTurno" runat="server"
                            CssClass="form-select form-select-sm">
                            <asp:ListItem Text="Pendiente" Value="Pendiente" />
                            <asp:ListItem Text="Espera de confirmación"
                                Value="Espera de confirmación" />
                            <asp:ListItem Text="Turnado" Value="Turnado" />
                            <asp:ListItem Text="Entregado" Value="Entregado" />
                        </asp:DropDownList>
                        <asp:HiddenField ID="hfFrecuencia" runat="server" />
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Acción">
                    <ItemTemplate>
                        <asp:Button ID="btnGuardarTurno" runat="server"
                            CssClass="btn btn-sm btn-primary"
                            Text="Guardar"
                            CommandName="GuardarTurno"
                            CommandArgument='<%# Eval("PedidoId") %>' />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
            <PagerStyle CssClass="pagination-container" />
        </asp:GridView>
    </div>
</asp:Content>

<asp:Content ID="ScriptsPagina" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: ResolveUrl("~/Scripts/filtros-dinamicos.js") %>"></script>
</asp:Content>
