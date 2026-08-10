using System;

namespace SeguimientoCiclos.Dominio
{
    public class TurnoImportado
    {
        public string NumeroPedido { get; set; }
        public DateTime? FechaTurno { get; set; }
        public string Horario { get; set; }
        public string Estado { get; set; }
        public string Analista { get; set; }
        public string Contacto { get; set; }
        public string Observaciones { get; set; }
    }
}
