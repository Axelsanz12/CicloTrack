using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using SeguimientoCiclos.Dominio;
using SeguimientoCiclos.Negocio;

namespace SeguimientoCiclos
{
    // Punto de entrada exclusivo para Google Apps Script. No usa sesión ni UI.
    public partial class SincronizarPlanificacion : System.Web.UI.Page
    {
        private const int MaximoCaracteres = 1024 * 1024;
        private readonly ImportacionPlanificacionNegocio planificacionNegocio =
            new ImportacionPlanificacionNegocio();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!string.Equals(Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
            {
                Responder(405, false, "Método no permitido.");
                return;
            }

            string cuerpo;
            using (StreamReader lector = new StreamReader(Request.InputStream, Encoding.UTF8))
            {
                cuerpo = lector.ReadToEnd();
            }

            if (string.IsNullOrWhiteSpace(cuerpo) || cuerpo.Length > MaximoCaracteres)
            {
                Responder(400, false, "El envío no es válido.");
                return;
            }

            if (!FirmaValida(cuerpo))
            {
                Responder(401, false, "No autorizado.");
                return;
            }

            try
            {
                JavaScriptSerializer serializador = new JavaScriptSerializer
                {
                    MaxJsonLength = MaximoCaracteres
                };
                SolicitudSincronizacion solicitud =
                    serializador.Deserialize<SolicitudSincronizacion>(cuerpo);
                int actualizaciones = planificacionNegocio.SincronizarBaseBetaPorCodigoPostal(
                    solicitud == null ? null : solicitud.Filas);

                Responder(200, true, "Planificación actualizada.", actualizaciones);
            }
            catch (ArgumentException ex)
            {
                Responder(400, false, ex.Message);
            }
            catch
            {
                // No se exponen detalles de base de datos ni configuración.
                Responder(500, false, "No se pudo actualizar la planificación.");
            }
        }

        private bool FirmaValida(string cuerpo)
        {
            string secreto = ConfigurationManager.AppSettings[
                "Sincronizacion.Planificacion.ClaveSecreta"];
            string marcaTiempo = Request.Headers["X-Planificacion-Timestamp"];
            string firma = Request.Headers["X-Planificacion-Signature"];
            long milisegundos;

            if (string.IsNullOrWhiteSpace(secreto) ||
                string.IsNullOrWhiteSpace(marcaTiempo) ||
                string.IsNullOrWhiteSpace(firma) ||
                !long.TryParse(marcaTiempo, out milisegundos))
            {
                return false;
            }

            DateTimeOffset fechaEnvio;
            try
            {
                fechaEnvio = DateTimeOffset.FromUnixTimeMilliseconds(milisegundos);
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }

            if (Math.Abs((DateTimeOffset.UtcNow - fechaEnvio).TotalMinutes) > 15)
                return false;

            byte[] recibida;
            try
            {
                recibida = Convert.FromBase64String(firma);
            }
            catch (FormatException)
            {
                return false;
            }

            byte[] esperada;
            using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secreto)))
            {
                esperada = hmac.ComputeHash(
                    Encoding.UTF8.GetBytes(marcaTiempo + "." + cuerpo));
            }

            return CompararEnTiempoConstante(esperada, recibida);
        }

        private static bool CompararEnTiempoConstante(byte[] izquierda, byte[] derecha)
        {
            if (izquierda == null || derecha == null || izquierda.Length != derecha.Length)
                return false;

            int diferencia = 0;
            for (int indice = 0; indice < izquierda.Length; indice++)
                diferencia |= izquierda[indice] ^ derecha[indice];
            return diferencia == 0;
        }

        private void Responder(int estado, bool correcto, string mensaje, int filas = 0)
        {
            JavaScriptSerializer serializador = new JavaScriptSerializer();
            Response.Clear();
            Response.StatusCode = estado;
            Response.TrySkipIisCustomErrors = true;
            Response.ContentType = "application/json";
            Response.Write(serializador.Serialize(new
            {
                correcto,
                mensaje,
                filas
            }));
            Context.ApplicationInstance.CompleteRequest();
        }

        private sealed class SolicitudSincronizacion
        {
            public IList<ActualizacionPlanificacionCp> Filas { get; set; }
        }
    }
}
