<%@ Page Title="Seguimiento" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Seguimiento.aspx.cs" Inherits="SeguimientoCiclos.Seguimiento" %>
<asp:Content ID="Contenido" ContentPlaceHolderID="MainContent" runat="server">
    <h1 class="h2">Seguimiento</h1>
    <p class="text-muted">Estado de los APM y pedidos del ciclo.</p>
    <asp:Panel ID="pnlUltimaActualizacion" runat="server" Visible="false" CssClass="alert alert-info py-2 mb-3">
        <strong>Última actualización de recetas:</strong> <asp:Label ID="lblUltimaActualizacion" runat="server" />
    </asp:Panel>
    <input type="hidden" name="filtroDinamico" value="" />
    <asp:Panel ID="pnlMensaje" runat="server" Visible="false" CssClass="alert alert-danger">
        <asp:Label ID="lblMensaje" runat="server" />
    </asp:Panel>
    <asp:Panel ID="pnlAvisos" runat="server" Visible="false" CssClass="alert alert-warning py-2 mb-3">
        <asp:Label ID="lblAvisos" runat="server" />
    </asp:Panel>
    <div class="card shadow-sm mb-4"><div class="card-body">
        <div class="row g-3">
            <div class="col-lg-4">
                <label class="form-label">Programa</label>
                <asp:DropDownList ID="ddlPrograma" runat="server" CssClass="form-select" data-filtro-dinamico="true" />
            </div>
            <div class="col-lg-4">
                <label class="form-label">Ciclo</label>
                <asp:DropDownList ID="ddlCiclo" runat="server" CssClass="form-select" data-filtro-dinamico="true" />
            </div>
            <div class="col-lg-4">
                <label class="form-label">Día</label>
                <asp:DropDownList ID="ddlDia" runat="server" CssClass="form-select" data-filtro-dinamico="true">
                    <asp:ListItem Text="Todos" Value="" />
                    <asp:ListItem Text="Día 1" Value="1" />
                    <asp:ListItem Text="Día 2" Value="2" />
                    <asp:ListItem Text="Día 3" Value="3" />
                    <asp:ListItem Text="Día 4" Value="4" />
                    <asp:ListItem Text="Día 5" Value="5" />
                    <asp:ListItem Text="Día 6" Value="6" />
                    <asp:ListItem Text="Día 7" Value="7" />
                    <asp:ListItem Text="Día 8" Value="8" />
                </asp:DropDownList>
            </div>
            <div class="col-lg-3">
                <label class="form-label">Remito</label>
                <asp:DropDownList ID="ddlRemito" runat="server" CssClass="form-select" data-filtro-dinamico="true">
                    <asp:ListItem Text="Todos" Value="" />
                    <asp:ListItem Text="Con remito" Value="Con" />
                    <asp:ListItem Text="Sin remito" Value="Sin" />
                </asp:DropDownList>
            </div>
            <div class="col-lg-3">
                <label class="form-label">Entrega</label>
                <asp:DropDownList ID="ddlEntrega" runat="server" CssClass="form-select" data-filtro-dinamico="true">
                    <asp:ListItem Text="Todas" Value="" />
                    <asp:ListItem Text="Entregado" Value="Entregado" />
                    <asp:ListItem Text="Pendiente" Value="Pendiente" />
                </asp:DropDownList>
            </div>
            <div class="col-lg-3">
                <label class="form-label" for="<%= txtNumeroPedido.ClientID %>">Nro. de pedido</label>
                <asp:TextBox ID="txtNumeroPedido" runat="server" CssClass="form-control"
                    MaxLength="50" placeholder="Buscar pedido" />
            </div>
            <div class="col-lg-3">
                <label class="form-label" for="<%= txtNumeroGuia.ClientID %>">Nro. de remito</label>
                <asp:TextBox ID="txtNumeroGuia" runat="server" CssClass="form-control"
                    MaxLength="50" placeholder="Ej.: 1001" />
            </div>
            <div class="col-lg-3">
                <label class="form-label">Guía generada</label>
                <asp:DropDownList ID="ddlGuiaGestionada" runat="server" CssClass="form-select" data-filtro-dinamico="true">
                    <asp:ListItem Text="Todas" Value="" />
                    <asp:ListItem Text="Con guía generada" Value="Con" />
                    <asp:ListItem Text="Sin guía generada" Value="Sin" />
                </asp:DropDownList>
            </div>
            <div class="col-lg-3">
                <label class="form-label" for="<%= txtFiltroApm.ClientID %>">APM</label>
                <asp:TextBox ID="txtFiltroApm" runat="server" CssClass="form-control"
                    MaxLength="200" placeholder="Buscar por nombre" />
            </div>
            <asp:Panel ID="pnlReplanificacion" runat="server" CssClass="col-lg-3">
                <label class="form-label" for="<%= txtDiasPlanificacion.ClientID %>">Días para replanificar</label>
                <asp:TextBox ID="txtDiasPlanificacion" runat="server" CssClass="form-control"
                    TextMode="Number" min="1" max="365" placeholder="Ej.: 5" />
                <div class="form-text">Calcula la capacidad automáticamente.</div>
            </asp:Panel>
            <asp:Panel ID="pnlModoReplanificacion" runat="server" CssClass="col-lg-3">
                <label class="form-label">Modo de replanificación</label>
                <asp:DropDownList ID="ddlModoReplanificacion" runat="server" CssClass="form-select">
                    <asp:ListItem Text="Conservar días manuales" Value="Conservar" />
                    <asp:ListItem Text="Replanificar todo" Value="Completa" />
                </asp:DropDownList>
                <div class="form-text">El SLA y la prioridad siempre se respetan.</div>
            </asp:Panel>
            <div class="col-12">
                <div class="acciones-seguimiento">
                    <asp:Button ID="btnAplicarFiltros" runat="server"
                        CssClass="btn btn-outline-primary"
                        Text="Aplicar filtros"
                        CausesValidation="false"
                        OnClick="btnAplicarFiltros_Click" />
                    <asp:Button ID="btnLimpiarFiltros" runat="server"
                        CssClass="btn btn-outline-secondary"
                        Text="Limpiar filtros"
                        CausesValidation="false"
                        OnClick="btnLimpiarFiltros_Click" />
                    <asp:Button ID="btnExportar" runat="server"
                        CssClass="btn btn-outline-success"
                        Text="Exportar a Excel"
                        OnClick="btnExportar_Click" />
                </div>
            </div>
            <asp:Panel ID="pnlBotonReplanificar" runat="server" CssClass="col-12">
                <div class="acciones-seguimiento acciones-replanificacion">
                <asp:Button ID="btnReplanificar" runat="server"
                    CssClass="btn btn-warning"
                    Text="Replanificar"
                    OnClick="btnReplanificar_Click"
                    OnClientClick="return confirm('¿Confirma la replanificación del ciclo seleccionado?');" />
                </div>
            </asp:Panel>
        </div>
    </div></div>

    <asp:Panel ID="pnlIndicadores" runat="server" CssClass="row g-3 mb-4">
        <div class="col-6 col-lg-2">
            <div class="card shadow-sm h-100 indicador-card">
                <div class="card-body">
                    <div class="text-muted small">APM</div>
                    <asp:Label ID="lblTotalApm" runat="server" CssClass="fs-3 fw-semibold" Text="0" />
                </div>
            </div>
        </div>
        <div class="col-6 col-lg-2">
            <div class="card shadow-sm h-100 indicador-card">
                <div class="card-body">
                    <div class="text-muted small">Pedidos</div>
                    <asp:Label ID="lblConPedido" runat="server" CssClass="fs-3 fw-semibold text-primary" Text="0" />
                </div>
            </div>
        </div>
        <div class="col-6 col-lg-2">
            <div class="card shadow-sm h-100 indicador-card">
                <div class="card-body">
                    <div class="text-muted small">Guías generadas</div>
                    <asp:Label ID="lblGuiasGestionadas" runat="server" CssClass="fs-3 fw-semibold text-info" Text="0" />
                    <span class="d-block small text-muted"></span>
                </div>
            </div>
        </div>
        <div class="col-6 col-lg-2">
            <div class="card shadow-sm h-100 indicador-card">
                <div class="card-body">
                    <div class="text-muted small">Remitidos</div>
                    <asp:Label ID="lblRemitidos" runat="server" CssClass="fs-3 fw-semibold text-warning" Text="0" />
                    <asp:Label ID="lblPorcentajeRemitidos" runat="server" CssClass="d-block small text-muted" Text="0%" />
                </div>
            </div>
        </div>
        <div class="col-6 col-lg-2">
            <div class="card shadow-sm h-100 indicador-card">
                <div class="card-body">
                    <div class="text-muted small">Entregados</div>
                    <asp:Label ID="lblEntregados" runat="server" CssClass="fs-3 fw-semibold text-success" Text="0" />
                    <asp:Label ID="lblPorcentajeEntregados" runat="server" CssClass="d-block small text-muted" Text="0%" />
                </div>
            </div>
        </div>
        <div class="col-6 col-lg-2">
            <div class="card shadow-sm h-100 indicador-card">
                <div class="card-body">
                    <div class="text-muted small">Pendientes entrega</div>
                    <asp:Label ID="lblPendientesEntrega" runat="server" CssClass="fs-3 fw-semibold text-danger" Text="0" />
                </div>
            </div>
        </div>
    </asp:Panel>

    <div class="card shadow-sm"><div class="table-responsive grid-contenedor">
        <asp:GridView ID="gvSeguimiento" runat="server" AutoGenerateColumns="false"
            CssClass="table table-striped table-hover mb-0 grid-seguimiento" GridLines="None"
            EmptyDataText="No hay datos para mostrar." AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gvSeguimiento_PageIndexChanging"
            OnRowDataBound="gvSeguimiento_RowDataBound">
            <Columns>
                <asp:BoundField DataField="OrdenPlanificacion" HeaderText="Orden" />
                <asp:BoundField DataField="DiaPlanificado" HeaderText="Día planificado" />
                <asp:BoundField DataField="FechaPlanificada" HeaderText="Fecha"
                    DataFormatString="{0:dd/MM/yyyy}" />
                <asp:BoundField DataField="ClienteCodigo" HeaderText="Cliente" />
                <asp:BoundField DataField="Fantasia" HeaderText="APM" />
                <asp:BoundField DataField="TiempoEntregaHoras" HeaderText="SLA (h)" />
                <asp:BoundField DataField="CantidadLineas" HeaderText="Líneas" />
                <asp:BoundField DataField="CantidadTotal" HeaderText="Cantidad"
                    DataFormatString="{0:0.###}" NullDisplayText="Sin dato" />
                <asp:BoundField DataField="Provincia" HeaderText="Provincia" />
                <asp:BoundField DataField="Localidad" HeaderText="Localidad" />
                <asp:BoundField DataField="Analista" HeaderText="Analista" />
                <asp:BoundField DataField="NumeroPedidoMulti" HeaderText="NroPed" />
                <asp:BoundField DataField="Pedido" HeaderText="Pedido" />
                <asp:BoundField DataField="Remito" HeaderText="Nro. de remito" />
                <asp:BoundField DataField="NumeroEntrega" HeaderText="Guia" />
                <asp:BoundField DataField="Estado" HeaderText="Estado" />
            </Columns>
        </asp:GridView>
    </div></div>
</asp:Content>

<asp:Content ID="ScriptsPagina" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: ResolveUrl("~/Scripts/filtros-dinamicos.js") %>"></script>
</asp:Content>
