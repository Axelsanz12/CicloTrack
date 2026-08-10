using System;
using System.Web;
using System.Web.Security;

namespace SeguimientoCiclos
{
    public partial class CerrarSesion : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            FormsAuthentication.SignOut();

            HttpCookie cookie = new HttpCookie(FormsAuthentication.FormsCookieName, string.Empty);
            cookie.Expires = DateTime.UtcNow.AddDays(-1);
            cookie.Path = FormsAuthentication.FormsCookiePath;
            cookie.HttpOnly = true;
            cookie.Secure = Request.IsSecureConnection;
            Response.Cookies.Add(cookie);

            Response.Redirect(ResolveUrl("~/Login.aspx"), false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
