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

        private static readonly IDictionary<string, string> HorariosEspeciales =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "BALMACEDA CUELLO", "14:00" },
                { "CARPINO MOLL JORGE", "11:00" },
                { "CUZZOLINO GERMAN", "10:00 a 12:00 y 16:00 a 18:00" },
                { "FERRANDO TOMAS", "09:30 a 12:30 y 16:30 a 18:00" },
                { "LORENZO FACUNDO", "10:00 a 12:00" },
                { "MINIERI GERMAN GUSTAVO", "10:00 a 12:00" },
                { "RICOBELLI MATIAS", "09:00 a 12:00" },
                { "VALLEJOS JORGE", "08:30 a 10:00" }
            };

        // Horarios informados en "Horario de interior.xlsx". Se compara por
        // APM normalizado para que las tildes y mayúsculas no afecten el cruce.
        private static readonly ISet<string> ApmInteriorManana =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "FUHR NICOLAS", "CIVAROLI GUILLERMO", "ALMEYRA PABLO FERNANDO",
                "GIACOMICH PABLO SEBASTIAN", "TRAVERSARO LUIS", "RAGGIO HECTOR AGUSTIN",
                "BATTISTUTTI ALEJANDRO", "ROSSI JULIAN ANDRES", "GRANDE FEDERICO",
                "CEPERO ROMAN", "MARAGNI IGNACIO", "MENDEZ FIRPO DANIEL",
                "FERRANDO TOMAS", "FERNANDOIS LUIS", "ARRUBIA EMILIANO",
                "LOREA LEOPOLDO", "TRUJILLO CLAUDIO MARTIN", "VISPO ALEJANDRO",
                "SCEVOLA AGUSTIN", "SALERNO WALTER RUBEN", "ROCCA FEDERICO",
                "PRINGLES HECTOR", "QUIROGA ORLANDO DANIEL", "DE MARCO ARMANDO",
                "DE LOS RIOS FEDERICO", "FARRUGGIA PABLO", "LUNA JUAN CARLOS",
                "QUEUPAN MARCELA ALEJANDRA", "MAGRI MARIO RAUL", "MINO ALEJANDRO FABIAN",
                "CRETTON VICTOR MANUEL", "BELLA EDUARDO ALBERTO", "CALDERON GUSTAVO",
                "KRIEGER TOMAS", "RAPALLO SERGIO", "CORDOBA MARIO FERNANDO",
                "CLAROS RODRIGO MARTIN", "CARPINO MOLL JORGE", "BALMACEDA CUELLO",
                "GATTI LEONARDO ABEL", "MARSETTI FEDERICO ANDRES",
                "CUCCHIETTI FERNANDO GABRIEL"
            };

        private static readonly ISet<string> ApmInteriorTarde =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "MORALES SERGIO JAVIER", "CAUCINO NICOLAS JORGE", "VILLADA MAXIMILIANO",
                "PICONE FEDERICO DANIEL", "DE LA COLINA RAMIRO", "VELAZCO GABRIEL",
                "ROSSIA FEDERICO", "RIQUELME LEANDRO DANIEL", "SILVESTRIN SANTIAGO",
                "FLORES RODRIGO NICOLAS", "AQUEVEQUE NESTOR DARIO", "MARTINEZ LUIS MARIA",
                "BENOLOL SERGIO", "SANCHEZ DIEGO", "GNUS MARCELO", "KULCHAR MARTIN ELIAS",
                "JUAREZ PABLO ADRIAN", "RICOBELLI MATIAS", "VALLEJOS JORGE",
                "REDONDO JUAN CARLOS", "PORFIRI EDGARDO", "GOMEZ AYALA DANTE",
                "CUZZOLINO GERMAN", "LORENZO FACUNDO", "TUDOR RICARDO",
                "PELLEGRINI RAUL GERARDO", "VERASALUCE FERNANDO", "CABELLO ALFREDO GONZALO",
                "MOTTOLA ERNESTO", "AREDES PATRICIO BENJAMIN", "LEVY ALEJANDRO ANTONIO",
                "TAMER GUILLERMO OMAR", "COLUCCI FEDERICO", "VILLAGRA RAUL ENRIQUE"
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

        public DataTable ListarApmsReturnables(int cicloId)
        {
            return cicloId <= 0
                ? new DataTable()
                : turnoDatos.ListarApmsReturnables(cicloId);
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

        public DataTable ListarCompletoParaExportar(
            int cicloId,
            string analista,
            string estado,
            DateTime? fechaPlanificada)
        {
            if (cicloId <= 0)
                throw new ArgumentException("Debe seleccionar un ciclo.");

            return turnoDatos.ListarCompletoParaExportar(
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

        public DateTime? CalcularFechaDisponible(
            DateTime? fechaGuia,
            int? slaHoras,
            ISet<DateTime> feriados)
        {
            if (!fechaGuia.HasValue)
                return null;

            // El SLA se expresa en horas: cada bloque de 24 horas representa
            // un día hábil de espera desde la Fecha_OL de la receta.
            int diasHabiles = slaHoras.HasValue && slaHoras.Value > 0
                ? (int)Math.Ceiling(slaHoras.Value / 24m)
                : 0;
            DateTime fecha = fechaGuia.Value.Date;

            while (diasHabiles > 0)
            {
                fecha = fecha.AddDays(1);
                if (fecha.DayOfWeek != DayOfWeek.Saturday &&
                    fecha.DayOfWeek != DayOfWeek.Sunday &&
                    !feriados.Contains(fecha))
                {
                    diasHabiles--;
                }
            }

            return fecha;
        }

        public IList<string> ObtenerFranjas(string frecuencia, string apm)
        {
            return new List<string>
            {
                "08:00 a 13:00",
                "14:00 a 18:00"
            };
        }

        public void Guardar(
            int pedidoId,
            DateTime? fechaTurno,
            string franjaHoraria,
            string estado,
            string frecuencia,
            string apm,
            DateTime? fechaGuia,
            int? slaHoras,
            ISet<DateTime> feriados)
        {
            ValidarCambio(
                pedidoId, fechaTurno, franjaHoraria, estado,
                frecuencia, apm, fechaGuia, slaHoras, feriados);

            turnoDatos.Guardar(pedidoId, fechaTurno, franjaHoraria, estado);
        }

        private void ValidarCambio(
            int pedidoId,
            DateTime? fechaTurno,
            string franjaHoraria,
            string estado,
            string frecuencia,
            string apm,
            DateTime? fechaGuia,
            int? slaHoras,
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
                DateTime? fechaDisponible = CalcularFechaDisponible(
                    fechaGuia, slaHoras, feriados);
                if (!fechaDisponible.HasValue)
                    throw new InvalidOperationException(
                        "El pedido tiene guía, pero falta su fecha de creación para calcular el turno.");
                if (fechaTurno.Value.Date < fechaDisponible.Value.Date)
                    throw new InvalidOperationException(
                        "El turno solo puede asignarse desde " +
                        fechaDisponible.Value.ToString("dd/MM/yyyy") + ".");
                if (feriados.Contains(fechaTurno.Value.Date) ||
                    !EsDiaPermitido(frecuencia, fechaTurno.Value.DayOfWeek))
                    throw new InvalidOperationException(
                        "La fecha seleccionada no coincide con la frecuencia del APM.");
                if (!ObtenerFranjas(frecuencia, apm).Contains(franjaHoraria))
                    throw new InvalidOperationException(
                        "La franja seleccionada no está permitida para este APM.");
            }
        }

        public void GuardarReturnado(
            int cicloId,
            string clienteCodigo,
            IList<int> pedidoIds,
            IList<DateTime?> fechas,
            IList<string> franjas,
            IList<string> estados,
            string observacion,
            ISet<DateTime> feriados)
        {
            if (cicloId <= 0 || string.IsNullOrWhiteSpace(clienteCodigo))
                throw new ArgumentException("Debe seleccionar un APM válido.");
            if (pedidoIds == null || pedidoIds.Count == 0 ||
                fechas == null || franjas == null || estados == null ||
                pedidoIds.Count != fechas.Count ||
                pedidoIds.Count != franjas.Count ||
                pedidoIds.Count != estados.Count)
                throw new ArgumentException("No se detectaron cambios para returnar.");
            if (string.IsNullOrWhiteSpace(observacion) || observacion.Trim().Length > 500)
                throw new ArgumentException("La observación es obligatoria y admite hasta 500 caracteres.");

            for (int indice = 0; indice < pedidoIds.Count; indice++)
            {
                DataTable datos = turnoDatos.ObtenerDatosParaGuardar(pedidoIds[indice]);
                if (datos.Rows.Count == 0)
                    throw new InvalidOperationException(
                        "No se encontró un pedido Beta válido para returnar.");

                DataRow pedido = datos.Rows[0];
                ValidarCambio(
                    pedidoIds[indice],
                    fechas[indice],
                    franjas[indice],
                    estados[indice],
                    Convert.ToString(pedido["FrecuenciaEntrega"]),
                    Convert.ToString(pedido["Apm"]),
                    pedido["FechaOl"] == DBNull.Value
                        ? (DateTime?)null
                        : Convert.ToDateTime(pedido["FechaOl"]),
                    pedido["TiempoEntregaHoras"] == DBNull.Value
                        ? (int?)null
                        : Convert.ToInt32(pedido["TiempoEntregaHoras"]),
                    feriados);
            }

            turnoDatos.GuardarReturnado(
                cicloId,
                clienteCodigo.Trim(),
                pedidoIds,
                fechas,
                franjas,
                estados,
                observacion);
        }

        public DataTable ListarHistorialReturnados(int cicloId, string analista,
            string estado, DateTime? fechaPlanificada, string filtroApm)
        {
            if (cicloId <= 0) throw new ArgumentException("Debe seleccionar un ciclo.");
            return turnoDatos.ListarHistorialReturnados(
                cicloId, analista, estado, fechaPlanificada, filtroApm);
        }

        public void GuardarDesdePedido(
            int pedidoId,
            DateTime? fechaTurno,
            string franjaHoraria,
            string estado,
            ISet<DateTime> feriados)
        {
            DataTable datos = turnoDatos.ObtenerDatosParaGuardar(pedidoId);
            if (datos.Rows.Count == 0)
                throw new InvalidOperationException(
                    "No se encontró un pedido Beta válido para guardar el turno.");

            DataRow pedido = datos.Rows[0];
            Guardar(
                pedidoId,
                fechaTurno,
                franjaHoraria,
                estado,
                Convert.ToString(pedido["FrecuenciaEntrega"]),
                Convert.ToString(pedido["Apm"]),
                pedido["FechaOl"] == DBNull.Value
                    ? (DateTime?)null
                    : Convert.ToDateTime(pedido["FechaOl"]),
                pedido["TiempoEntregaHoras"] == DBNull.Value
                    ? (int?)null
                    : Convert.ToInt32(pedido["TiempoEntregaHoras"]),
                feriados);
        }

        private static bool EsDiaPermitido(string frecuencia, DayOfWeek dia)
        {
            string valor = Normalizar(frecuencia);
            // Los turnos se manejan de lunes a viernes: no se ofrecen ni se
            // aceptan sábados, aunque la frecuencia importada los mencione.
            if (dia == DayOfWeek.Saturday || dia == DayOfWeek.Sunday)
                return false;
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
