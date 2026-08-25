<%@ Page Title="Indicadores" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Indicadores.aspx.cs" Inherits="SeguimientoCiclos.Indicadores" %>

<asp:Content ID="ContenidoCabecera" ContentPlaceHolderID="HeadContent" runat="server">
    <link href="<%: ResolveUrl("~/Content/Indicadores.css?v=20260821") %>" rel="stylesheet" />
</asp:Content>

<asp:Content ID="ContenidoPrincipal" ContentPlaceHolderID="MainContent" runat="server">
    <input type="hidden" name="filtroDinamico" value="" />
    <input type="hidden" name="filtroComparacion" value="" />
    <div class="mb-4">
        <h1>Indicadores</h1>
        <p class="text-muted mb-0">Control diario y resumen operativo del ciclo seleccionado.</p>
    </div>

    <div class="card shadow-sm mb-4">
        <div class="card-body">
            <div class="row g-3 align-items-end">
                <div class="col-md-4">
                    <label class="form-label">Programa</label>
                    <asp:DropDownList ID="ddlPrograma" runat="server" CssClass="form-select" data-filtro-dinamico="true" />
                </div>
                <div class="col-md-4">
                    <label class="form-label">Ciclo</label>
                    <asp:DropDownList ID="ddlCiclo" runat="server" CssClass="form-select" data-filtro-dinamico="true" />
                </div>
                <div class="col-md-4">
                    <label class="form-label">Día</label>
                    <asp:DropDownList ID="ddlDia" runat="server" CssClass="form-select" data-filtro-dinamico="true" />
                </div>
            </div>
            <div class="mt-3">
                <asp:Button ID="btnExportarExcel" runat="server" Text="Exportar Excel" CssClass="btn btn-outline-success me-2"
                    OnClick="btnExportarExcel_Click" />
                <asp:Button ID="btnExportarPdf" runat="server" Text="Exportar PDF" CssClass="btn btn-outline-danger"
                    OnClick="btnExportarPdf_Click" />
            </div>
        </div>
    </div>

    <asp:Panel ID="pnlSinCiclo" runat="server" CssClass="alert alert-info" Visible="false">
        Seleccioná un ciclo para consultar sus indicadores.
    </asp:Panel>

    <asp:Panel ID="pnlIndicadores" runat="server" CssClass="row g-3 mb-4" Visible="false">
        <div class="col-6 col-lg-2"><div class="card shadow-sm h-100 indicador-card"><div class="card-body"><div class="text-muted small">Pedidos</div><asp:Label ID="lblPedidos" runat="server" CssClass="fs-3 fw-semibold text-primary" Text="0" /></div></div></div>
        <div class="col-6 col-lg-2"><div class="card shadow-sm h-100 indicador-card"><div class="card-body"><div class="text-muted small">Guías generadas</div><asp:Label ID="lblGuias" runat="server" CssClass="fs-3 fw-semibold text-info" Text="0" /><span class="d-block small text-muted"></span></div></div></div>
        <div class="col-6 col-lg-2"><div class="card shadow-sm h-100 indicador-card"><div class="card-body"><div class="text-muted small">Remitidos</div><asp:Label ID="lblRemitidos" runat="server" CssClass="fs-3 fw-semibold text-warning" Text="0" /><asp:Label ID="lblPorcentajeRemitidos" runat="server" CssClass="d-block small text-muted" Text="0%" /></div></div></div>
        <div class="col-6 col-lg-2"><div class="card shadow-sm h-100 indicador-card"><div class="card-body"><div class="text-muted small">Entregados</div><asp:Label ID="lblEntregados" runat="server" CssClass="fs-3 fw-semibold text-success" Text="0" /><asp:Label ID="lblPorcentajeEntregados" runat="server" CssClass="d-block small text-muted" Text="0%" /></div></div></div>
        <div class="col-6 col-lg-2"><div class="card shadow-sm h-100 indicador-card"><div class="card-body"><div class="text-muted small">Sin guía generada</div><asp:Label ID="lblSinGuia" runat="server" CssClass="fs-3 fw-semibold text-danger" Text="0" /></div></div></div>
        <div class="col-6 col-lg-2"><div class="card shadow-sm h-100 indicador-card"><div class="card-body"><div class="text-muted small">Avance de entrega</div><asp:Label ID="lblAvance" runat="server" CssClass="fs-3 fw-semibold text-success" Text="0%" /><span class="d-block small text-muted">Entregados / pedidos</span></div></div></div>
    </asp:Panel>

    <asp:Panel ID="pnlCumplimiento" runat="server" CssClass="card shadow-sm mb-4" Visible="false">
        <div class="card-header bg-white"><strong>Cumplimiento de remitos</strong><span class="text-muted small ms-2">Contra fecha planificada.</span></div>
        <div class="card-body">
            <div class="row g-3">
                <div class="col-sm-6 col-lg-2"><div class="cumplimiento-kpi"><span>En fecha</span><b><asp:Label ID="lblRemitosEnFecha" runat="server" Text="0" /></b></div></div>
                <div class="col-sm-6 col-lg-2"><div class="cumplimiento-kpi"><span>% en fecha</span><b><asp:Label ID="lblPorcentajeEnFecha" runat="server" Text="0%" /></b></div></div>
                <div class="col-sm-6 col-lg-2"><div class="cumplimiento-kpi"><span>Fuera de fecha</span><b><asp:Label ID="lblRemitosFueraFecha" runat="server" Text="0" /></b></div></div>
                <div class="col-sm-6 col-lg-2"><div class="cumplimiento-kpi"><span>% fuera de fecha</span><b><asp:Label ID="lblPorcentajeFueraFecha" runat="server" Text="0%" /></b></div></div>
                <div class="col-sm-6 col-lg-2"><div class="cumplimiento-kpi"><span>Pendientes</span><b><asp:Label ID="lblPendientesRemito" runat="server" Text="0" /></b></div></div>
                <div class="col-sm-6 col-lg-2"><div class="cumplimiento-kpi"><span>% remitido</span><b><asp:Label ID="lblPorcentajeRemitido" runat="server" Text="0%" /></b></div></div>
            </div>
            <div class="row g-4 mt-1 align-items-center">
                <div class="col-lg-4">
                    <div class="grafico-titulo">Resumen general</div>
                    <div class="grafico-dona-contenedor"><div id="graficoDona" runat="server" class="grafico-dona"><span><asp:Label ID="lblDonaPorcentaje" runat="server" Text="0%" /><small>en fecha</small></span></div></div>
                    <div class="comparacion-leyenda justify-content-center"><span><i class="leyenda-en-fecha"></i>En fecha</span><span><i class="leyenda-fuera-fecha"></i>Fuera de fecha</span><span><i class="leyenda-pendiente"></i>Pendiente</span></div>
                </div>
                <div class="col-lg-8"><div class="grafico-titulo">Cumplimiento por día planificado</div><asp:Literal ID="ltGraficoDiario" runat="server" /></div>
            </div>
        </div>
    </asp:Panel>

    <div class="card shadow-sm mb-4 comparacion-ciclos">
        <div class="card-header bg-white">
            <strong>indicadores entre ciclos</strong>
            <span class="text-muted small ms-2">Se compara solo dentro del mismo programa.</span>
        </div>
        <div class="card-body">
            <div class="row g-3 align-items-end">
                <div class="col-md-4">
                    <label class="form-label">Programa</label>
                    <asp:DropDownList ID="ddlProgramaComparacion" runat="server" CssClass="form-select" data-filtro-dinamico="true" data-postback-marca="filtroComparacion" />
                </div>
                <div class="col-md-4">
                    <label class="form-label">Ciclo A</label>
                    <asp:DropDownList ID="ddlCicloAComparacion" runat="server" CssClass="form-select" data-filtro-dinamico="true" data-postback-marca="filtroComparacion" />
                </div>
                <div class="col-md-4">
                    <label class="form-label">Ciclo B</label>
                    <asp:DropDownList ID="ddlCicloBComparacion" runat="server" CssClass="form-select" data-filtro-dinamico="true" data-postback-marca="filtroComparacion" />
                </div>
            </div>
        </div>
        <asp:Panel ID="pnlComparacionSinCiclos" runat="server" CssClass="alert alert-info border-0 rounded-0 mb-0" Visible="false">
            Elega­ dos ciclos del mismo programa para comparar el cumplimiento.
        </asp:Panel>
        <asp:Panel ID="pnlComparacion" runat="server" CssClass="card-body pt-0" Visible="false">
            <div class="row g-4">
                <div class="col-lg-6">
                    <div class="comparacion-ciclo-titulo"><asp:Label ID="lblTituloCicloA" runat="server" /></div>
                    <div class="comparacion-barra" aria-label="Cumplimiento Ciclo A">
                        <div id="barraEnFechaA" runat="server" class="comparacion-segmento comparacion-en-fecha"></div>
                        <div id="barraFueraFechaA" runat="server" class="comparacion-segmento comparacion-fuera-fecha"></div>
                        <div id="barraPendienteA" runat="server" class="comparacion-segmento comparacion-pendiente"></div>
                    </div>
                    <div class="comparacion-leyenda"><span><i class="leyenda-en-fecha"></i>En fecha: <asp:Label ID="lblEnFechaA" runat="server" /></span><span><i class="leyenda-fuera-fecha"></i>Fuera de fecha: <asp:Label ID="lblFueraFechaA" runat="server" /></span><span><i class="leyenda-pendiente"></i>Pendientes: <asp:Label ID="lblPendienteA" runat="server" /></span></div>
                </div>
                <div class="col-lg-6">
                    <div class="comparacion-ciclo-titulo"><asp:Label ID="lblTituloCicloB" runat="server" /></div>
                    <div class="comparacion-barra" aria-label="Cumplimiento Ciclo B">
                        <div id="barraEnFechaB" runat="server" class="comparacion-segmento comparacion-en-fecha"></div>
                        <div id="barraFueraFechaB" runat="server" class="comparacion-segmento comparacion-fuera-fecha"></div>
                        <div id="barraPendienteB" runat="server" class="comparacion-segmento comparacion-pendiente"></div>
                    </div>
                    <div class="comparacion-leyenda"><span><i class="leyenda-en-fecha"></i>En fecha: <asp:Label ID="lblEnFechaB" runat="server" /></span><span><i class="leyenda-fuera-fecha"></i>Fuera de fecha: <asp:Label ID="lblFueraFechaB" runat="server" /></span><span><i class="leyenda-pendiente"></i>Pendientes: <asp:Label ID="lblPendienteB" runat="server" /></span></div>
                </div>
            </div>
            <p class="small text-muted mb-0 mt-3">En fecha: Fecha de remito menor o igual a la fecha planificada. Fuera de fecha: Fecha de remito posterior.</p>
        </asp:Panel>
    </div>

    <div id="resumenDiario" class="card shadow-sm">
        <div class="card-header bg-white"><strong>Resumen por día planificado</strong><span class="text-muted small ms-2">Se actualiza con la última bajada de recetas.</span></div>
        <div class="table-responsive grid-contenedor">
            <asp:GridView ID="gvResumenDiario" runat="server" AutoGenerateColumns="false" CssClass="table table-striped table-hover mb-0 grid-seguimiento" GridLines="None" EmptyDataText="No hay datos para mostrar.">
                <Columns>
                    <asp:BoundField DataField="Dia" HeaderText="Día" />
                    <asp:BoundField DataField="Fecha" HeaderText="Fecha planificada" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:BoundField DataField="Pedidos" HeaderText="Pedidos" />
                    <asp:BoundField DataField="Guias" HeaderText="Guías generadas" />
                    <asp:BoundField DataField="Remitidos" HeaderText="Remitidos" />
                    <asp:BoundField DataField="Entregados" HeaderText="Entregados" />
                    <asp:BoundField DataField="Pendientes" HeaderText="Sin guía generada" />
                    <asp:BoundField DataField="Avance" HeaderText="Avance entrega" />
                </Columns>
            </asp:GridView>
        </div>
    </div>
</asp:Content>

<asp:Content ID="ContenidoScripts" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: ResolveUrl("~/Scripts/filtros-dinamicos.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/indicadores-orden.js?v=20260813") %>"></script>
</asp:Content>
