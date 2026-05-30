using DAL.Entities;
using DAL.Functions;
using LOGIC.SettingsLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace COMCOWEBSHOP.Controllers
{

    public class AdminUsersDto
    {
        public int id { get; set; }
        public string name { get; set; } = null!;
        public string type { get; set; } = null!;
        public string password { get; set; } = null!;
        public int? roleId { get; set; }
    }

    public class AdminLoginRequest
    {
        public int id { get; set; }
        public string name { get; set; } = null!;
        public string type { get; set; } = null!;
        public string password { get; set; } = null!;  // No JsonIgnore - needed for login
        public int RolesId { get; set; }
    }


    [Route("api/[controller]")]
    [ApiController]
    [EnableCors]
    public class Settings : ControllerBase
    {
        private readonly LoggingLogic logging;
        private readonly COMCOWEBSHOP.Services.IJwtTokenService jwtTokenService;

        public Settings(LoggingLogic _logger, COMCOWEBSHOP.Services.IJwtTokenService jwtTokenService)
        {
            logging = _logger;
            this.jwtTokenService = jwtTokenService;
        }

        [Route("GetAllAdminUsers")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAdminUsers()
        {
            AdminUsersLogic users = new AdminUsersLogic();
            var list = await users.GetAllSignup();

            return Ok(list ?? new List<AdminUsers>());
        }

        [Route("GetAllUserss")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAllUserss()
        {
            AdminUsersLogic users = new AdminUsersLogic();
            var list = await users.GetAllSignup();

            return Ok(list ?? new List<AdminUsers>());
        }

        [Route("SaveAdminUserss")]
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> SaveAdminUsers([FromBody] AdminUsersDto obj)
        {
            try
            {
                AdminUsersLogic users = new AdminUsersLogic();
                var get = await users.CreateNewUser(Convert.ToString(obj.id), obj.name, obj.type, obj.password, obj.roleId ?? 0);
                if (get.id > 0)
                {
                    var userId = GetUserIdFromClaims();
                    if (userId.HasValue)
                    {
                        // Validate that the user exists before trying to log
                        var userExists = users.getbyidSignups(userId.Value.ToString());
                        if (userExists != null)
                        {
                            try
                    {
                        logging.AddLog(userId.Value, get.GetType().Name, get.id, (obj.id > 0 ? "Update" : "Create"), "created user " + get.name);
                            }
                            catch (DbUpdateException dbEx)
                            {
                                // Log the error but don't fail the user creation/update
                                Console.WriteLine($"Failed to log action (DbUpdateException): {dbEx.Message}");
                            }
                            catch (Exception logEx)
                            {
                                // Log the error but don't fail the user creation/update
                                Console.WriteLine($"Failed to log action: {logEx.Message}");
                            }
                        }
                        else
                        {
                            Console.WriteLine($"User ID {userId.Value} from JWT claims does not exist in database. Skipping log.");
                        }
                    }
                }
                return Ok(get);
            }
            catch (DbUpdateException dbEx)
            {
                // Handle Entity Framework database constraint errors
                string errorMessage = dbEx.Message;
                
                // Navigate through inner exceptions to find the actual SQL error
                Exception? innerEx = dbEx.InnerException;
                while (innerEx != null)
                {
                    errorMessage = innerEx.Message;
                    innerEx = innerEx.InnerException;
                }
                
                // Check for common database constraint errors
                if (errorMessage.Contains("UNIQUE KEY constraint") || 
                    errorMessage.Contains("duplicate key") || 
                    errorMessage.Contains("unique constraint") ||
                    errorMessage.Contains("IX_AdminUsers_name") ||
                    errorMessage.Contains("Cannot insert duplicate key"))
                {
                    errorMessage = "A user with this email already exists.";
                }
                else if (errorMessage.Contains("FOREIGN KEY constraint") || 
                         errorMessage.Contains("foreign key") ||
                         errorMessage.Contains("FK_AdminUsers_Roles") ||
                         errorMessage.Contains("The INSERT statement conflicted with the FOREIGN KEY constraint"))
                {
                    errorMessage = "Invalid role selected. Please select a valid role.";
                }
                
                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                // Extract inner exception message for better error reporting
                string errorMessage = ex.Message;
                Exception? innerEx = ex.InnerException;
                while (innerEx != null)
                {
                    errorMessage = innerEx.Message;
                    innerEx = innerEx.InnerException;
                }
                
                // Check for specific error messages from data access layer
                if (errorMessage.Contains("Email already exits") || 
                    errorMessage.Contains("Email already exists") ||
                    errorMessage.Contains("IX_adminusers_name"))
                {
                    errorMessage = "A user with this email already exists.";
                }
                else if (errorMessage.Contains("User not found"))
                {
                    errorMessage = "User not found.";
                }
                else if (errorMessage.Contains("Error while") || 
                         errorMessage.Contains("An error occurred while saving"))
                {
                    // If we still have a generic error, try to extract more details
                    if (ex.InnerException != null)
                    {
                        errorMessage = ex.InnerException.Message;
                    }
                }
                
                return BadRequest(errorMessage);
            }
        }

        [Route("DeleteAdminUserss")]
        [HttpGet]
        [Authorize]
        public AdminUsers DeleteAdminUsers(string id)
        {
            AdminUsersLogic user = new AdminUsersLogic();
            var get = user.DeleteSignups(id);
            var userId = GetUserIdFromClaims();
            if (userId.HasValue && get != null)
            {
                try
            {
                logging.AddLog(userId.Value, get.GetType().Name, get.id, "Delete", "deleted user " + get.name);
                }
                catch (Exception ex)
                {
                    // If logging fails (e.g., foreign key constraint), continue without logging
                    // The deletion was successful, so we don't want to fail the request
                    Console.WriteLine($"Failed to log deletion: {ex.Message}");
                }
            }
            return get;
        }

        [Route("GetByIdAdminUsers")]
        [HttpGet]
        [Authorize]
        public IActionResult GetByIdAdminUserss(string id)
        {
            AdminUsersLogic user = new AdminUsersLogic();
            var get = user.getbyidSignups(id);
            if (get == null)
            {
                return NotFound(new { message = "Admin user not found" });
            }
            return Ok(get);
        }

        [Route("GetUserByAdminEmail")]
        [HttpPost]
    [AllowAnonymous]
    public IActionResult GetAdminLogin([FromBody] AdminLoginRequest request)
        {
            // Convert DTO to entity for login check
            AdminUsers obj = new AdminUsers
        {
                id = request.id,
                name = request.name,
                type = request.type,
                password = request.password,
                RolesId = request.RolesId
            };
            
            AdminUsersLogic user = new AdminUsersLogic();
            var get = user.Getlogin(obj);
            if (get != null)
            {
                logging.AddLog(get.id, get.GetType().Name, get.id, "Login", get.name + " logged in");
                
                // Generate JWT token
                var token = jwtTokenService.GenerateToken(get.id, get.name, get.name, "Admin");
                
                // Return user data with token (excluding password)
                var response = new
                {
                    id = get.id,
                    name = get.name,
                    email = get.name, // Email is stored in name column
                    type = get.type,
                    rolesId = get.RolesId,
                    roles = get.Roles != null ? new
                    {
                        id = get.Roles.Id,
                        name = get.Roles.Name,
                        rolesAbilities = get.Roles.RolesAbilities?.Select(ra => new
                        {
                            id = ra.Id,
                            abilities = ra.Abilities != null ? new
                            {
                                id = ra.Abilities.Id,
                                module = ra.Abilities.Module,
                                action = ra.Abilities.Action
                            } : null
                        }).ToList()
                    } : null,
                    token = token
                };
                
                return Ok(response);
            }
            return BadRequest("Invalid Credentials");
        }

        [Route("Logout")]
        [HttpPost]
        [Authorize]
        public IActionResult Logout()
        {
            try
            {
                var userId = GetUserIdFromClaims();
                if (!userId.HasValue)
                {
                    return Unauthorized("User ID not found in token.");
                }

                AdminUsersLogic userLogic = new AdminUsersLogic();
                var user = userLogic.getbyidSignups(userId.Value.ToString());
                if (user != null)
                {
                    try
                    {
                        logging.AddLog(userId.Value, user.GetType().Name, user.id, "Logout", user.name + " logged out");
                    }
                    catch (Exception logEx)
                    {
                        Console.WriteLine($"Failed to log admin logout: {logEx.Message}");
                    }
                }

                return Ok(new { message = "Logged out successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Logout failed");
            }
        }

        [Route("GetEmailLogs")]
        [HttpGet]
        [Authorize]
        public IActionResult GetEmailLogs()
        {
            // Extract user ID from JWT token claims
            var userId = GetUserIdFromClaims();

            AdminUsersLogic userLogic = new AdminUsersLogic();
            var logs = userLogic.GetEmailLogs(userId);
            return Ok(logs);
        }

        // Helper method to extract user ID from JWT claims
        private int? GetUserIdFromClaims()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                           ?? User.FindFirst("sub")?.Value;
            
            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }
            return null;
        }

    }
}
