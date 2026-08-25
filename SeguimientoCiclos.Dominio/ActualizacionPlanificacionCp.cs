namespace SeguimientoCiclos.Dominio
{
    // Datos que llegan desde la planificación corporativa para un código postal.
    public class ActualizacionPlanificacionCp
    {
        public string CodigoPostal { get; set; }
        public int SlaHoras { get; set; }
        public string SucursalDestino { get; set; }
        public string Frecuencia { get; set; }
        public string Localidad { get; set; }
    }
}
