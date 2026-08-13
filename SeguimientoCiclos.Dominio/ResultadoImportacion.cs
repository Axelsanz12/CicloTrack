namespace SeguimientoCiclos.Dominio
{
    public class ResultadoImportacion
    {
        public int FilasProcesadas { get; set; }
        public int PedidosProcesados { get; set; }
        public int DetallesProcesados { get; set; }
        public int PedidosGuardadosEnCiclo { get; set; }
        public int PedidosFueraPlanificacion { get; set; }
    }
}
