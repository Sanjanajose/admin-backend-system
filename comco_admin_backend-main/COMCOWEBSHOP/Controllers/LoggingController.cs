using COMCOWEBSHOP.Services;
using DAL.Entities;
using LOGIC.SettingsLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;


namespace COMCOWEBSHOP.Controllers
{


    public class CreateLogRequest
    {
        public string Loggable { get; set; }
        public int LoggableId { get; set; }
        public string ActionType { get; set; }
        public string Message { get; set; }
    }
    [Route("api/[controller]")]
    [ApiController]
    [EnableCors]
    [Authorize]
    public class LoggingController : ControllerBase
    {
        private readonly LoggingLogic Logger;
        private readonly IBackgroundTaskQueue taskQueue;

        public LoggingController(LoggingLogic _logger, IBackgroundTaskQueue _taskQueue)
        {
            Logger = _logger;
            taskQueue = _taskQueue;
        }

        [Route("all")]
        [HttpGet]
        public async Task<IActionResult> GetAllLogs([FromQuery] string? filter = null, [FromQuery] int? userId = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        {
            try
            {
                var res = await Logger.GetAllLogs(page, pageSize, filter, userId);
                return Ok(res);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = "Error retrieving logs", error = ex.Message });
            }
        }

        [Route("create")]
        [HttpPost]
        [Authorize]
        public IActionResult CreateLog([FromBody] CreateLogRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized("Invalid user");
            }

            try
            {
                var log = Logger.AddLogForRegUser(userId, request.Loggable, request.LoggableId, request.ActionType, request.Message);
                return Ok(new { message = "Log creation queued" });

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating log: {ex.Message}");
                return BadRequest(new { message = "Error creating log", error = ex.Message });
            }

        }


    }
}
