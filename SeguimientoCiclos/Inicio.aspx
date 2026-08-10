<%@ Page Title="Inicio" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Inicio.aspx.cs" Inherits="SeguimientoCiclos.Inicio" %>
<asp:Content ID="ContenidoPrincipal" ContentPlaceHolderID="MainContent" runat="server">
    <section class="mb-4">
        <h1 class="display-6">Seguimiento de ciclos</h1>
        <p class="lead text-muted">
            Gestión de planificación, pedidos y turnos del programa Beta.
        </p>
    </section>
    <div class="row g-4 mt-1">
        <asp:Panel ID="pnlCiclos" runat="server" CssClass="col-md-6">
            <div class="card h-100 shadow-sm"><div class="card-body">
                <h2 class="h5">Seguimiento</h2>
                <p class="card-text text-muted">
                    Consultá la planificación, los pedidos, remitos y entregas.
                </p>
                <a class="btn btn-primary" href="Seguimiento.aspx">
                    Ir a Seguimiento
                </a>
            </div></div>
        </asp:Panel>
        <div class="col-md-6">
            <div class="card h-100 shadow-sm"><div class="card-body">
                <h2 class="h5">Turnos</h2>
                <p class="card-text text-muted">
                    Organizá turnos por analista, APM y frecuencia de entrega.
                </p>
                <a class="btn btn-primary" href="Turnos.aspx">
                    Ir a Turnos
                </a>
            </div></div>
        </div>
        <div class="col-md-6">
            <div class="card h-100 shadow-sm"><div class="card-body">
                <h2 class="h5">Importar</h2>
                <p class="card-text text-muted">
                    Cargá y validá la planificación, recetas y guías de Beta.
                </p>
                <a class="btn btn-primary" href="ImportarPedidos.aspx">
                    Ir a Importar
                </a>
            </div></div>
        </div>
        <div class="col-md-6">
            <div class="card h-100 shadow-sm"><div class="card-body">
                <h2 class="h5">Ciclos</h2>
                <p class="card-text text-muted">
                    Creá, administrá y cerrá los ciclos operativos de Beta.
                </p>
                <a class="btn btn-primary" href="Ciclos.aspx">
                    Ir a Ciclos
                </a>
            </div></div>
        </div>
    </div>
</asp:Content>
