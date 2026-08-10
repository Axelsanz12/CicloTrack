namespace SeguimientoCiclos.Dominio
{
    public class PedidoDetalle
    {
        public int Id { get; set; }
        public int PedidoId { get; set; }
        public string CodigoProducto { get; set; }
        public string Descripcion { get; set; }
        public decimal? Cantidad { get; set; }
        public decimal? Peso { get; set; }
    }
}
