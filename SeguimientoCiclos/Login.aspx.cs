using System;
using System.Collections.Concurrent;
using System.Configuration;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Security;

namespace SeguimientoCiclos
{
    public partial class Login : System.Web.UI.Page
    {
        private const int MaximoIntentos = 5;
        private static readonly ConcurrentDictionary<string, IntentosLogin> intentos =
            new ConcurrentDictionary<string, IntentosLogin>();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Request.IsAuthenticated)
            {
                Response.Redirect("~/Inicio.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
        }

        protected void btnIngresar_Click(object sender, EventArgs e)
        {
            Page.Validate("Login");
            if (!Page.IsValid) return;

            string usuario = (txtUsuario.Text ?? string.Empty).Trim();
            string claveIntento = (Request.UserHostAddress ?? string.Empty) + "|" + usuario.ToUpperInvariant();
            if (EstaBloqueado(claveIntento))
            {
                pnlError.Visible = true;
                lblError.Text = "Demasiados intentos. Espere 15 minutos y vuelva a intentar.";
                return;
            }
            string hash = CalcularHash(txtContrasena.Text ?? string.Empty);
            string rol = ObtenerRol(usuario, hash);
            if (rol == null)
            {
                RegistrarFallo(claveIntento);
                pnlError.Visible = true;
                lblError.Text = "Usuario o contraseña incorrectos.";
                return;
            }

            IntentosLogin descartado;
            intentos.TryRemove(claveIntento, out descartado);

            FormsAuthenticationTicket ticket = new FormsAuthenticationTicket(
                1, usuario, DateTime.Now, DateTime.Now.AddHours(8), false, rol,
                FormsAuthentication.FormsCookiePath);
            HttpCookie cookie = new HttpCookie(
                FormsAuthentication.FormsCookieName,
                FormsAuthentication.Encrypt(ticket));
            cookie.HttpOnly = true;
            cookie.Secure = Request.IsSecureConnection;
            cookie.Path = FormsAuthentication.FormsCookiePath;
            Response.Cookies.Add(cookie);

            string returnUrl = Request.QueryString["returnUrl"];
            string destino = EsUrlLocal(returnUrl) ? returnUrl : ResolveUrl("~/Inicio.aspx");
            Response.Redirect(destino, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private static string ObtenerRol(string usuario, string hash)
        {
            if (Coincide(usuario, "Seguridad.Admin.Usuario") &&
                Coincide(hash, "Seguridad.Admin.PasswordHash"))
                return "Administrador";

            if (Coincide(usuario, "Seguridad.Invitado.Usuario") &&
                Coincide(hash, "Seguridad.Invitado.PasswordHash"))
                return "Invitado";

            if (Coincide(usuario, "Seguridad.Customer.Usuario") &&
                Coincide(hash, "Seguridad.Customer.PasswordHash"))
                return "Customer";

            return null;
        }

        private static bool Coincide(string valor, string clave)
        {
            string esperado = ConfigurationManager.AppSettings[clave] ?? string.Empty;
            byte[] izquierda = Encoding.UTF8.GetBytes(valor ?? string.Empty);
            byte[] derecha = Encoding.UTF8.GetBytes(esperado);
            if (izquierda.Length != derecha.Length) return false;

            int diferencia = 0;
            for (int i = 0; i < izquierda.Length; i++) diferencia |= izquierda[i] ^ derecha[i];
            return diferencia == 0;
        }

        private static string CalcularHash(string valor)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(valor));
                StringBuilder resultado = new StringBuilder(bytes.Length * 2);
                foreach (byte item in bytes) resultado.Append(item.ToString("x2"));
                return resultado.ToString();
            }
        }

        private static bool EsUrlLocal(string url)
        {
            return !string.IsNullOrWhiteSpace(url) && url.StartsWith("/") &&
                   !url.StartsWith("//") && !url.StartsWith("/\\");
        }

        private static bool EstaBloqueado(string clave)
        {
            IntentosLogin intento;
            if (!intentos.TryGetValue(clave, out intento)) return false;
            if (DateTime.UtcNow > intento.BloqueadoHasta)
            {
                IntentosLogin descartado;
                intentos.TryRemove(clave, out descartado);
                return false;
            }
            return intento.Fallos >= MaximoIntentos;
        }

        private static void RegistrarFallo(string clave)
        {
            intentos.AddOrUpdate(clave,
                _ => new IntentosLogin { Fallos = 1, BloqueadoHasta = DateTime.UtcNow.AddMinutes(15) },
                (_, anterior) => new IntentosLogin
                {
                    Fallos = anterior.Fallos + 1,
                    BloqueadoHasta = DateTime.UtcNow.AddMinutes(15)
                });
        }

        private class IntentosLogin
        {
            public int Fallos { get; set; }
            public DateTime BloqueadoHasta { get; set; }
        }
    }
}
