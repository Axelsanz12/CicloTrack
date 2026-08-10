using System;

namespace SeguimientoCiclos.Dominio
{
    public class Ciclo
    {
        public int Id { get; set; }
        public int ProgramaId { get; set; }
        public string ProgramaNombre { get; set; }
        public string Nombre { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaCierre { get; set; }
        public int CapacidadDiaria { get; set; }
        public DateTime? FechaPlanificacion { get; set; }
        public bool Activo { get; set; }
    }
}
