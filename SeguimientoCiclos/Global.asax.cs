using System;
using System.Security.Principal;
using System.Web;
using System.Web.Security;

namespace SeguimientoCiclos
{
    public class AplicacionWebForms : HttpApplication
    {
        protected void Application_Start()
        {
            // La inicialización global de WebForms se agregará aquí cuando sea necesaria.
        }

        protected void Application_AuthenticateRequest(object sender, EventArgs e)
        {
            if (Context.User == null ||
                !Context.User.Identity.IsAuthenticated ||
                !(Context.User.Identity is FormsIdentity))
            {
                return;
            }

            FormsIdentity identidad = (FormsIdentity)Context.User.Identity;
            Context.User = new GenericPrincipal(identidad, new[] { identidad.Ticket.UserData });
        }

        protected void Application_AuthorizeRequest(object sender, EventArgs e)
        {
            string ruta = Request.AppRelativeCurrentExecutionFilePath ?? string.Empty;
            if (!ruta.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase) ||
                ruta.Equals("~/Login.aspx", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Context.User != null && Context.User.Identity.IsAuthenticated)
            {
                if (Context.User.IsInRole("Customer") &&
                    !EsRutaPermitidaParaCustomer(ruta))
                {
                    Response.Redirect("~/Turnos.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                }
                return;
            }

            string destino = Server.UrlEncode(Request.RawUrl);
            Response.Redirect("~/Login.aspx?returnUrl=" + destino, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private static bool EsRutaPermitidaParaCustomer(string ruta)
        {
            return ruta.Equals("~/Turnos.aspx", StringComparison.OrdinalIgnoreCase) ||
                   ruta.Equals("~/ImportarPedidos.aspx", StringComparison.OrdinalIgnoreCase) ||
                   ruta.Equals("~/CerrarSesion.aspx", StringComparison.OrdinalIgnoreCase);
        }

        protected void Application_EndRequest(object sender, EventArgs e)
        {
            Response.Headers.Set("X-Content-Type-Options", "nosniff");
            Response.Headers.Set("X-Frame-Options", "DENY");
            Response.Headers.Set("Referrer-Policy", "strict-origin-when-cross-origin");
            Response.Headers.Set("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
            Response.Headers.Set("Content-Security-Policy",
                "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; object-src 'none'; base-uri 'self'; frame-ancestors 'none'; form-action 'self'");
        }
    }
}
