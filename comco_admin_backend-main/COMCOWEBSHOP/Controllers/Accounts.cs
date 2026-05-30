using DAL.DataContext;
using DAL.Entities;
using DAL.Functions;
using DAL.Interfaces;
using LOGIC.SettingsLogic;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MimeKit;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Dynamic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web.Helpers;

namespace COMCOWEBSHOP.Controllers
{
    public class DeliveryOptions
    {
        public string? DeliveryTerm { get; set; }
        public string? MinWeight { get; set; }
        public int? OrderFrequency { get; set; }
        public int? OrdersThisWeek { get; set; }
        public string? PriceListGroup { get; set; }
        public string? DeliveryTermNote { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    [EnableCors]
    [Authorize]
    public class Accounts : AppControllerBase
    {
        private readonly LoggingLogic logging;
        private readonly FreightSettingsLogic freightSettingsLogic;
        private readonly COMCOWEBSHOP.Services.IJwtTokenService jwtTokenService;
        private readonly IConfiguration _configuration;
        private readonly NotificationLogic notificationLogic;
        private readonly i_register _registerLogic;
        private readonly registerLogic _regLogic;
        private readonly IPasswordService _passwordService;
        private readonly HttpClient _httpClient;


        private static readonly HashSet<string> AllowedMandants = new(StringComparer.OrdinalIgnoreCase)
        {
            "ZA",
            "GER"
        };
        private static readonly HashSet<string> AllowedPriceGroups = new(StringComparer.OrdinalIgnoreCase)
        {
            "A00",
            "B00",
            "C00",
            "M00",
            "S01"
        };

        public Accounts(LoggingLogic _logger, FreightSettingsLogic _freightSettingsLogic, COMCOWEBSHOP.Services.IJwtTokenService jwtTokenService, IConfiguration configuration, NotificationLogic _notificationLogic, i_register registerLogic, IPasswordService passwordService, registerLogic regLogic, HttpClient httpClient)
        {
            logging = _logger;
            freightSettingsLogic = _freightSettingsLogic;
            this.jwtTokenService = jwtTokenService;
            _configuration = configuration;
            notificationLogic = _notificationLogic;
            _registerLogic = registerLogic;
            _passwordService = passwordService;
            _regLogic = regLogic;
            _httpClient = httpClient;

        }

        [Route("GetAllCategories")]
        [HttpGet]
        public async Task<List<Categories>> GetCategories()
        {
            CategoriesLogic cat = new CategoriesLogic();
            var list = await cat.GetAllCategories();
            return list;
        }

        [Route("SaveCategories")]
        [HttpPost]
        public Task<bool> SaveCategoriess(Categories obj)
        {
            CategoriesLogic cat = new CategoriesLogic();
            var get = cat.CreateNewCategory(obj.name, Convert.ToString(obj.Categories_ID), obj.slug);
            return get;
        }

        [Route("DeleteCategories")]
        [HttpGet]
        public string DeleteCategories(string id)
        {
            CategoriesLogic cat = new CategoriesLogic();
            var get = cat.DeleteCategoriess(id);
            return get;
        }

        [Route("GetByIdCategories")]
        [HttpGet]
        public IActionResult GetByIdCategoriess(string id)
        {
            CategoriesLogic cat = new CategoriesLogic();
            var get = cat.getbyidCategoriess(id);
            return Ok(get);
        }

        [Route("GetAllUser")]
        [HttpGet]
        public async Task<List<registeration>> GetUsers()
        {
            var list = await _registerLogic.GetAll();
            return list;
        }

        [Route("GetCompanies")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAllCompanies()
        {
            var list = await _registerLogic.GetAllCompanies();
            return Ok(list);
        }

        [Route("GetUserType")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetType()
        {
            var userId = ResolveUserId();
            var role = ResolveUserRole();
            if (!userId.HasValue || role != "User")
                return StatusCode(401, new { message = "Forbidden", success = false });

            string userType = await _regLogic.GetUserType(userId.Value);
            return Ok(userType);
        }

        [Route("get-recent-companies")]
        [HttpGet]
        public async Task<List<registeration>> GetRecentCompanies()
        {
            var list = await _registerLogic.GetCreatedToday();
            return list;
        }

        [Route("GetCompanyAddresses/{id}")]
        [HttpGet]
        public async Task<IActionResult> GetCompanyRegisterations(int id)
        {
            int? userId = ResolveUserId();
            string? userRole = ResolveUserRole();

            if (!userId.HasValue || (userRole != "User"))
            {
                return BadRequest("Unable to resolve admin user.");
            }

            var list = await _registerLogic.GetCompanyRegisterations(id, userId.Value);
            return Ok(list);
        }

        //[Route("SaveUser")]
        //[HttpPost]
        //public async Task<IActionResult> SaveUsers(regDTO obj1)
        //{
        //    var userId = ResolveUserId();
        //    if (!userId.HasValue)
        //    {
        //        return BadRequest("Unable to resolve admin user.");
        //    }

        //    if (obj1.id <= 0 && string.IsNullOrWhiteSpace(obj1.password))
        //    {
        //        return BadRequest("Password is required for new companies.");
        //    }

        //    string passwordToUse = obj1.password ?? string.Empty;

        //    if (obj1.id > 0 && string.IsNullOrWhiteSpace(passwordToUse))
        //    {
        //        var existing = _registerLogic.getbyid(obj1.id.ToString());
        //        if (existing == null)
        //            return BadRequest("Company not found.");

        //        passwordToUse = existing.password ?? string.Empty;
        //    }

        //    try
        //    {
        //        var result = await _registerLogic.Add(
        //            obj1.purchasevolume,
        //            obj1.productrequired,
        //            obj1.materialpurchased,
        //            obj1.orderrate,
        //            obj1.frameworksagreement,
        //            obj1.industries,
        //            obj1.keymanager,
        //            obj1.country,
        //            obj1.vatno,
        //            obj1.firmanumber,
        //            obj1.companyname,
        //            obj1.companyaddress,
        //            obj1.postalcode,
        //            obj1.Mandant,
        //            obj1.PriceGroup,
        //            obj1.firstname,
        //            obj1.lastname,
        //            obj1.contact,
        //            obj1.alterantecontactno,
        //            obj1.email,
        //            passwordToUse,
        //            obj1.usertype,
        //            obj1.vatverified ?? false,
        //            obj1.FreeOfShipping,
        //            userId.Value
        //        );

        //        // Auto-send onboarding/registration confirmation for new registrations only
        //        // if (obj1.id <= 0 && result != null && !string.IsNullOrWhiteSpace(result.email))
        //        // {
        //        //     try
        //        //     {
        //        //         var companyName = string.IsNullOrWhiteSpace(result.companyname)
        //        //             ? "COMCO EPP"
        //        //             : result.companyname;

        //        //         var welcomeSubject = "Welcome to COMCO EPP";
        //        //         var verificationToken = GenerateVerificationToken(result.id, result.email);
        //        //         var verificationLink = GenerateVerificationLink(verificationToken);
        //        //         var welcomeBody = BuildOnboardingTemplate(companyName, verificationLink);

        //        //         await logic.SendMail(
        //        //             "onboarding",
        //        //             new[] { result.email },
        //        //             welcomeSubject,
        //        //             welcomeBody,
        //        //             result.id.ToString(),
        //        //             userId.Value
        //        //         );
        //        //         Console.WriteLine($"Onboarding email sent successfully to: {result.email}");
        //        //     }
        //        //     catch (Exception ex)
        //        //     {
        //        //         Console.WriteLine($"Failed to send onboarding email to {result.email}: {ex.Message}");
        //        //         Console.WriteLine($"Stack trace: {ex.StackTrace}");
        //        //         // Don't fail registration if email fails, but log it
        //        //     }
        //        // }

        //        logging.AddLog(
        //            userId.Value,
        //            result.usertype == "Individual User" ? "registeration_individual" : result.GetType().Name,
        //            obj1.id > 0 ? obj1.id : result.id,
        //            obj1.id > 0 ? "Update" : "Create",
        //            $"{(obj1.id > 0 ? "updated" : "created")} {result.companyname}"
        //        );

        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(ex.Message);
        //    }
        //}

        [Route("UpdateAddress")]
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> UpdateCompanyAddress(regDTO reg)
        {
            try
            {
                registeration res = await _registerLogic.UpdateCompanyAddress(reg);
                return Ok(res);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }


        [Route("AddCompanyAddress")]
        [HttpPost]
        public async Task<IActionResult> AddCompanyAddress(regDTO reg)
        {
            string? userRole = ResolveUserRole();

            if (userRole != "Admin")
                return BadRequest("Forbidden.");

            try
            {
                int? userId = ResolveUserId();
                registeration res = await _registerLogic.AddCompanyAddress(reg);
                if (userId != null)
                {
                    logging.AddLog(userId.Value, "registeration", res.id, "Create", $"Added new address for company {res.companyname}");
                }
                return Ok(res);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Route("SaveUserGuest")]
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> SaveUsersGuest(regDTO obj1)
        {
            try
            {
                if (obj1.Language == null)
                    obj1.Language = ResolveAppLanguage();
                registeration? get;
                int? userId = ResolveUserId();
                string? userRole = ResolveUserRole();
                if (userId.HasValue && userRole == "User" && obj1.companyid.HasValue)
                {
                    get = await _registerLogic.AddCompanyAddress(obj1);
                }
                else
                {
                    get = await _registerLogic.Add(obj1);

                }

                if (get != null && get.id > 0)
                {
                    try
                    {
                        logging.AddLogForRegUser(get.id, "registeration", get.id, "Create", $"{get.email} guest registered company {get.companyname}");
                    }
                    catch (Exception logEx)
                    {
                        Console.WriteLine($"Failed to log guest registration: {logEx.Message}");
                    }
                }

                // Auto-send onboarding/registration confirmation for guest registration
                // if (get != null && !string.IsNullOrWhiteSpace(get.email))
                // {
                //     try
                //     {
                //         var companyName = string.IsNullOrWhiteSpace(get.companyname)
                //             ? "COMCO EPP"
                //             : get.companyname;

                //         var welcomeSubject = "Welcome to COMCO EPP";
                //         var verificationToken = GenerateVerificationToken(get.id, get.email);
                //         var verificationLink = GenerateVerificationLink(verificationToken);
                //         var welcomeBody = BuildOnboardingTemplate(companyName, verificationLink);

                //         await obj.SendMail(
                //             "onboarding",
                //             new[] { get.email },
                //             welcomeSubject,
                //             welcomeBody,
                //             get.id.ToString(),
                //             0 // no admin user context for guest
                //         );
                //         Console.WriteLine($"Onboarding email sent successfully to guest: {get.email}");
                //     }
                //     catch (Exception ex)
                //     {
                //         Console.WriteLine($"Failed to send onboarding email to guest {get.email}: {ex.Message}");
                //         Console.WriteLine($"Stack trace: {ex.StackTrace}");
                //         // Don't fail registration if email fails, but log it
                //     }
                // }

                return Ok(get);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Route("DeleteUser")]
        [HttpGet]
        [Authorize]
        public IActionResult DeleteUsers(long id)
        {
            var userRole = ResolveUserRole();
            if (userRole != "Admin")
                return StatusCode(403, new { message = "Forbidden", success = false });
            var deleted = _regLogic.Delete(id.ToString());
            var userId = ResolveUserId();
            if (userId.HasValue)
            {
                logging.AddLog(
                    userId.Value,
                    deleted.usertype == "Individual User" ? "registeration_individual" : deleted.GetType().Name,
                    deleted.id,
                    "Delete",
                    "deleted company " + deleted.companyname
                );
            }

            return Ok(deleted);
        }

        [Route("DeleteCompany")]
        [HttpGet]
        [Authorize]
        public IActionResult DeleteCompany(long id)
        {
            var userRole = ResolveUserRole();
            if (userRole != "Admin")
                return StatusCode(403, new { message = "Forbidden", success = false });
            var deleted = _regLogic.DeleteCompany(id.ToString());
            var userId = ResolveUserId();
            if (userId.HasValue)
            {
                logging.AddLog(
                    userId.Value,
                    "Companies",
                    deleted.id,
                    "Delete",
                    "deleted company " + deleted.companyname
                );
            }
            return Ok(deleted);
        }

        [Route("GetByIdUser")]
        [HttpGet]
        public IActionResult GetByIdUsers(string id)
        {
            var get = _registerLogic.getbyid(id);
            return Ok(get);
        }

        [Route("Publish")]
        [HttpGet]
        public string PublishAccount(string value, string id)
        {
            var get = _registerLogic.PublishAccount(value, id);
            return get;
        }

        [Route("Block")]
        [HttpGet]
        public string BlockAccount(string value, string id)
        {
            var get = _registerLogic.BlockAccount(value, id);
            return get;
        }

        public class ResetPasswordRequestDto
        {
            public string email { get; set; } = string.Empty;
        }

        public class CheckResetPasswordDto
        {
            public string code { get; set; } = string.Empty;
            public string email { get; set; } = string.Empty;
        }

        public class ResetPasswordDto
        {
            public string code { get; set; } = string.Empty;
            public string email { get; set; } = string.Empty;
            public string password { get; set; } = string.Empty;
        }

        [Route("ResetPasswordRequest")]
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPasswordRequest(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest("Email is required");

            try
            {
                bool reset = await _registerLogic.RequestResetPassword(email);
                if (reset) return Ok(new
                {
                    message = "Reset password requested!"
                }
                );

                return BadRequest("Something went wrong");
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Route("CheckResetPassword")]
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> CheckResetPassword(string email, string code)
        {
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(email))
                return BadRequest("Code and email are required");

            try
            {
                bool valid = await _registerLogic.CheckResetPassword(code, email);
                if (valid) return Ok(new
                {
                    message = "Valid!"
                });

                return BadRequest("Invalid or expired reset link");
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Route("ResetPassword")]
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto body)
        {
            if (body == null
                || string.IsNullOrWhiteSpace(body.code)
                || string.IsNullOrWhiteSpace(body.email)
                || string.IsNullOrWhiteSpace(body.password))
                return BadRequest("Code, email, and password are required");

            try
            {
                bool ok = await _registerLogic.ResetPassword(body.code, body.email, body.password);
                if (ok) return Ok(new
                {
                    message = "Password reset successfully!"
                });

                return BadRequest("Invalid or expired reset link");
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Route("mandants")]
        [HttpGet]
        public IActionResult GetMandants()
        {
            var mandants = AllowedMandants
                .OrderBy(m => m, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Ok(mandants);
        }

        public class CompanyAttributesUpdateRequest
        {
            public int CompanyId { get; set; }
            public string? Mandant { get; set; } = null!;
            public string? PriceGroup { get; set; }
            public int? AddressId { get; set; }
            public string? Lang { get; set; }
        }

        [HttpGet("price-groups")]
        public IActionResult GetPriceGroups()
        {
            var groups = AllowedPriceGroups
                .OrderBy(pg => pg, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Ok(groups);
        }

        [HttpGet("Profile")]
        public async Task<IActionResult> GetProfile()
        {
            var userId = ResolveUserId();
            if (!userId.HasValue)
                return StatusCode(401, new { message = "Forbidden", success = false });

            await using var context = new DBContext(DBContext.ops.dboptions);
            var user = await context.reg.Include(r => r.Company).FirstOrDefaultAsync(r => r.id == userId.Value && !r.isdisabled);
            if (user == null)
                return NotFound(new { message = "Profile not found" });

            var res = MapProfile(user);
            var freight = await freightSettingsLogic.FetchFreightSettings();
            res.GeneralMargin = freight.GeneralMargin;
            res.GeneralMargin = freight.CustomMargin;

            return Ok(res);
        }

        [HttpGet("GetEmails")]
        public async Task<IActionResult> GetAllEmails()
        {
            var userRole = ResolveUserRole();
            if (userRole != "Admin")
                return StatusCode(403, new { message = "Forbidden", success = false });

            var emails = await _registerLogic.GetAllEmails();
            return Ok(emails);
        }

        [HttpPut("Profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
        {
            if (request == null)
                return BadRequest(new { message = "Invalid payload" });

            var userId = ResolveUserId();
            if (!userId.HasValue)
                return StatusCode(401, new { message = "Forbidden", success = false });

            string? role = ResolveUserRole();
            if (role == null || role == "User")
                return StatusCode(403, new { message = "Forbidden: Unable to resolve user role", success = false });

            var dto = new CompanyUpdateDTO
            {
                id = request.CompanyId,
                purchasevolume = request.PurchaseVolume,
                productrequired = request.ProductRequired,
                materialpurchased = request.MaterialPurchased,
                orderrate = request.OrderRate,
                frameworksagreement = request.FrameworksAgreement,
                industries = request.Industries,
                keymanager = request.KeyManager,
                country = request.Country,
                vatno = request.VatNo,
                vatverified = request.VatVerified ?? false,
                companyname = request.CompanyName,
                companyaddress = request.CompanyAddress,
                firmanumber = request.FirmaNumber,
                postalcode = request.PostalCode,
                UpdatedBy = role == "Admin" ? userId.Value : null,
                Mandant = request.Mandant,
                Language = request.Language
            };

            var updatedCompany = await _registerLogic.Update(dto);

            return Ok(updatedCompany);
        }

        public class ProfileResponse
        {
            public int Id { get; set; }
            public string? CompanyName { get; set; }
            public string? CompanyAddress { get; set; }
            public string? PostalCode { get; set; }
            public string? Country { get; set; }
            public string? FirstName { get; set; }
            public string? LastName { get; set; }
            public string? Contact { get; set; }
            public string? AlternateContactNo { get; set; }
            public string? Email { get; set; }
            public string? PurchaseVolume { get; set; }
            public string? ProductRequired { get; set; }
            public string? MaterialPurchased { get; set; }
            public string? OrderRate { get; set; }
            public string? FrameworksAgreement { get; set; }
            public string? Industries { get; set; }
            public string? KeyManager { get; set; }
            public string? VatNo { get; set; }
            public string? Mandant { get; set; }
            public string? PriceGroup { get; set; }
            public bool FreeOfShipping { get; set; }
            public Companies? Company { get; set; }
            public double? GeneralMargin { get; set; }
            public double? CustomMargin { get; set; }
            public string? UserType { get; set; }
        }

        public class UpdateProfileRequest
        {
            public int CompanyId { get; set; }
            public string? CompanyName { get; set; }
            public string? CompanyAddress { get; set; }
            public string? PostalCode { get; set; }
            public string? Country { get; set; }
            public string? FirstName { get; set; }
            public string? LastName { get; set; }
            public string? Contact { get; set; }
            public string? AlternateContactNo { get; set; }
            public string? PurchaseVolume { get; set; }
            public string? ProductRequired { get; set; }
            public string? MaterialPurchased { get; set; }
            public string? OrderRate { get; set; }
            public string? FrameworksAgreement { get; set; }
            public string? Industries { get; set; }
            public string? KeyManager { get; set; }
            public string? VatNo { get; set; }
            public bool? VatVerified { get; set; }
            public string? FirmaNumber { get; set; }
            public string? Mandant { get; set; }
            public string? Language { get; set; }
        }

        [HttpPut("Profile/Password")]
        public async Task<IActionResult> UpdatePassword([FromBody] UpdatePasswordRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest(new { message = "Invalid password payload" });

            var userId = ResolveUserId();
            if (!userId.HasValue)
                return StatusCode(401, new { message = "Forbidden", success = false });

            await using var context = new DBContext(DBContext.ops.dboptions);
            var user = await context.reg.FirstOrDefaultAsync(r => r.id == userId.Value && !r.isdisabled);
            if (user == null)
                return NotFound(new { message = "Profile not found" });

            if (!string.IsNullOrWhiteSpace(request.CurrentPassword) && !string.Equals(user.password, request.CurrentPassword))
                return BadRequest(new { message = "Current password is incorrect" });

            user.password = request.NewPassword;
            user.LastUpdatedOn = DateTime.UtcNow;
            context.reg.Update(user);
            await context.SaveChangesAsync();

            try
            {
                logging.AddLogForRegUser(userId.Value, "registeration", userId.Value, "Update", $"{user.email} changed password");
            }
            catch (Exception logEx)
            {
                Console.WriteLine($"Failed to log password change: {logEx.Message}");
            }

            return Ok(new { success = true });
        }

        private static string BuildOnboardingTemplate(string companyName, string verificationLink)
        {
            var safeName = WebUtility.HtmlEncode(companyName);
            // Replace both English and German company name occurrences with COMCO EPP
            return OnboardingTemplateHtml
                .Replace("PLASTIX FACTORY", "COMCO EPP")
                .Replace("Die Dummy AG!", "COMCO EPP")
                .Replace("href='#'", $"href='{verificationLink}'");
        }

        private static string GenerateVerificationToken(int userId, string email)
        {
            // Generate a secure token based on user ID and email with a secret key
            // Using a secret key from JWT settings for consistency
            var secretKey = "YourSuperSecretKeyThatShouldBeAtLeast32CharactersLongForSecurity!";
            var data = $"{userId}|{email}|{secretKey}";
            using (var sha256 = SHA256.Create())
            {
                var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
                return Convert.ToBase64String(hash).Replace("+", "-").Replace("/", "_").Replace("=", "");
            }
        }

        private string GenerateVerificationLink(string token)
        {
            // Get base URL from request or configuration
            string baseUrl;
            if (Request != null)
            {
                baseUrl = $"{Request.Scheme}://{Request.Host}";
            }
            else
            {
                // Fallback to configuration or default
                baseUrl = "https://localhost:7234"; // Default for development
            }
            return $"{baseUrl}/api/Accounts/VerifyEmail?token={Uri.EscapeDataString(token)}";
        }

        [Route("VerifyEmail")]
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyEmail([FromQuery] string token)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(token))
                {
                    return Content(GetVerificationHtmlPage("Email Verification Failed", "Verification token is required. Please check your email and try again.", false, false), "text/html");
                }

                // Find user by checking token against all users
                using (var context = new DBContext(DBContext.ops.dboptions))
                {
                    var users = await context.reg.ToListAsync();
                    foreach (var user in users)
                    {
                        var expectedToken = GenerateVerificationToken(user.id, user.email);
                        if (expectedToken == token)
                        {
                            // Check if email is already verified
                            Dictionary<string, bool> emailStatus = string.IsNullOrEmpty(user.EmailStatusJson)
                                ? new Dictionary<string, bool>()
                                : JsonSerializer.Deserialize<Dictionary<string, bool>>(user.EmailStatusJson);

                            if (emailStatus.ContainsKey("emailVerified") && emailStatus["emailVerified"])
                            {
                                // Email already verified
                                return Content(GetVerificationHtmlPage("Email Already Verified", "Your email has already been verified. You can log in to your account.", true, true), "text/html");
                            }

                            // Mark email as verified in EmailStatusJson
                            emailStatus["emailVerified"] = true;
                            user.EmailStatusJson = JsonSerializer.Serialize(emailStatus);
                            user.LastUpdatedOn = DateTime.UtcNow;

                            context.reg.Update(user);
                            await context.SaveChangesAsync();

                            try
                            {
                                logging.AddLogForRegUser(user.id, "registeration", user.id, "Update", $"{user.email} verified email");
                            }
                            catch (Exception logEx)
                            {
                                Console.WriteLine($"Failed to log email verification: {logEx.Message}");
                            }

                            return Content(GetVerificationHtmlPage("Email Verified Successfully", "Your email has been verified successfully! You can now log in to your account.", true, false), "text/html");
                        }
                    }
                }

                return Content(GetVerificationHtmlPage("Email Verification Failed", "Invalid or expired verification token. Please request a new verification email.", false, false), "text/html");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error verifying email: {ex.Message}");
                return Content(GetVerificationHtmlPage("Email Verification Error", "An error occurred while verifying your email. Please try again later.", false, false), "text/html");
            }
        }

        private static string GetVerificationHtmlPage(string title, string message, bool isSuccess, bool isAlreadyVerified)
        {
            var icon = isSuccess ? "✅" : "❌";
            // Use COMCO EPP blue color theme
            var primaryColor = "#2760b1"; // COMCO EPP blue
            var buttonColor = isSuccess ? primaryColor : "#f44336";
            var buttonHoverColor = isSuccess ? "#1972b8" : "#da190b";

            // Determine login page URL - try to get from environment or use default
            var loginUrl = "http://localhost:4200/login"; // Default Angular frontend login page

            return $@"<!DOCTYPE html>
                <html lang='en'>
                <head>
                    <meta charset='UTF-8'>
                    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                    <title>{title}</title>
                    <style>
                        body {{
                            font-family: Arial, sans-serif;
                            background: linear-gradient(135deg, #f4f7fa 0%, #e8edf3 100%);
                            margin: 0;
                            padding: 0;
                            display: flex;
                            justify-content: center;
                            align-items: center;
                            min-height: 100vh;
                        }}
                        .container {{
                            background: white;
                            border-radius: 12px;
                            box-shadow: 0 10px 40px rgba(0,0,0,0.1);
                            padding: 40px;
                            text-align: center;
                            max-width: 500px;
                            width: 90%;
                            border-top: 4px solid {primaryColor};
                        }}
                        .icon {{
                            font-size: 64px;
                            margin-bottom: 20px;
                        }}
                        h1 {{
                            color: #333;
                            margin: 0 0 20px 0;
                            font-size: 28px;
                            font-weight: bold;
                        }}
                        p {{
                            color: #666;
                            font-size: 16px;
                            line-height: 1.6;
                            margin: 0 0 30px 0;
                        }}
                        .button {{
                            display: inline-block;
                            background-color: {buttonColor};
                            color: white;
                            padding: 12px 30px;
                            text-decoration: none;
                            border-radius: 6px;
                            font-weight: bold;
                            transition: background-color 0.3s;
                            border: none;
                            cursor: pointer;
                        }}
                        .button:hover {{
                            background-color: {buttonHoverColor};
                        }}
                        .logo {{
                            margin-bottom: 20px;
                            color: {primaryColor};
                            font-size: 24px;
                            font-weight: bold;
                        }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='logo'>COMCO EPP</div>
                        <div class='icon'>{icon}</div>
                        <h1>{title}</h1>
                        <p>{message}</p>
                        <a href='{loginUrl}' class='button'>Go to Login</a>
                    </div>
                </body>
                </html>";
                        }

                        // Sourced from frontend onboarding template
                        private const string OnboardingTemplateHtml = @"<!DOCTYPE html>
                <html lang='en'>
                <head>
                  <meta charset='UTF-8'/>
                  <title>Welcome to COMCO EPP</title>
                  <meta name='viewport' content='width=device-width, initial-scale=1.0'/>
                  <!--[if mso]>
                    <style type='text/css'>
                      .outlook-text16 { font-size:18px !important; }
                      .outlook-text18 { font-size:20px !important; }
                      .outlook-text14 { font-size:16px !important; }
                      .outlook-text13 { font-size:15px !important; }
                      .outlook-text11 { font-size:13px !important; }
                    </style>
                  <![endif]-->
                </head>
                <body style='margin: 0; padding: 0; font-family: ""Arial"", sans-serif; background-color: #f4f7fa; color: #333333;'>
                  <table width='100%' cellpadding='0' cellspacing='0' style='background-color: #f4f7fa;'>
                    <tr>
                      <td align='center' style='padding: 0; margin: 0;'>
                        <table width='360px' cellpadding='0' cellspacing='0' style='background-color: #ffffff; margin: 0px 0px; border-radius: 12px; box-shadow: 0 4px 16px rgba(0,0,0,0.05); overflow: hidden;'>
                          <!-- Header -->
                          <tr style='height:360px;'>
                            <td style='padding: 0; margin: 0;'>
                              <img alt='Plastix Factory' src='https://lh3.googleusercontent.com/pw/AP1GczNwixfExLwGTT28OTblHDz8h0AEINkaaMsFgNCWbwsVjJxdE9Q6UHbV8BdfQWiTnmFjXesmUth596k6iObbqfcDEYd2Ny1_5OzE1BvhYpHi5FqUDLEqqMsXbV0G4zOBEqVISGp_sSc5x_UbtBYkYYeRtQ=w1241-h544-s-no-gm?authuser=0'
                                   style='padding: 0px; text-align: center; background-size: cover; background-repeat: no-repeat; background-position: center; align-content: end; height: 490px; width:1150px; display: block; border: 0; line-height: 0; font-size: 0; vertical-align: top;'>
                            </td>
                          </tr>
                          <tr>
                            <td class='outlook-text16' style='padding: 40px 30px; word-break: break-word; word-wrap: break-word; font-family: Arial, sans-serif; font-size: 16px; line-height: 24px;'>
                              <table style='margin-bottom:45px;'>
                                <tr><td><p class='outlook-text16' style='font-size: 16px; line-height: 1.6; margin: 0; word-break: break-word; word-wrap: break-word;'>Hello and welcome to <strong>COMCO EPP</strong>! 🎉</p></td></tr>
                                <tr height='10px'><td></td></tr>
                                <tr><td>
                                  <p class='outlook-text16' style='font-size: 16px; line-height: 1.6; margin: 0; word-break: break-word; word-wrap: break-word;'>We're thrilled to have you with us. To activate your account and get started, please verify your email address by clicking the button below.</p>
                                </td></tr>
                              </table>
                              <div style='text-align: center; padding-bottom: 40px;'>
                                <table role='presentation' border='0' cellpadding='0' cellspacing='0' width='100%' style='border-collapse: collapse;'>
                                  <tr>
                                    <td align='center'>
                                      <table role='presentation' border='0' cellpadding='0' cellspacing='0' style='border-collapse: collapse; margin: auto;'>
                                        <tr><td aria-hidden='true' height='40' style='font-size: 40px; line-height: 40px; mso-line-height-rule: exactly;'>&#xA0;</td></tr>
                                        <tr>
                                          <td align='center' bgcolor='#2760b1' style='border-radius: 6px;'>
                                            <a href='#'
                                               target='_blank'
                                               style='display: inline-block; font-size: 16px; font-family: Arial, sans-serif; color: #ffffff; text-decoration: none; padding: 12px 24px; border-radius: 6px; border: 1px solid #2760b1; font-weight: bold;'>
                                              Verify Email
                                            </a>
                                          </td>
                                        </tr>
                                      </table>
                                    </td>
                                  </tr>
                                </table>
                              </div>
                              <p class='outlook-text14' style='font-size: 14px; color: #888888; text-align: center; margin-top: 40px;'>If you didn't request this email, please ignore it.</p>
                            </td>
                          </tr>
                          <tr><td><hr></td></tr>
                          <tr>
                            <td class='outlook-text16' style='padding: 40px 30px; word-break: break-word; word-wrap: break-word; white-space: normal; font-family: Arial, sans-serif; font-size: 16px; line-height: 24px; width: 100%;'>
                              <table style='margin-bottom:45px;'>
                                <tr><td><p class='outlook-text16' style='font-size: 16px; line-height: 1.6; margin: 0;'>Hallo und herzlich willkommen bei <strong>COMCO EPP</strong>! 🎉</p></td></tr>
                                <tr height='10px'><td></td></tr>
                                <tr><td>
                                  <p class='outlook-text16' style='font-size: 16px; line-height: 1.6; margin: 0;'>Wir freuen uns sehr, Sie bei uns begrüßen zu dürfen. Um Ihr Konto zu aktivieren und loszulegen, bestätigen Sie bitte Ihre E-Mail-Adresse, indem Sie</p>
                                  <p class='outlook-text16' style='font-size: 16px; line-height: 1.6; margin: 0;'>auf die Schaltfläche unten klicken.</p>
                                </td></tr>
                              </table>
                              <div style='text-align: center; padding-bottom: 40px;'>
                                <table role='presentation' border='0' cellpadding='0' cellspacing='0' width='100%' style='border-collapse: collapse;'>
                                  <tr>
                                    <td align='center'>
                                      <table role='presentation' border='0' cellpadding='0' cellspacing='0' style='border-collapse: collapse; margin: auto;'>
                                        <tr><td aria-hidden='true' height='40' style='font-size: 40px; line-height: 40px; mso-line-height-rule: exactly;'>&#xA0;</td></tr>
                                        <tr>
                                          <td align='center' bgcolor='#2760b1' style='border-radius: 6px;'>
                                            <a href='#'
                                               target='_blank'
                                               style='display: inline-block; font-size: 16px; font-family: Arial, sans-serif; color: #ffffff; text-decoration: none; padding: 12px 24px; border-radius: 6px; border: 1px solid #2760b1; font-weight: bold;'>
                                              E-Mail bestätigen
                                            </a>
                                          </td>
                                        </tr>
                                      </table>
                                    </td>
                                  </tr>
                                </table>
                              </div>
                              <p class='outlook-text14' style='font-size: 14px; color: #888888; text-align: center; margin-top: 40px;'>Wenn Sie diese E-Mail nicht angefordert haben, ignorieren Sie sie bitte.</p>
                            </td>
                          </tr>
                          <!-- Footer -->
                          <tr>
                            <td class='outlook-text13' style='background-color: #f0f4f8; padding: 30px 20px; text-align: center; font-size: 13px; color: #4a4a4a; border-top: 1px solid #d9e2ec;'>
                              <p class='outlook-text' style='margin: 0 0 10px 0; font-weight: bold; font-size: 14px;'>🌍 Global Offices:</p>
                              <p style='margin: 4px 0 14px 0; line-height: 1.5;'>COMCO EPP Austria – COMCO Nylon Germany – COMCO EPP Middle East FZCO – COMCO EPP East Asia & PI Division</p>
                              <p class='outlook-text13' style='margin: 0 0 10px 0; font-weight: bold; font-size: 13px;'>🌐 Explore more about our global presence:</p>
                              <p style='margin: 10px 0;'>
                                <a href='https://www.plastixfactory.com' style='color: #1972b8; text-decoration: none;'>www.plastixfactory.com</a>
                              </p>
                              <p class='outlook-text11' style='margin-top: 20px; font-size: 11px; color: #999;'>© 2025 COMCO EPP. All rights reserved.</p>
                            </td>
                          </tr>
                        </table>
                      </td>
                    </tr>
                  </table>
                </body>
                </html>";
        public class UpdatePasswordRequest
        {
            public string? CurrentPassword { get; set; }
            public string NewPassword { get; set; } = string.Empty;
        }

        private static ProfileResponse MapProfile(registeration user) => new()
        {
            Id = user.id,
            CompanyName = user.companyname,
            CompanyAddress = user.companyaddress,
            PostalCode = user.postalcode,
            Country = user.country,
            FirstName = user.firstname,
            LastName = user.lastname,
            Contact = user.contact,
            AlternateContactNo = user.alterantecontactno,
            Email = user.email,
            PurchaseVolume = user.purchasevolume,
            ProductRequired = user.productrequired,
            MaterialPurchased = user.materialpurchased,
            OrderRate = user.orderrate,
            FrameworksAgreement = user.frameworksagreement,
            Industries = user.industries,
            KeyManager = user.keymanager,
            VatNo = user.vatno,
            Mandant = user.Mandant,
            PriceGroup = user.PriceGroup,
            FreeOfShipping = user.FreeOfShipping,
            Company = user.Company,
            UserType = user.usertype
        };

        [Route("UpdateCompanyAttributes")]
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> SetCompanyAttributes([FromBody] CompanyAttributesUpdateRequest request)
        {
            if (request == null || request.CompanyId <= 0)
            {
                return BadRequest("A valid companyId is required.");
            }


            var userId = ResolveUserId();
            if (!userId.HasValue)
            {
                return Unauthorized("User context missing.");
            }

            var userRole = ResolveUserRole();

            var updated = await _registerLogic.UpdateCompanyAttributesAsync(request.CompanyId, request.Mandant, null, request.AddressId ?? null, request.Lang ?? null, userId);

            try
            {
                await using var context = new DBContext(DBContext.ops.dboptions);
                var isRegularUser = userRole != "Admin";

                if (isRegularUser)
                {
                    var regUser = await context.reg.FindAsync(userId.Value);
                    string userEmail = regUser?.email ?? $"user {userId.Value}";
                    logging.AddLogForRegUser(
                        userId.Value,
                        updated.GetType().Name,
                        updated.id,
                        "Update",
                        $"{userEmail} updated company {updated.companyname}"
                    );
                }
                else
                {
                    // Log as admin activity
                    logging.AddLog(
                        userId.Value,
                        updated.GetType().Name,
                        updated.id,
                        "Update",
                        $"updated mandant to {updated.companyname}"
                    );
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to log mandant update: {ex.Message}");
            }

            return Ok(new { updated.id, updated.Mandant });
        }

        public record LoginRequest(string email, string password);

        [Route("Login")]
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest body)
        {
            try
            {
                var get = await _registerLogic.RegLogin(body.email, body.password);


                if (get != null)
                {

                    if (get.usertype == "Individual User" && get.isdisabled)
                    {
                        return Ok(new
                        {
                            message = "OTP_REQUIRED"
                        });
                    }

                    try
                    {
                        logging.AddLogForRegUser(get.id, "registeration", get.id, "Login", $"{get.email} logged in");
                    }
                    catch (Exception logEx)
                    {
                        Console.WriteLine($"Failed to log user login: {logEx.Message}");
                    }

                    var freight = await freightSettingsLogic.FetchFreightSettings();
                    var token = jwtTokenService.GenerateToken(get.id, get.email, get.companyname, "User");

                    IDictionary<string, object?> res = new ExpandoObject();

                    foreach (var prop in get.GetType().GetProperties())
                    {
                        if (!string.Equals(prop.Name, "password", StringComparison.OrdinalIgnoreCase))
                        {
                            res[prop.Name] = prop.GetValue(get);
                        }
                    }

                    res["generalMargin"] = freight.GeneralMargin;
                    res["customMargin"] = freight.CustomMargin;
                    res["token"] = token;

                    return Ok(res);
                }
                return StatusCode(401, "Invalid credentials");
            }
            catch (Exception ex)
            {
                if (ex.Message == "Invalid credentials" || ex.Message == "User not found" || ex.Message == "Your account is disabled")
                    return StatusCode(401, ex.Message);

                return StatusCode(500, "Login failed");
            }
        }

        public record VerifyOTPRequest(string email, string otp);
        [Route("VerifyOTP")]
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyOTP([FromBody] VerifyOTPRequest body)
        {
            try
            {
                await using var context = new DBContext(DBContext.ops.dboptions);
                var normalizedEmail = body.email.Trim().ToLowerInvariant();
                registeration user = await context.reg.FirstOrDefaultAsync(r => r.email == normalizedEmail);
                if (user == null)
                {
                    return StatusCode(401, "User not found");
                }

                var get = await _registerLogic.VerifyOtp(user.id, body.otp);
                if (!get)
                {
                    return StatusCode(401, "Invalid OTP");
                }

                var freight = await freightSettingsLogic.FetchFreightSettings();
                var token = jwtTokenService.GenerateToken(user.id, user.email, user.companyname, "User");
                IDictionary<string, object?> res = new ExpandoObject();
                foreach (var prop in user.GetType().GetProperties())
                {
                    if (!string.Equals(prop.Name, "password", StringComparison.OrdinalIgnoreCase))
                    {
                        res[prop.Name] = prop.GetValue(user);
                    }
                }
                res["generalMargin"] = freight.GeneralMargin;
                res["customMargin"] = freight.CustomMargin;
                res["token"] = token;
                return Ok(res);
            }
            catch (Exception ex)
            {
                if (ex.Message == "Invalid OTP" || ex.Message == "User not found")
                    return StatusCode(401, ex.Message);
                return StatusCode(500, "OTP verification failed");
            }
        }

        public record ResendOTPRequest
        {
            public string email { get; init; }
        }
        [Route("ResendOTP")]
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ResendOTP([FromBody] ResendOTPRequest req)
        {
            try
            {
                await using var context = new DBContext(DBContext.ops.dboptions);
                var normalizedEmail = req.email.Trim().ToLowerInvariant();
                registeration user = await context.reg.FirstOrDefaultAsync(r => r.email == normalizedEmail);
                if (user == null)
                {
                    return StatusCode(401, "User not found");
                }

                var result = await _registerLogic.ResendOtp(user.id);
                if (!result)
                {
                    return StatusCode(401, "Invalid credentials or user not eligible for OTP");
                }
                return Ok(new { message = "OTP resent successfully" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                if (ex.Message == "Invalid credentials" || ex.Message == "User not found" || ex.Message == "Your account is disabled")
                    return StatusCode(401, ex.Message);
                return StatusCode(500, "Failed to resend OTP");
            }
        }

        [Route("Logout")]
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var userId = ResolveUserId();
                if (!userId.HasValue)
                {
                    return Unauthorized("User ID not found in token.");
                }

                await using var context = new DBContext(DBContext.ops.dboptions);
                var user = await context.reg.FindAsync(userId.Value);
                if (user != null)
                {
                    try
                    {
                        logging.AddLogForRegUser(userId.Value, "registeration", userId.Value, "Logout", $"{user.email} logged out");
                    }
                    catch (Exception logEx)
                    {
                        Console.WriteLine($"Failed to log user logout: {logEx.Message}");
                    }
                }

                return Ok(new { message = "Logged out successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Logout failed");
            }
        }

        public class EmailRequest
        {
            public string email { get; set; } = string.Empty;
            public string[] to { get; set; } = Array.Empty<string>();
            public string subject { get; set; } = string.Empty;
            public string value { get; set; } = string.Empty;
            public string id { get; set; } = string.Empty;
        }

        [Route("SendMail")]
        [HttpPost]
        public async Task<IActionResult> SendEmail([FromBody] EmailRequest request)
        {
            try
            {
                var userId = ResolveUserId();
                if (!userId.HasValue)
                    return StatusCode(401, new { message = "Forbidden", success = false });

                var result = await _regLogic.SendEmail(request.email, request.to, request.subject, request.value, request.id, userId.Value);

                // Check if the user is a regular user (exists in reg table) or admin
                try
                {
                    await using var context = new DBContext(DBContext.ops.dboptions);
                    var isRegularUser = await context.reg.AnyAsync(r => r.id == userId.Value);

                    if (isRegularUser)
                    {
                        var regUser = await context.reg.FindAsync(userId.Value);
                        string userEmail = regUser?.email ?? $"user {userId.Value}";
                        logging.AddLogForRegUser(
                            userId.Value,
                            "EmailLog",
                            (int)result.Id,
                            "Send Email",
                            $"{userEmail} sent email to {string.Join(", ", request.to)} with subject '{request.subject}' under template '{request.email}'"
                        );
                    }
                    else
                    {
                        // Log as admin activity
                        logging.AddLog(
                            userId.Value,
                            "EmailLog",
                            (int)result.Id,
                            "Send Email",
                            $"Sent email to {string.Join(", ", request.to)} with subject '{request.subject}' under template '{request.email}'"
                        );
                    }
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"Failed to log email send: {logEx.Message}");
                }

                return Ok(new { message = "Email sent", success = true, emailId = result.Id });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to send email: {ex.Message}");
                return StatusCode(500, new { message = "Email sending failed", success = false, error = ex.Message });
            }
        }


        [HttpPost("SendBulkMail")]
        [Authorize]
        public async Task<IActionResult> SendBulkMails(CancellationToken ct, [FromBody] EmailRequest request)
        {

            var role = ResolveUserRole();
            if (role != "Admin")
                return StatusCode(403, new { message = "Forbidden: Only Admins can send bulk emails", success = false });

            var userId = ResolveUserId();
            if (userId == null)
                return StatusCode(401, new { message = "Unauthorized: User ID not found in token", success = false });

            try
            {
                try
                {
                    logging.AddLog(
                        userId.Value,
                        "EmailLog",
                        0,
                        "Send Email",
                        $"Sent email to {string.Join(", ", request.to)} with subject '{request.subject}' under template '{request.email}'"
                    );
                }
                catch
                {
                    Console.WriteLine($"Failed to log to db");
                }

                var obj = await _regLogic.SendBulkEmail(request.to, request.value, request.subject, ct, request.email, "0", userId.Value);

                return Ok(new { total = obj.total, sentCount = obj.sent.Count, failedCount = obj.failed.Count, obj.sent, obj.failed });

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to send bulk email: {ex.Message}");
                return StatusCode(500, new { message = "Bulk email sending failed", success = false, error = ex.Message });
            }
        }



        [HttpGet("VerifyVat")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyVat(string vat)
        {
            if (string.IsNullOrWhiteSpace(vat))
                return BadRequest("VAT is required");

            var request = new HttpRequestMessage(HttpMethod.Post, "https://vatapp.net/api/vat-ccf7f2e0");
            request.Headers.Add("Accept", "application/json");
            request.Headers.UserAgent.ParseAdd("Mozilla/5.0");

            var json = JsonSerializer.Serialize(new { data = vat });
            request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            var raw = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                return StatusCode((int)response.StatusCode, raw);

            try
            {
                using var firstDoc = JsonDocument.Parse(raw);

                if (firstDoc.RootElement.TryGetProperty("progress", out _))
                {
                    var endOfFirstObject = FindEndOfFirstJsonObject(raw);
                    if (endOfFirstObject >= 0 && endOfFirstObject + 1 < raw.Length)
                    {
                        raw = raw.Substring(endOfFirstObject + 1).Trim();
                    }
                }

                using var finalDoc = JsonDocument.Parse(raw);
                if (finalDoc.RootElement.TryGetProperty("error", out var errorProp) && errorProp.GetInt32() != 0)
                {
                    return BadRequest("VAT number format is not valid.");
                }
                return Ok(finalDoc.RootElement.Clone());
            }
            catch
            {
                try
                {
                    var endOfFirstObject = FindEndOfFirstJsonObject(raw);
                    if (endOfFirstObject >= 0 && endOfFirstObject + 1 < raw.Length)
                    {
                        raw = raw.Substring(endOfFirstObject + 1).Trim();
                    }

                    using var finalDoc = JsonDocument.Parse(raw);
                    if (finalDoc.RootElement.TryGetProperty("error", out var errorProp) && errorProp.GetInt32() != 0)
                    {
                        return BadRequest("VAT number format is not valid.");

                    }
                    return Ok(finalDoc.RootElement.Clone());
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new
                    {
                        error = "Invalid JSON from VAT API",
                        exceptionMessage = ex.Message,
                        raw
                    });
                }
            }
        }

        private static int FindEndOfFirstJsonObject(string input)
        {
            int depth = 0;
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];

                if (escaped)
                {
                    escaped = false;
                    continue;
                }

                if (c == '\\' && inString)
                {
                    escaped = true;
                    continue;
                }

                if (c == '"')
                {
                    inString = !inString;
                    continue;
                }

                if (inString)
                    continue;

                if (c == '{')
                    depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0)
                        return i;
                }
            }

            return -1;
        }

    }
}
