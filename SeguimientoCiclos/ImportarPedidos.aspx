<%@ Page Title="Importar pedidos" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="ImportarPedidos.aspx.cs" Inherits="SeguimientoCiclos.ImportarPedidos" %>

<asp:Content ID="ContenidoPrincipal" ContentPlaceHolderID="MainContent" runat="server">
    <h1 class="h2">Importar pedidos</h1>
    <p class="text-muted">Carga manual de planificación y bajadas de recetas de cada programa.</p>

    <asp:Panel ID="pnlMensaje" runat="server" Visible="false" role="alert">
        <asp:Label ID="lblMensaje" runat="server" />
    </asp:Panel>

    <div class="card shadow-sm">
        <div class="card-body">
            <asp:ValidationSummary ID="resumenValidaciones" runat="server"
                ValidationGroup="Importacion" CssClass="alert alert-danger" />

            <div class="row g-3">
                <div class="col-md-4">
                    <asp:Label ID="lblPrograma" runat="server" AssociatedControlID="ddlPrograma"
                        CssClass="form-label" Text="Programa" />
                    <asp:DropDownList ID="ddlPrograma" runat="server" CssClass="form-select"
                        AutoPostBack="true" OnSelectedIndexChanged="ddlPrograma_SelectedIndexChanged" />
                    <asp:RequiredFieldValidator ID="valPrograma" runat="server"
                        ControlToValidate="ddlPrograma" InitialValue="" Text="*"
                        ErrorMessage="Debe seleccionar un programa." ValidationGroup="Importacion"
                        CssClass="text-danger" />
                </div>
                <div class="col-md-4">
                    <asp:Label ID="lblCiclo" runat="server" AssociatedControlID="ddlCiclo"
                        CssClass="form-label" Text="Ciclo" />
                    <asp:DropDownList ID="ddlCiclo" runat="server" CssClass="form-select"
                        AutoPostBack="true" OnSelectedIndexChanged="ddlCiclo_SelectedIndexChanged" />
                    <asp:RequiredFieldValidator ID="valCiclo" runat="server"
                        ControlToValidate="ddlCiclo" InitialValue="" Text="*"
                        ErrorMessage="Debe seleccionar un ciclo activo." ValidationGroup="Importacion"
                        CssClass="text-danger" />
                </div>
                <div class="col-md-4">
                    <asp:Label ID="lblTipo" runat="server" AssociatedControlID="ddlTipo"
                        CssClass="form-label" Text="Tipo de archivo" />
                    <asp:DropDownList ID="ddlTipo" runat="server" CssClass="form-select">
                        <asp:ListItem Text="Pedidos / Recetas / Guías" Value="Pedidos" Selected="True" />
                        <asp:ListItem Text="Planificación (padrón inicial)" Value="Planificacion" />
                        <asp:ListItem Text="Turnos (base Analisis)" Value="Turnos" />
                    </asp:DropDownList>
                </div>
                <div class="col-12">
                    <asp:Label ID="lblArchivo" runat="server" AssociatedControlID="fuArchivo"
                        CssClass="form-label" Text="Archivo Excel (.xls o .xlsx)" />
                    <asp:FileUpload ID="fuArchivo" runat="server" CssClass="form-control"
                        accept=".xls,.xlsx" />
                    <asp:CustomValidator ID="valArchivo" runat="server" Text="*"
                        ErrorMessage="Debe seleccionar un archivo Excel válido."
                        ValidationGroup="Importacion" OnServerValidate="valArchivo_ServerValidate"
                        CssClass="text-danger" />
                </div>
                <div class="col-12">
                    <asp:Label ID="lblObservacion" runat="server" AssociatedControlID="txtObservacion"
                        CssClass="form-label" Text="Observación (opcional)" />
                    <asp:TextBox ID="txtObservacion" runat="server" CssClass="form-control"
                        TextMode="MultiLine" Rows="3" MaxLength="500" />
                </div>
            </div>

            <asp:Button ID="btnValidar" runat="server" Text="Procesar archivo"
                CssClass="btn btn-primary mt-3" ValidationGroup="Importacion"
                OnClick="btnValidar_Click" />
        </div>
    </div>
</asp:Content>

<asp:Content ID="ScriptsPagina" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: ResolveUrl("~/Scripts/importar-pedidos.js") %>"></script>
</asp:Content>
