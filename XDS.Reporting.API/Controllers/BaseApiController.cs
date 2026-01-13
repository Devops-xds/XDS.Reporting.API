using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace XDS.Reporting.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BaseApiController : ControllerBase
    {
        protected bool IsAuthenticated => HttpContext.Session.GetString("UserId") != null;
        protected bool IsAdmin => HttpContext.Session.GetString("Role") == "Admin";
        // ← "Role" pas "UserRole"
        //protected string CurrentUserName => HttpContext.Session.GetString("FullName") ?? "Inconnu";
        protected string CurrentUserEmail => HttpContext.Session.GetString("Email") ?? "";

        /// <summary>
        /// À appeler au début de chaque endpoint protégé
        /// </summary>
        /// <param name="adminOnly">true = Admin seulement, false = Admin + User</param>
        /// <returns>null si OK, sinon Unauthorized ou Forbid</returns>
        protected IActionResult RequireAuth(bool adminOnly = false)
        {
            if (!IsAuthenticated)
                return Unauthorized(new { message = "You must be connected." });

            if (adminOnly && !IsAdmin)
                return StatusCode(403, new { message = "Access restricted to administrators." });

            return null!; // tout est OK
        }
    }
}
