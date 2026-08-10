<%@ Page Title="Ciclos" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Ciclos.aspx.cs" Inherits="SeguimientoCiclos.Ciclos" %>

<asp:Content ID="ContenidoPrincipal" ContentPlaceHolderID="MainContent" runat="server">
    <div class="d-flex justify-content-between align-items-center mb-4">
        <div>
            <h1 class="h2 mb-1">Ciclos</h1>
            <p class="text-muted mb-0">Administración de ciclos por programa.</p>
        </div>
    </div>

    <asp:Panel ID="pnlMensaje" runat="server" Visible="false" role="alert">
        <asp:Label ID="lblMensaje" runat="server" />
    </asp:Panel>

    <div class="card shadow-sm mb-4">
        <div class="card-header bg-white">
            <h2 class="h5 mb-0">Nuevo ciclo</h2>
        </div>
        <div class="card-body">
            <asp:ValidationSummary ID="resumenValidaciones" runat="server"
                ValidationGroup="Ciclo" CssClass="alert alert-danger" />

            <div class="row g-3">
                <div class="col-md-4">
                    <asp:Label ID="lblPrograma" runat="server" AssociatedControlID="ddlPrograma"
                        CssClass="form-label" Text="Programa" />
                    <asp:DropDownList ID="ddlPrograma" runat="server"
                        CssClass="form-select" Enabled="false" />
                    <asp:RequiredFieldValidator ID="valPrograma" runat="server"
                        ControlToValidate="ddlPrograma" InitialValue=""
                        ErrorMessage="Debe seleccionar un programa." Text="*"
                        ValidationGroup="Ciclo" CssClass="text-danger" />
                </div>
                <div class="col-md-4">
                    <asp:Label ID="lblFechaInicio" runat="server" AssociatedControlID="txtFechaInicio"
                        CssClass="form-label" Text="Fecha de inicio" />
                    <asp:TextBox ID="txtFechaInicio" runat="server" CssClass="form-control"
                        TextMode="Date" />
                    <asp:RequiredFieldValidator ID="valFechaInicio" runat="server"
                        ControlToValidate="txtFechaInicio"
                        ErrorMessage="Debe ingresar la fecha de inicio." Text="*"
                        ValidationGroup="Ciclo" CssClass="text-danger" />
                </div>
            </div>

            <div class="mt-3">
                <asp:Button ID="btnGuardar" runat="server" Text="Crear ciclo"
                    CssClass="btn btn-primary" ValidationGroup="Ciclo"
                    OnClick="btnGuardar_Click" />
                <span class="text-muted ms-2">La fecha de cierre se calcula a 10 días hábiles.</span>
            </div>
        </div>
    </div>

    <div class="card shadow-sm">
        <div class="card-header bg-white">
            <h2 class="h5 mb-0">Ciclos registrados</h2>
        </div>
        <div class="table-responsive">
            <asp:GridView ID="gvCiclos" runat="server" AutoGenerateColumns="false"
                CssClass="table table-striped table-hover mb-0"
                GridLines="None" EmptyDataText="No hay ciclos registrados."
                OnRowCommand="gvCiclos_RowCommand"
                OnRowDataBound="gvCiclos_RowDataBound">
                <Columns>
                    <asp:BoundField DataField="ProgramaNombre" HeaderText="Programa" />
                    <asp:BoundField DataField="FechaInicio" HeaderText="Inicio"
                        DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:BoundField DataField="FechaCierre" HeaderText="Cierre"
                        DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:TemplateField HeaderText="Estado">
                        <ItemTemplate>
                            <span class='<%# Convert.ToBoolean(Eval("Activo")) ? "badge bg-success" : "badge bg-secondary" %>'>
                                <%# Convert.ToBoolean(Eval("Activo")) ? "Activo" : "Cerrado" %>
                            </span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Acciones">
                        <ItemTemplate>
                            <asp:Button ID="btnEstado" runat="server"
                                CssClass="btn btn-sm btn-outline-primary"
                                CommandName="CambiarEstado"
                                CommandArgument='<%# Eval("Id") + "|" + Eval("Activo") %>'
                                CausesValidation="false"
                                Text='<%# Convert.ToBoolean(Eval("Activo")) ? "Cerrar" : "Activar" %>' />
                            <asp:Button ID="btnEliminar" runat="server"
                                CssClass="btn btn-sm btn-outline-danger ms-1"
                                CommandName="EliminarCiclo"
                                CommandArgument='<%# Eval("Id") %>'
                                CausesValidation="false"
                                Text="Eliminar" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
    </div>
</asp:Content>
