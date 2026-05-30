using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace COMCOWEBSHOP.Controllers
{
    public abstract class AppControllerBase : ControllerBase
    {
        protected int? ResolveUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                           ?? User.FindFirst("sub")?.Value;

            if (int.TryParse(userIdClaim, out var claimUserId))
            {
                return claimUserId;
            }

            if (Request.Headers.TryGetValue("Userid", out var headerValue) &&
                int.TryParse(headerValue, out var headerUserId))
            {
                return headerUserId;
            }

            return null;
        }

        protected string? ResolveUserRole()
        {
            var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value
                         ?? User.FindFirst("role")?.Value;

            if (!string.IsNullOrWhiteSpace(roleClaim))
            {
                return roleClaim;
            }

            return null;
        }

        protected string? ResolveAppLanguage()
        {
            if (Request.Headers.TryGetValue("App-Language", out var langValue) &&
                !string.IsNullOrWhiteSpace(langValue))
            {
                return langValue.ToString();
            }

            return null;
        }
    }
}
