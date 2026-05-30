using LOGIC.SettingsLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace COMCOWEBSHOP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationController : ControllerBase
    {
        private readonly NotificationLogic _notificationLogic;

        public NotificationController(NotificationLogic notificationLogic)
        {
            _notificationLogic = notificationLogic;
        }

        [HttpGet("list")]
        [Authorize]
        public async Task<IActionResult> GetNotifications()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized("Invalid user");
                }

                var notifications = await _notificationLogic.GetUserNotifications(userId);
                var response = notifications.Select(n => new
                {
                    n.Id,
                    n.Message,
                    n.CreatedAt,
                    n.IsRead
                }).ToList();

                return Ok(response);
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { error = "Failed to retrieve notifications", message = ex.Message });
            }
        }

        [HttpPost("clear-all")]
        [Authorize]
        public async Task<IActionResult> ClearAllNotifications()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized("Invalid user");
                }

                var result = await _notificationLogic.ClearAllNotifications(userId);
                if (!result)
                {
                    return StatusCode(500, new { error = "Failed to clear notifications" });
                }

                return Ok(new { message = "All notifications cleared" });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { error = "Failed to clear notifications", message = ex.Message });
            }
        }
    }
}

