using System.Collections.Generic;
using SeguimientoCiclos.Datos;
using SeguimientoCiclos.Dominio;

namespace SeguimientoCiclos.Negocio
{
    public class ProgramaNegocio
    {
        private readonly ProgramaDatos programaDatos;

        public ProgramaNegocio()
        {
            programaDatos = new ProgramaDatos();
        }

        public IList<Programa> ListarActivos()
        {
            return programaDatos.ListarActivos();
        }
    }
}
