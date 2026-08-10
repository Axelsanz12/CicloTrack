using System;
using System.Collections.Generic;

namespace SeguimientoCiclos.Dominio
{
    public class Pedido
    {
        public Pedido()
        {
            Detalles = new List<PedidoDetalle>();
        }

        public int Id { get; set; }
        public int ProgramaId { get; set; }
        public int CicloId { get; set; }
        public int CicloApmId { get; set; }
        public int? ApmId { get; set; }
        public string NumeroPedidoMulti { get; set; }
        public string NumeroInterno { get; set; }
        public DateTime? Fecha { get; set; }
        public string ClienteCodigo { get; set; }
        public string Fantasia { get; set; }
        public string Direccion { get; set; }
        public DateTime? FechaPedido { get; set; }
        public EstadoPedido Estado { get; set; }
        public string NumeroRemito { get; set; }
        public string NumeroEntrega { get; set; }
        public string PedidoNumero { get; set; }
        public string EstadoRemito { get; set; }
        public int? CantidadLineas { get; set; }
        public DateTime? FechaRemito { get; set; }
        public DateTime? FechaOl { get; set; }
        public string SucursalDestino { get; set; }
        public DateTime? FechaEntrega { get; set; }
        public string EstadoGuia { get; set; }
        public string Guia { get; set; }
        public string CodigoPostal { get; set; }
        public string Localidad { get; set; }
        public string Provincia { get; set; }
        public string Observaciones { get; set; }
        public IList<PedidoDetalle> Detalles { get; private set; }
    }
}
