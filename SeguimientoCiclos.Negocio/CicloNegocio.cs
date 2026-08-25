using System;
using System.Collections.Generic;
using SeguimientoCiclos.Datos;
using SeguimientoCiclos.Dominio;

namespace SeguimientoCiclos.Negocio
{
    public class CicloNegocio
    {
        private readonly CicloDatos cicloDatos;
        private readonly ApmDatos apmDatos;

        public CicloNegocio()
        {
            cicloDatos = new CicloDatos();
            apmDatos = new ApmDatos();
        }

        public IList<Ciclo> Listar()
        {
            return cicloDatos.Listar();
        }

        public IList<Ciclo> ListarActivosPorPrograma(int programaId)
        {
            if (programaId <= 0)
            {
                return new List<Ciclo>();
            }

            return cicloDatos.ListarActivosPorPrograma(programaId);
        }

        public Ciclo ObtenerPorId(int cicloId)
        {
            return cicloId <= 0 ? null : cicloDatos.ObtenerPorId(cicloId);
        }

        public int ContarPedidos(int cicloId)
        {
            return cicloId <= 0 ? 0 : cicloDatos.ContarPedidos(cicloId);
        }

        public void AsegurarBaseBeta(int cicloId)
        {
            if (cicloId > 0)
                apmDatos.CrearSnapshotBaseBeta(cicloId);
        }

        public IList<Ciclo> ListarSimultaneos(int cicloId)
        {
            return cicloId <= 0
                ? new List<Ciclo>()
                : cicloDatos.ListarSimultaneos(cicloId);
        }

        public int Crear(int programaId, DateTime fechaInicio)
        {
            if (programaId <= 0)
            {
                throw new ArgumentException("Debe seleccionar un programa.");
            }

            if (!cicloDatos.EsProgramaHabilitado(programaId))
            {
                throw new InvalidOperationException(
                    "Solamente se pueden crear ciclos para los programas Beta o Austral.");
            }

            DateTime hoy = DateTime.Today;
            DateTime ultimoDiaAnioActual = new DateTime(hoy.Year, 12, 31);
            if (fechaInicio.Date < hoy ||
                fechaInicio.Date > ultimoDiaAnioActual)
            {
                throw new InvalidOperationException(
                    string.Format(
                        "La fecha debe estar entre el {0:dd/MM/yyyy} y el {1:dd/MM/yyyy}.",
                        hoy,
                        ultimoDiaAnioActual));
            }

            DateTime fechaCierre = CalcularFechaCierre(fechaInicio, 10);

            if (cicloDatos.Existe(programaId, fechaInicio))
            {
                throw new InvalidOperationException(
                    "Ya existe un ciclo para ese programa y fecha de inicio.");
            }

            if (cicloDatos.ExisteSuperposicion(programaId, fechaInicio, fechaCierre))
            {
                throw new InvalidOperationException(
                    "No se puede crear el ciclo porque sus fechas se superponen con otro ciclo del mismo programa.");
            }

            Ciclo ciclo = new Ciclo
            {
                ProgramaId = programaId,
                Nombre = fechaInicio.ToString("yyyy-MM-dd"),
                FechaInicio = fechaInicio.Date,
                FechaCierre = fechaCierre,
                Activo = true
            };

            int cicloId = cicloDatos.Insertar(ciclo);
            // Para Beta se copia el padrón base vigente al crear el ciclo.
            // No se borra ni modifica ningún ciclo histórico.
            apmDatos.CrearSnapshotBaseBeta(cicloId);
            return cicloId;
        }

        public void CambiarEstado(int cicloId, bool activo)
        {
            if (cicloId <= 0)
            {
                throw new ArgumentException("El ciclo seleccionado no es válido.");
            }

            Ciclo ciclo = cicloDatos.ObtenerPorId(cicloId);
            if (ciclo == null)
            {
                throw new InvalidOperationException("No se encontró el ciclo seleccionado.");
            }

            if (activo)
            {
                DateTime hoy = DateTime.Today;
                DateTime maximo = new DateTime(hoy.Year, 12, 31);
                if (!cicloDatos.EsProgramaHabilitado(ciclo.ProgramaId) ||
                    ciclo.FechaInicio.Date < hoy ||
                    ciclo.FechaInicio.Date > maximo)
                {
                    throw new InvalidOperationException(
                        "Solamente pueden activarse ciclos Beta o Austral del período permitido.");
                }
            }

            if (!activo && DateTime.Today < ciclo.FechaCierre.Date)
            {
                throw new InvalidOperationException(
                    string.Format(
                        "El ciclo no puede cerrarse antes del {0:dd/MM/yyyy}.",
                        ciclo.FechaCierre));
            }

            cicloDatos.CambiarEstado(cicloId, activo);
        }

        public void Eliminar(int cicloId, string usuario)
        {
            if (cicloId <= 0)
            {
                throw new ArgumentException("El ciclo seleccionado no es válido.");
            }

            cicloDatos.Eliminar(cicloId, usuario);
        }

        public void ValidarParaImportacion(int cicloId, int programaId)
        {
            Ciclo ciclo = cicloDatos.ObtenerPorId(cicloId);
            if (ciclo == null)
            {
                throw new InvalidOperationException("El ciclo seleccionado no existe.");
            }

            if (ciclo.ProgramaId != programaId)
            {
                throw new InvalidOperationException(
                    "El ciclo no corresponde al programa seleccionado.");
            }

            if (!ciclo.Activo)
            {
                throw new InvalidOperationException(
                    "No se pueden importar pedidos en un ciclo cerrado.");
            }
        }

        public DateTime CalcularFechaCierre(DateTime fechaInicio, int diasHabiles)
        {
            if (diasHabiles < 0)
            {
                throw new ArgumentOutOfRangeException(
                    "diasHabiles",
                    "La cantidad de días hábiles no puede ser negativa.");
            }

            DateTime fecha = fechaInicio.Date;
            int diasAgregados =
                fecha.DayOfWeek != DayOfWeek.Saturday &&
                fecha.DayOfWeek != DayOfWeek.Sunday
                    ? 1
                    : 0;

            while (diasAgregados < diasHabiles)
            {
                fecha = fecha.AddDays(1);
                if (fecha.DayOfWeek != DayOfWeek.Saturday &&
                    fecha.DayOfWeek != DayOfWeek.Sunday)
                {
                    diasAgregados++;
                }
            }

            return fecha;
        }
    }
}
