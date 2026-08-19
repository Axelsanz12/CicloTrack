using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using SeguimientoCiclos.Datos;

namespace SeguimientoCiclos.Negocio
{
    public class TurnoNegocio
    {
        private static readonly string[] EstadosPermitidos =
        {
            "Pendiente",
            "Espera de confirmación",
            "Turnado"
        };

        private readonly TurnoDatos turnoDatos = new TurnoDatos();

        public DataTable Listar(
            int cicloId,
            string analista,
            string estado,
            DateTime? fechaPlanificada)
        {
            if (cicloId <= 0)
                throw new ArgumentException("Debe seleccionar un ciclo.");
            return turnoDatos.Listar(
                cicloId, analista, estado, fechaPlanificada);
        }

        public DataTable ListarAnalistas(int cicloId)
        {
            return cicloId <= 0
                ? new DataTable()
                : turnoDatos.ListarAnalistas(cicloId);
        }

        public DataTable ListarParaExportar(
            int cicloId,
            string analista,
            string estado,
            DateTime? fechaPlanificada)
        {
            if (cicloId <= 0)
                throw new ArgumentException("Debe seleccionar un ciclo.");

            return turnoDatos.ListarParaExportar(
                cicloId, analista, estado, fechaPlanificada);
        }

        public DataTable ListarDias(int cicloId)
        {
            return cicloId <= 0
                ? new DataTable()
                : turnoDatos.ListarDias(cicloId);
        }

        public ISet<DateTime> ListarFeriados()
        {
            DataTable tabla = turnoDatos.ListarFeriados();
            ISet<DateTime> resultado = new HashSet<DateTime>();
            foreach (DataRow fila in tabla.Rows)
                resultado.Add(Convert.ToDateTime(fila["Fecha"]).Date);
            return resultado;
        }

        public IList<DateTime> ObtenerFechasDisponibles(
            string frecuencia,
            DateTime desde,
            ISet<DateTime> feriados,
            int cantidad)
        {
            IList<DateTime> resultado = new List<DateTime>();
            DateTime fecha = desde.Date;
            int revisados = 0;

            while (resultado.Count < cantidad && revisados < 120)
            {
                if (!feriados.Contains(fecha) &&
                    EsDiaPermitido(frecuencia, fecha.DayOfWeek))
                {
                    resultado.Add(fecha);
                }

                fecha = fecha.AddDays(1);
                revisados++;
            }

            return resultado;
        }

        public IList<string> ObtenerFranjas(string frecuencia)
        {
            IList<string> franjas = new List<string>();
            if (Normalizar(frecuencia).Contains("solo por la tarde"))
            {
                franjas.Add("12:00 a 16:00");
                franjas.Add("16:00 a 20:00");
                return franjas;
            }

            franjas.Add("08:00 a 12:00");
            franjas.Add("12:00 a 16:00");
            franjas.Add("16:00 a 20:00");
            return franjas;
        }

        public void Guardar(
            int pedidoId,
            DateTime? fechaTurno,
            string franjaHoraria,
            string estado,
            string frecuencia,
            ISet<DateTime> feriados)
        {
            if (pedidoId <= 0)
                throw new ArgumentException("El pedido no es válido.");
            if (turnoDatos.EstaEntregado(pedidoId))
                throw new InvalidOperationException(
                    "El pedido ya está entregado y su turno no puede modificarse.");
            if (!EstadosPermitidos.Contains(estado))
                throw new ArgumentException("El estado de turno no es válido.");

            if (estado == "Turnado")
            {
                if (!fechaTurno.HasValue || string.IsNullOrWhiteSpace(franjaHoraria))
                    throw new InvalidOperationException(
                        "Para marcar como Turnado debe seleccionar fecha y franja horaria.");
                if (feriados.Contains(fechaTurno.Value.Date) ||
                    !EsDiaPermitido(frecuencia, fechaTurno.Value.DayOfWeek))
                    throw new InvalidOperationException(
                        "La fecha seleccionada no coincide con la frecuencia del APM.");
                if (!ObtenerFranjas(frecuencia).Contains(franjaHoraria))
                    throw new InvalidOperationException(
                        "La franja seleccionada no está permitida para este APM.");
            }

            turnoDatos.Guardar(pedidoId, fechaTurno, franjaHoraria, estado);
        }

        private static bool EsDiaPermitido(string frecuencia, DayOfWeek dia)
        {
            string valor = Normalizar(frecuencia);
            if (dia == DayOfWeek.Sunday) return false;
            if (valor.Contains("sujeto a demanda")) return true;
            if (valor.Contains("lunes a sabado"))
                return dia >= DayOfWeek.Monday && dia <= DayOfWeek.Saturday;
            if (valor.Contains("lunes a viernes"))
                return dia >= DayOfWeek.Monday && dia <= DayOfWeek.Friday;
            if (valor.Contains("martes a sabado"))
                return dia >= DayOfWeek.Tuesday && dia <= DayOfWeek.Saturday;

            string nombreDia = NombreDia(dia);
            return valor.Contains(nombreDia);
        }

        private static string NombreDia(DayOfWeek dia)
        {
            switch (dia)
            {
                case DayOfWeek.Monday: return "lunes";
                case DayOfWeek.Tuesday: return "martes";
                case DayOfWeek.Wednesday: return "miercoles";
                case DayOfWeek.Thursday: return "jueves";
                case DayOfWeek.Friday: return "viernes";
                case DayOfWeek.Saturday: return "sabado";
                default: return "domingo";
            }
        }

        private static string Normalizar(string valor)
        {
            string descompuesto = (valor ?? string.Empty)
                .ToLowerInvariant()
                .Normalize(NormalizationForm.FormD);
            StringBuilder resultado = new StringBuilder();
            foreach (char caracter in descompuesto)
                if (CharUnicodeInfo.GetUnicodeCategory(caracter) !=
                    UnicodeCategory.NonSpacingMark)
                    resultado.Append(caracter);
            return resultado.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
