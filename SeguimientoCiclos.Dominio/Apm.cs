namespace SeguimientoCiclos.Dominio
{
    public class Apm
    {
        public int Id { get; set; }
        public int ProgramaId { get; set; }
        public int DiaPreparacion { get; set; }
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public string ZonaPais { get; set; }
        public string ZonaAmba { get; set; }
        public string CodigoPostal { get; set; }
        public string ClienteCodigo { get; set; }
        public string Fantasia { get; set; }
        public string Localidad { get; set; }
        public string Provincia { get; set; }
        public string Zona { get; set; }
        public string SucursalDestino { get; set; }
        public int TiempoEntregaHoras { get; set; }
        public string FrecuenciaEntrega { get; set; }
        public string Analista { get; set; }
        public bool Activo { get; set; }
    }
}
