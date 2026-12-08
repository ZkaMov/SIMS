using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Http;
using System;
using System.Linq;

namespace SIMS.Security
{
    public class RoleAuthorizeAttribute : Attribute, IAuthorizationFilter
    {
        private readonly string[] _roles;

        public RoleAuthorizeAttribute(params string[] roles)
        {
            _roles = roles ?? Array.Empty<string>();
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var session = context.HttpContext.Session;

            string username = session.GetString("Username") ?? "";
            string role = session.GetString("Role") ?? "";

            // Redirect unauthenticated users to login.
            if (string.IsNullOrWhiteSpace(username))
            {
                context.Result = new RedirectToActionResult(
                    "Login",
                    "Account",
                    null);

                return;
            }

            // Reject invalid or unauthorised roles.
            if (string.IsNullOrWhiteSpace(role) ||
                !_roles.Contains(role, StringComparer.OrdinalIgnoreCase))
            {
                context.Result = new RedirectToActionResult(
                    "Index",
                    "Home",
                    null);

                return;
            }
        }
    }
}