<%@ Page Title="Inicio" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Inicio.aspx.cs" Inherits="SeguimientoCiclos.Inicio" %>
<asp:Content ID="ContenidoPrincipal" ContentPlaceHolderID="MainContent" runat="server">
    <section class="mb-4">
        <h1 class="display-6">Seguimiento de ciclos</h1>
        <p class="lead text-muted">
            Gestión de planificación, pedidos y turnos del programa Beta.
        </p>
    </section>
    <asp:Panel ID="pnlEstadoOperativo" runat="server" CssClass="card shadow-sm border-0 mb-4" Visible="false">
        <div class="card-body">
            <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
                <div><h2 class="h5 mb-1">Estado operativo</h2><span class="text-muted">Vista rápida del ciclo activo.</span></div>
                <span class="badge bg-success"><asp:Label ID="lblCicloActivo" runat="server" /></span>
            </div>
            <div class="row g-3">
                <div class="col-sm-4"><div class="p-3 bg-light rounded"><span class="small text-muted d-block">Pedidos cargados</span><strong class="fs-4"><asp:Label ID="lblPedidosActivos" runat="server" Text="0" /></strong></div></div>
                <div class="col-sm-4"><div class="p-3 bg-light rounded"><span class="small text-muted d-block">Avance de entrega</span><strong class="fs-4 text-success"><asp:Label ID="lblAvanceActivo" runat="server" Text="0%" /></strong></div></div>
                <div class="col-sm-4"><div class="p-3 bg-light rounded"><span class="small text-muted d-block">Cierre</span><strong class="fs-5"><asp:Label ID="lblCierreActivo" runat="server" /></strong></div></div>
            </div>
            <asp:Panel ID="pnlAlertasInicio" runat="server" CssClass="alert alert-warning mt-3 mb-0" Visible="false"><asp:Label ID="lblAlertasInicio" runat="server" /></asp:Panel>
        </div>
    </asp:Panel>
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
