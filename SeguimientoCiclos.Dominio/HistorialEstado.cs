using System;

namespace SeguimientoCiclos.Dominio
{
    public class HistorialEstado
    {
        public int Id { get; set; }
        public int PedidoId { get; set; }
        public EstadoPedido EstadoAnterior { get; set; }
        public EstadoPedido EstadoNuevo { get; set; }
        public DateTime Fecha { get; set; }
        public string Observacion { get; set; }
        public string Usuario { get; set; }
    }
}
