namespace SeguimientoCiclos.Dominio
{
    public class Sla
    {
        public int Id { get; set; }
        public int ProgramaId { get; set; }
        public int DiasHabiles { get; set; }
        public bool Activo { get; set; }
    }
}
