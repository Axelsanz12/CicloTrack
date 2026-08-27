<%@ Page Title="Planificación" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Planificacion.aspx.cs" Inherits="SeguimientoCiclos.Planificacion" %>
<asp:Content ID="Contenido" ContentPlaceHolderID="MainContent" runat="server">
    <h1 class="h2">Planificación y APM</h1>
    <p class="text-muted">Configuración operativa del programa. Los cambios se guardan para todos sus ciclos y se usan en la próxima replanificación.</p>
    <asp:Panel ID="pnlMensaje" runat="server" Visible="false" CssClass="alert alert-info"><asp:Label ID="lblMensaje" runat="server" /></asp:Panel>
    <div class="card shadow-sm mb-4"><div class="card-body"><div class="row g-3">
        <div class="col-md-6"><label class="form-label">Programa</label><asp:DropDownList ID="ddlPrograma" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="ddlPrograma_SelectedIndexChanged" /></div>
        <div class="col-md-6"><label class="form-label">Ciclo</label><asp:DropDownList ID="ddlCiclo" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="ddlCiclo_SelectedIndexChanged" /></div>
    </div></div></div>
    <div class="card shadow-sm"><div class="card-header bg-white d-flex flex-wrap justify-content-between gap-2 align-items-center"><div><strong>APM del ciclo</strong><span class="text-muted ms-2 small">Día manual vacío: automático.</span></div><div class="d-flex gap-2"><div class="input-group input-group-sm filtro-apm"><asp:TextBox ID="txtFiltroApm" runat="server" CssClass="form-control" MaxLength="200" placeholder="Buscar por APM o código" /><asp:Button ID="btnFiltrarApm" runat="server" CssClass="btn btn-outline-primary" Text="Buscar" CausesValidation="false" OnClick="btnFiltrarApm_Click" /></div><asp:Button ID="btnExportarPlanificacion" runat="server" CssClass="btn btn-sm btn-outline-success" Text="Exportar" CausesValidation="false" OnClick="btnExportarPlanificacion_Click" /></div></div>
        <div class="table-responsive planificacion-grid"><asp:GridView ID="gvApms" runat="server" AutoGenerateColumns="false" DataKeyNames="Id" CssClass="table table-hover align-middle mb-0" OnRowCommand="gvApms_RowCommand" AllowPaging="true" PageSize="10" OnPageIndexChanging="gvApms_PageIndexChanging" EmptyDataText="No hay APM configurados para este ciclo."><PagerSettings Mode="NextPreviousFirstLast" FirstPageText="« Inicio" PreviousPageText="‹ Anterior" NextPageText="Siguiente ›" LastPageText="Fin »" Position="Bottom" /><PagerStyle CssClass="planificacion-pager" HorizontalAlign="Center" />
            <Columns>
                <asp:BoundField DataField="ClienteCodigo" HeaderText="Código cliente" />
                <asp:BoundField DataField="Fantasia" HeaderText="APM" />
                <asp:BoundField DataField="Provincia" HeaderText="Provincia" />
                <asp:BoundField DataField="Localidad" HeaderText="Localidad" />
                <asp:TemplateField HeaderText="SLA (h)"><ItemTemplate><asp:TextBox ID="txtSla" runat="server" CssClass="form-control form-control-sm" Text='<%# Bind("TiempoEntregaHoras") %>' TextMode="Number" min="0" max="720" /></ItemTemplate></asp:TemplateField>
                <asp:TemplateField HeaderText="Frecuencia"><ItemTemplate><asp:TextBox ID="txtFrecuencia" runat="server" CssClass="form-control form-control-sm" Text='<%# Bind("FrecuenciaEntrega") %>' MaxLength="250" /></ItemTemplate></asp:TemplateField>
                <asp:TemplateField HeaderText="Analista"><ItemTemplate><asp:TextBox ID="txtAnalista" runat="server" CssClass="form-control form-control-sm" Text='<%# Bind("Analista") %>' MaxLength="150" /></ItemTemplate></asp:TemplateField>
                <asp:TemplateField HeaderText="Día manual"><ItemTemplate><asp:TextBox ID="txtDiaManual" runat="server" CssClass="form-control form-control-sm" Text='<%# Bind("DiaPlanificadoManual") %>' TextMode="Number" min="1" max="365" placeholder="Auto" /></ItemTemplate></asp:TemplateField>
                <asp:BoundField DataField="Pedidos" HeaderText="Pedidos" />
                <asp:TemplateField><ItemTemplate><asp:TextBox ID="txtPrioridad" runat="server" CssClass="d-none" Text='<%# Bind("PrioridadManual") %>' /><div class="d-flex gap-1"><asp:Button ID="btnGuardar" runat="server" Text="Guardar" CssClass="btn btn-sm btn-primary" CommandName="GuardarApm" CommandArgument="<%# Container.DisplayIndex %>" /><asp:Button ID="btnEliminar" runat="server" Text="Eliminar" CssClass="btn btn-sm btn-outline-danger" CommandName="EliminarApm" CommandArgument="<%# Container.DisplayIndex %>" CausesValidation="false" OnClientClick="return confirm('¿Eliminar este APM de la base y de todos los ciclos sin pedidos? Los ciclos con pedidos se conservan como historial.');" /></div></ItemTemplate></asp:TemplateField>
            </Columns>
        </asp:GridView></div>
    </div>
    <div class="card shadow-sm mt-4"><div class="card-header bg-white"><strong>Agregar APM al ciclo</strong></div><div class="card-body"><div class="row g-3">
        <div class="col-md-3"><label class="form-label">Código</label><asp:TextBox ID="txtNuevoCodigo" runat="server" CssClass="form-control" MaxLength="30" /></div>
        <div class="col-md-5"><label class="form-label">Nombre / fantasía</label><asp:TextBox ID="txtNuevoFantasia" runat="server" CssClass="form-control" MaxLength="200" /></div>
        <div class="col-md-2"><label class="form-label">SLA (h)</label><asp:TextBox ID="txtNuevoSla" runat="server" CssClass="form-control" TextMode="Number" min="0" max="720" /></div>
        <div class="col-md-2"><label class="form-label">Código postal</label><asp:TextBox ID="txtNuevoCodigoPostal" runat="server" CssClass="form-control" MaxLength="10" /></div>
        <div class="col-md-3"><label class="form-label">Provincia</label><asp:TextBox ID="txtNuevaProvincia" runat="server" CssClass="form-control" MaxLength="100" /></div>
        <div class="col-md-3"><label class="form-label">Localidad</label><asp:TextBox ID="txtNuevaLocalidad" runat="server" CssClass="form-control" MaxLength="150" /></div>
        <div class="col-md-2"><label class="form-label">Analista</label><asp:DropDownList ID="ddlNuevoAnalista" runat="server" CssClass="form-select" /></div>
        <div class="col-md-4"><label class="form-label">Frecuencia</label><asp:TextBox ID="txtNuevaFrecuencia" runat="server" CssClass="form-control" MaxLength="250" placeholder="Ej.: Lunes, miércoles y viernes" /></div>
        <div class="col-12"><asp:Button ID="btnAgregarApm" runat="server" CssClass="btn btn-outline-primary" Text="Agregar APM" OnClick="btnAgregarApm_Click" /></div>
    </div></div></div>
</asp:Content>
