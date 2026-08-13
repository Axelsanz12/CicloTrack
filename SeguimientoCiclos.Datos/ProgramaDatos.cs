using System;
using System.Collections.Generic;
using System.Data;
using SeguimientoCiclos.Dominio;

namespace SeguimientoCiclos.Datos
{
    public class ProgramaDatos
    {
        private readonly AccesoDatos accesoDatos;

        public ProgramaDatos()
        {
            accesoDatos = new AccesoDatos();
        }

        public IList<Programa> ListarActivos()
        {
            const string consulta =
                "SELECT Id, Nombre, Activo " +
                "FROM dbo.Programas " +
                "WHERE Activo = 1 AND Nombre IN (N'Beta', N'Austral') " +
                "ORDER BY Nombre;";

            DataTable tabla = accesoDatos.EjecutarConsulta(consulta);
            IList<Programa> programas = new List<Programa>();

            foreach (DataRow fila in tabla.Rows)
            {
                programas.Add(new Programa
                {
                    Id = Convert.ToInt32(fila["Id"]),
                    Nombre = Convert.ToString(fila["Nombre"]),
                    Activo = Convert.ToBoolean(fila["Activo"])
                });
            }

            return programas;
        }
    }
}
