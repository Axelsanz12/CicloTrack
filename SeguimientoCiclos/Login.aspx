<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Login.aspx.cs" Inherits="SeguimientoCiclos.Login" %>
<!DOCTYPE html>
<html lang="es">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Ingresar - Seguimiento de Ciclos</title>
    <link href="<%: ResolveUrl("~/Content/bootstrap.min.css") %>" rel="stylesheet" />
    <link href="<%: ResolveUrl("~/Content/Site.css") %>" rel="stylesheet" />
</head>
<body class="d-flex align-items-center">
    <form id="formLogin" runat="server" class="w-100">
        <main class="container py-5">
            <div class="row justify-content-center">
                <div class="col-sm-10 col-md-7 col-lg-5">
                    <div class="card shadow-sm">
                        <div class="card-body p-4 p-md-5">
                            <h1 class="h3 mb-2">Seguimiento de Ciclos</h1>
                            <p class="text-muted mb-4">Ingresá para continuar.</p>
                            <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert alert-danger" role="alert">
                                <asp:Label ID="lblError" runat="server" />
                            </asp:Panel>
                            <asp:ValidationSummary ID="resumen" runat="server" ValidationGroup="Login"
                                CssClass="alert alert-danger" />
                            <div class="mb-3">
                                <asp:Label ID="lblUsuario" runat="server" AssociatedControlID="txtUsuario"
                                    CssClass="form-label" Text="Usuario" />
                                <asp:TextBox ID="txtUsuario" runat="server" CssClass="form-control"
                                    MaxLength="50" autocomplete="username" />
                                <asp:RequiredFieldValidator ID="valUsuario" runat="server" ControlToValidate="txtUsuario"
                                    ValidationGroup="Login" Display="Dynamic" CssClass="text-danger small"
                                    ErrorMessage="Ingrese el usuario." />
                            </div>
                            <div class="mb-3">
                                <asp:Label ID="lblContrasena" runat="server" AssociatedControlID="txtContrasena"
                                    CssClass="form-label" Text="Contraseña" />
                                <asp:TextBox ID="txtContrasena" runat="server" CssClass="form-control" TextMode="Password"
                                    MaxLength="100" autocomplete="current-password" />
                                <asp:RequiredFieldValidator ID="valContrasena" runat="server" ControlToValidate="txtContrasena"
                                    ValidationGroup="Login" Display="Dynamic" CssClass="text-danger small"
                                    ErrorMessage="Ingrese la contraseña." />
                            </div>
                            <p class="small text-muted mb-4">
                                ¿Olvidaste tu contraseña? Contactá al administrador del sistema para recuperarla.
                            </p>
                            <asp:Button ID="btnIngresar" runat="server" Text="Ingresar" CssClass="btn btn-primary w-100"
                                ValidationGroup="Login" OnClick="btnIngresar_Click" />
                        </div>
                    </div>
                </div>
            </div>
        </main>
    </form>
</body>
</html>
