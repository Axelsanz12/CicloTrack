using System;

namespace SeguimientoCiclos.Dominio
{
    public class ImportacionArchivo
    {
        public int Id { get; set; }
        public int ProgramaId { get; set; }
        public int CicloId { get; set; }
        public string NombreArchivo { get; set; }
        public string HashSha256 { get; set; }
        public DateTime FechaCarga { get; set; }
        public string Usuario { get; set; }
        public int FilasProcesadas { get; set; }
        public int PedidosInsertados { get; set; }
        public int PedidosActualizados { get; set; }
        public int CantidadErrores { get; set; }
        public string Estado { get; set; }
        public string Observacion { get; set; }
    }
}
