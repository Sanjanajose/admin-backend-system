using COMCOWEBSHOP.Services;
using DAL.DataContext;
using DAL.Entities;
using DAL.Interfaces;
using LOGIC.SettingsLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace COMCOWEBSHOP.Controllers
{

    public class CreateOrderDto
    {
        public string OrderId { get; set; } = string.Empty;
        //public List<OrderItemDto> OrderItems { get; set; }
        public string OrderItems { get; set; } = string.Empty;
        public string DeliveryAddress { get; set; } = string.Empty;
        public string DetailedShipping { get; set; } = string.Empty;
        public IFormFile? File { get; set; }
        public string? CustomerOrderNo { get; set; }
        public string? Vat { get; set; }
        // Optional UI language ("de", "en", etc.) to influence email language
        public string? Language { get; set; }
        public string? PaymentIntentId { get; set; }
        public decimal? Amount { get; set; }
        public string? Currency { get; set; }
    }

    public class RfqRequestDto
    {
        public string ArticleNumber { get; set; } = string.Empty;
        public string ArticleName { get; set; } = string.Empty;
        public decimal DesiredQuantity { get; set; }
        public string Uom { get; set; } = "kg";
        public string? Comment { get; set; }
        public string? Language { get; set; }
    }

    public class GetInContactDto
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Language { get; set; }
        public string? PageUrl { get; set; }
    }


    [Route("api/[controller]")]
    [ApiController]
    public class Orders : AppControllerBase
    {
        private readonly OrdersLogic ordersLogic;
        private readonly IBackgroundTaskQueue taskQueue;
        private readonly DBContext _dBContext;
        private readonly IPaymentDeliveryTermsService _paymentDeliveryTermsService;
        private readonly IConfiguration _configuration;
        private readonly LoggingLogic logging;

        public Orders(OrdersLogic _ordersLogic, IBackgroundTaskQueue _taskQueue, DBContext dBContext, IPaymentDeliveryTermsService paymentDeliveryTermsService, IConfiguration configuration, LoggingLogic _logging)
        {
            ordersLogic = _ordersLogic;
            taskQueue = _taskQueue;
            _dBContext = dBContext;
            _paymentDeliveryTermsService = paymentDeliveryTermsService;
            _configuration = configuration;
            logging = _logging;
        }

        //Draft Process
        [Route("GetAllDrafts")]
        [HttpGet]
        public async Task<List<draft>> GetDraft()
        {
            var userId = ResolveUserId();
            if (userId.HasValue)
            {
                draftsLogic obj = new draftsLogic();
                var list = await obj.GetAll(userId.Value);

                return list;
            }
            return new List<draft>(); // Return an empty list if user_id is not valid

        }
        [Route("SaveDrafts")]
        [HttpPost]
        public async Task<IActionResult> SaveDraft(draft obj1)
        {
            var userId = ResolveUserId();
            if (userId.HasValue)
            {
                // Get user's firmanumber to fetch payment and delivery terms for PDFs from ANP_PL_CUSTOMERS
                var reg = await _dBContext.reg.FindAsync(userId.Value);
                var user = await _dBContext.Companies.FindAsync(reg?.CompanyId);
                if (user != null && !string.IsNullOrWhiteSpace(user.firmanumber))
                {
                    // Get payment term and combined delivery terms from ANP_PL_CUSTOMERS for PDFs
                    var (paymentTerms, deliveryTerms, _) = await _paymentDeliveryTermsService
                        .GetTermsForPdfAsync(user.firmanumber, user.Mandant, ResolveAppLanguage());

                    // Get codes from FIRMA (for storage/reference) - may be NULL if not in FIRMA
                    var (paymentCode, deliveryCode) = await _paymentDeliveryTermsService
                        .GetFirmaDefaultsAsync(user.firmanumber);


                    // Set terms on draft
                    obj1.PaymentTermsCode = paymentCode;
                    obj1.DeliveryTermsCode = deliveryCode;
                    obj1.PaymentTerms = paymentTerms;
                    obj1.DeliveryTerms = deliveryTerms;
                }
                else
                {
                    Console.WriteLine($"[SaveDraft] User not found or firmanumber is empty for userId: {userId.Value}");
                }

                draftsLogic obj = new draftsLogic();
                var get = obj.CreateNew(obj1, userId.Value);

                if (!string.IsNullOrEmpty(get) && get != "false")
                {
                    try
                    {
                        bool isUpdate = obj1.id > 0;
                        int draftId = isUpdate ? obj1.id : (int.TryParse(get, out int parsedId) ? parsedId : 0);
                        string userEmail = reg?.email ?? $"user {userId.Value}";
                        logging.AddLogForRegUser(userId.Value, "draft", draftId, (isUpdate ? "Update" : "Create"), $"{userEmail} saved draft {get}");
                    }
                    catch (Exception logEx)
                    {
                        Console.WriteLine($"Failed to log draft save: {logEx.Message}");
                    }
                }

                return Ok(get);
            }
            return BadRequest("Not authorized");
        }

        [Route("DeleteDraft")]
        [HttpGet]
        public async Task<string> DeleteDrafts(string id)
        {
            var userId = ResolveUserId();
            draftsLogic obj = new draftsLogic();
            var get = obj.Delete(id);

            if (userId.HasValue && !string.IsNullOrEmpty(get) && (get.ToLower().Contains("success") || get.ToLower() == "true"))
            {
                try
                {
                    var user = await _dBContext.reg.FindAsync(userId.Value);
                    string userEmail = user?.email ?? $"user {userId.Value}";
                    int draftId = int.TryParse(id, out int parsedId) ? parsedId : 0;
                    logging.AddLogForRegUser(userId.Value, "draft", draftId, "Delete", $"{userEmail} deleted draft {id}");
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"Failed to log draft deletion: {logEx.Message}");
                }
            }

            return get;
        }
        [Route("GetByIdDraft")]
        [HttpGet]
        public async Task<IActionResult> GetByIdDrafts(string id)
        {
            draftsLogic obj = new draftsLogic();
            var get = obj.getbyid(id);

            // Always fetch payment and delivery terms from ANP_PL_CUSTOMERS for PDFs (to ensure latest values)
            if (get != null)
            {
                var reg = await _dBContext.reg.FindAsync(get.registerationId);
                var user = await _dBContext.Companies.FindAsync(reg?.CompanyId);
                if (user != null && !string.IsNullOrWhiteSpace(user.firmanumber))
                {
                    // Always use GetTermsForPdfAsync to get latest terms from ANP_PL_CUSTOMERS for PDFs
                    var (paymentTerm, combinedDeliveryTerms, _) = await _paymentDeliveryTermsService
                        .GetTermsForPdfAsync(user.firmanumber, user.Mandant, ResolveAppLanguage());

                    // Update the draft object with terms for PDFs (always use latest from ANP_PL_CUSTOMERS)
                    get.PaymentTerms = paymentTerm;
                    get.DeliveryTerms = combinedDeliveryTerms;

                    // Also get codes if missing (from FIRMA for reference)
                    if (string.IsNullOrWhiteSpace(get.PaymentTermsCode) || string.IsNullOrWhiteSpace(get.DeliveryTermsCode))
                    {
                        var (paymentCode, deliveryCode) = await _paymentDeliveryTermsService
                            .GetFirmaDefaultsAsync(user.firmanumber);
                        if (string.IsNullOrWhiteSpace(get.PaymentTermsCode))
                            get.PaymentTermsCode = paymentCode;
                        if (string.IsNullOrWhiteSpace(get.DeliveryTermsCode))
                            get.DeliveryTermsCode = deliveryCode;
                    }
                }
            }

            return Ok(get);
        }

        //DraftList Process
        [Route("GetAllDraftLists")]
        [HttpGet]
        public async Task<List<draftlist>> GetDrafListt(string id)
        {
            draftlistLogic obj = new draftlistLogic();
            var list = await obj.GetAll(id);

            return list;

        }
        [Route("SaveDraftLists")]
        [HttpPost]
        [Authorize]
        public async Task<bool> SaveDraftLists([FromBody] List<draftlist> draftLists)
        {
            var userId = ResolveUserId();
            if (!userId.HasValue)
                return false;

            draftlistLogic obj = new draftlistLogic();
            var user = await _dBContext.reg.FindAsync(userId.Value);
            string userEmail = user?.email ?? $"user {userId.Value}";

            // Process all items in the array
            foreach (var draft in draftLists)
            {
                bool isUpdate = draft.id > 0;
                var result = await obj.CreateNew(draft);

                if (result)
                {
                    try
                    {
                        int draftListId = isUpdate ? draft.id : 0;
                        string action = isUpdate ? "Update" : "Create";
                        string articleInfo = !string.IsNullOrEmpty(draft.articlenumber) ? draft.articlenumber : "item";
                        logging.AddLogForRegUser(userId.Value, "draftlist", draftListId, action, $"{userEmail} added {articleInfo} to draft");
                    }
                    catch (Exception logEx)
                    {
                        Console.WriteLine($"Failed to log cart item add: {logEx.Message}");
                    }
                }
            }

            return true; // Or return some aggregate status
        }
        [Route("DeleteDraftList")]
        [HttpGet]
        [Authorize]
        public async Task<string> DeleteDraftsList(string id)
        {
            var userId = ResolveUserId();
            draftlistLogic obj = new draftlistLogic();
            var get = obj.Delete(id);

            if (userId.HasValue && !string.IsNullOrEmpty(get) && (get.ToLower().Contains("success") || get.ToLower() == "true"))
            {
                try
                {
                    var user = await _dBContext.reg.FindAsync(userId.Value);
                    string userEmail = user?.email ?? $"user {userId.Value}";
                    int draftListId = int.TryParse(id, out int parsedId) ? parsedId : 0;
                    logging.AddLogForRegUser(userId.Value, "draftlist", draftListId, "Delete", $"{userEmail} removed item from cart");
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"Failed to log cart item removal: {logEx.Message}");
                }
            }

            return get;
        }
        [Route("GetByIdDraftList")]
        [HttpGet]
        public IActionResult GetByIdDraftsList(string id)
        {

            draftlistLogic obj = new draftlistLogic();
            var get = obj.getbyid(id);
            return Ok(get);


        }


        [Route("CreateOrder")]
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateOrder([FromForm] CreateOrderDto body)
        {
            PaymentRequests? payment = null;

            var userId = ResolveUserId();
            if (!userId.HasValue)
                return BadRequest("Not authorized");

            registeration? _user = await _dBContext.reg
                .Include(r => r.Company)
                .FirstOrDefaultAsync(r => r.id == userId.Value);

            

            if (_user != null && (_user.email == "jimmy_jra@hotmail.com" || _user.email == "ecom@comco-epp.com" || _user.email == "jimmy.jradeh@comco-nylon.com"))
            {

                string orderCode = _user.usertype == "Company User" ? "ORDER_B2B TEST" : "ORDER_B2C TEST";

                await ordersLogic.SendOrderEmail(userId.Value, "Files\\Orders\\Order_01717e33-28c5-4811-8e44-43039b665022_10-6-2025.pdf", orderCode, null, _user.CompanyId != null ? _user.Company?.Language : _user.Language);

                return Ok(new
                {
                    message = $"Placing order is disabled for {_user.email} to prevent potential loops during testing."
                });
            }

            if (_user != null && _user.usertype != "Company User")
            {
                if (body.PaymentIntentId == null || body.Currency == null || body.Amount == null)
                {
                    return BadRequest("Not authorized");
                }

                payment = await _dBContext.PaymentRequests
                                .FirstOrDefaultAsync(p =>
                                    p.PaymentIntentId == body.PaymentIntentId &&
                                    p.registerationId == userId.Value &&
                                    p.Amount == body.Amount &&
                                    p.Currency == body.Currency &&
                                    p.IsPaid == false);

                if (payment == null)
                {
                    return BadRequest("Payment not found");
                }
            }

            int userIDInt = userId.Value;
            string? originalFileName = null;
            string? savedFilePath = null;
            List<OrderItemDto>? orderItems = !string.IsNullOrWhiteSpace(body.OrderItems)
                ? JsonSerializer.Deserialize<List<OrderItemDto>>(body.OrderItems)
                : new List<OrderItemDto>();

            Dictionary<string, decimal> detailedShipping =
                !string.IsNullOrWhiteSpace(body.DetailedShipping)
                    ? JsonSerializer.Deserialize<Dictionary<string, decimal>>(body.DetailedShipping) ?? new Dictionary<string, decimal>()
                    : new Dictionary<string, decimal>();

            if (orderItems == null || orderItems.Count == 0)
                return BadRequest("OrderItems cannot be empty.");

            if (body.File != null && body.File.Length > 0)
            {
                var ext = Path.GetExtension(body.File.FileName).ToLowerInvariant();
                if (ext != ".pdf")
                    return BadRequest("Only PDF files are allowed.");

                originalFileName = Path.GetFileName(body.File.FileName);
                foreach (var c in Path.GetInvalidFileNameChars())
                    originalFileName = originalFileName.Replace(c, '_');

                var uploadsFolder = Path.Combine("Files", "Orders");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                savedFilePath = Path.Combine(uploadsFolder, originalFileName);

                using (var stream = body.File.OpenReadStream())
                {
                    var header = new byte[4];
                    int got = await stream.ReadAsync(header, 0, header.Length);
                    var headerStr = System.Text.Encoding.ASCII.GetString(header, 0, got);
                    if (!headerStr.StartsWith("%PDF"))
                        return BadRequest("Invalid PDF file.");

                    stream.Position = 0;
                    using (var fs = new FileStream(savedFilePath, FileMode.Create))
                    {
                        await stream.CopyToAsync(fs);
                    }
                }
            }

            // Get user's firmanumber to fetch payment and delivery terms for PDFs from ANP_PL_CUSTOMERS
            var reg = await _dBContext.reg.FindAsync(userIDInt);
            var user = await _dBContext.Companies.FindAsync(reg?.CompanyId);
            string? paymentTermsCode = null;
            string? deliveryTermsCode = null;
            string? paymentTerms = null;
            string? deliveryTerms = null;

            if (user != null && !string.IsNullOrWhiteSpace(user.firmanumber))
            {
                // Get payment term and combined delivery terms from ANP_PL_CUSTOMERS for PDFs
                // Format: Combined delivery terms = "(DELIVERY_TERM) EXTRA_DELIVERY_TERM" (e.g., "(FCA) ab Werk Fachbach,verpackt")
                (paymentTerms, deliveryTerms, _) = await _paymentDeliveryTermsService
                    .GetTermsForPdfAsync(user.firmanumber, user.Mandant, ResolveAppLanguage());

                // Get codes from FIRMA (for storage/reference)
                (paymentTermsCode, deliveryTermsCode) = await _paymentDeliveryTermsService
                    .GetFirmaDefaultsAsync(user.firmanumber);
            }

            // Pass CustomerOrderNo and payment/delivery terms to the logic layer
            var get = await ordersLogic.CreateNewOrder(
                orderItems,
                body.DeliveryAddress,
                userIDInt,
                body.OrderId,
                savedFilePath ?? "",
                detailedShipping,
                body.CustomerOrderNo,
                paymentTermsCode,
                deliveryTermsCode,
                paymentTerms,
                deliveryTerms,
                body.Vat
            );

            if (get != null && get.id > 0)
            {
                try
                {
                    string userEmail = reg?.email ?? $"user {userIDInt}";
                    logging.AddLogForRegUser(userIDInt, "Orders", get.id, "Create", $"{userEmail} created order {get.orderId}");
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"Failed to log order creation: {logEx.Message}");
                }
            }

            // Only queue email if PDF file was uploaded
            if (!string.IsNullOrWhiteSpace(savedFilePath))
            {
                // Determine sender email based on user's mandant (backend logic, no frontend dependency)
                // GER -> info@comco-nylon.com
                // ZA (or other) -> info@comco-epp.com
                string? fromEmail = null; // Will be determined in SendOrderEmail based on mandant
                string? userLang = _user?.CompanyId == null ? _user?.Language : _user.Company?.Language;

                Console.WriteLine($"[CreateOrder] Queuing email for orderId: {get?.orderId}, filePath: {savedFilePath} (sender email will be determined from user mandant)");
                taskQueue.QueueBackgroundWorkItem(async token =>
                {
                    try
                    {
                        Console.WriteLine($"[CreateOrder] Background task started for orderId: {get?.orderId}");
                        if (get != null)
                        {
                            await ordersLogic.SendOrderEmail(userIDInt, savedFilePath, get.orderId, fromEmail, userLang);
                            Console.WriteLine($"[CreateOrder] Background task completed successfully for orderId: {get.orderId}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[CreateOrder] ❌ Failed to send order email for orderId: {get?.orderId}, Error: {ex.Message}");
                        Console.WriteLine($"[CreateOrder] StackTrace: {ex.StackTrace}");
                    }
                });
                Console.WriteLine($"[CreateOrder] Email queued successfully for orderId: {get?.orderId}");
            }
            else
            {
                Console.WriteLine($"[CreateOrder] WARNING: No PDF file uploaded for orderId: {get?.orderId}, email not sent");
            }

            if (payment != null)
            {
                payment.IsPaid = true;
                await _dBContext.SaveChangesAsync();
            }

            return Ok(get);
        }


        [Route("GetOrders")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetOrders()
        {
            var userId = ResolveUserId();
            if (userId.HasValue)
            {
                var get = await ordersLogic.GetRegOrders(userId.Value);

                // Always fetch payment and delivery terms from ANP_PL_CUSTOMERS for PDFs (to ensure latest values)
                var reg = await _dBContext.reg.FindAsync(userId.Value);
                var user = await _dBContext.Companies.FindAsync(reg?.CompanyId);
                if (user != null && !string.IsNullOrWhiteSpace(user.firmanumber))
                {
                    var (paymentTerm, combinedDeliveryTerms, _) = await _paymentDeliveryTermsService
                        .GetTermsForPdfAsync(user.firmanumber, user.Mandant, ResolveAppLanguage());

                    // Update all orders with latest terms from ANP_PL_CUSTOMERS for PDFs
                    foreach (var order in get)
                    {
                        order.PaymentTerms = paymentTerm;
                        order.DeliveryTerms = combinedDeliveryTerms;
                    }
                }

                return Ok(get);
            }
            return BadRequest("Not authorized");
        }

        [Route("Rfq")]
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Rfq([FromBody] RfqRequestDto request)
        {
            var userId = ResolveUserId();
            if (!userId.HasValue)
                return BadRequest("Not authorized");

            if (string.IsNullOrWhiteSpace(request.ArticleNumber))
                return BadRequest("Article number is required");

            if (request.DesiredQuantity <= 0)
                return BadRequest("Desired quantity must be greater than 0");

            try
            {
                // Fetch article details (dimensions, geometry, and full description) from external database
                // Use translation table ARTIKELLNG like GetAllArticles does
                string? length = null, width = null, thickness = null, geometry = null, fullDescription = null;
                try
                {
                    string connectionString = _configuration.GetConnectionString("ExternalDb");
                    if (!string.IsNullOrWhiteSpace(connectionString))
                    {
                        using var connection = new SqlConnection(connectionString);
                        await connection.OpenAsync();

                        // Determine language code for translation (default to 'DE' if not specified)
                        string languageCode = !string.IsNullOrWhiteSpace(request.Language)
                            ? request.Language.ToUpper()
                            : "DE";

                        string query = @"
                            SELECT TOP 1 
                                A.ANP_LAENGE as Length,
                                A.ANP_BREITE as Width,
                                A.ANP_DICKE as Thickness,
                                -- Use translation from ARTIKELLNG if available, otherwise use original
                                COALESCE(L.NAME, A.NAME) as Name,
                                COALESCE(L.TEXT, A.TEXT) as Text
                            FROM ARTIKEL A
                            LEFT JOIN ARTIKELLNG L ON A.ARTIKEL = L.ARTIKEL 
                                AND L.SPRACHE = @Language
                            WHERE A.ARTIKEL = @ArticleNumber";

                        using var command = new SqlCommand(query, connection);
                        command.Parameters.AddWithValue("@ArticleNumber", request.ArticleNumber);
                        command.Parameters.AddWithValue("@Language", languageCode);

                        using var reader = await command.ExecuteReaderAsync();
                        if (await reader.ReadAsync())
                        {
                            length = reader["Length"] != DBNull.Value ? reader["Length"].ToString() : null;
                            width = reader["Width"] != DBNull.Value ? reader["Width"].ToString() : null;
                            thickness = reader["Thickness"] != DBNull.Value ? reader["Thickness"].ToString() : null;

                            // Get full description from TEXT field (translated if available) or NAME field
                            string? name = reader["Name"] != DBNull.Value ? reader["Name"].ToString() : null;
                            string? text = reader["Text"] != DBNull.Value ? reader["Text"].ToString() : null;

                            // Use TEXT field as primary source (has full description like "Plate made of COMCO-POM C natural...")
                            // If TEXT is available, use it; otherwise combine NAME and TEXT, or use NAME alone
                            if (!string.IsNullOrWhiteSpace(text))
                            {
                                // TEXT field has the full description - remove all line breaks and extra whitespace to keep on one line
                                fullDescription = System.Text.RegularExpressions.Regex.Replace(text.Trim(), @"\s+", " ").Trim();
                            }
                            else if (!string.IsNullOrWhiteSpace(name))
                            {
                                // Only NAME available - remove all line breaks and extra whitespace
                                fullDescription = System.Text.RegularExpressions.Regex.Replace(name.Trim(), @"\s+", " ").Trim();
                            }
                            else
                            {
                                // Neither available, use fallback
                                fullDescription = request.ArticleName;
                            }

                            Console.WriteLine($"[Rfq] Article {request.ArticleNumber} (Language: {languageCode}) - NAME: '{name ?? "NULL"}', TEXT: '{text ?? "NULL"}', FullDescription: '{fullDescription}'");

                            // Determine geometry from NAME or TEXT field
                            string combined = $"{name} {text}".ToUpperInvariant();
                            if (combined.Contains("PLATTE") || combined.Contains("PLATE"))
                                geometry = "Plate";
                            else if (combined.Contains("STAB") || combined.Contains("ROD"))
                                geometry = "Rod";
                        }
                        else
                        {
                            // Article not found in database, use articleName from request
                            fullDescription = request.ArticleName;
                            Console.WriteLine($"[Rfq] Article {request.ArticleNumber} not found in database, using fallback: '{fullDescription}'");
                        }
                    }
                    else
                    {
                        // No connection string, use articleName from request
                        fullDescription = request.ArticleName;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Rfq] Warning: Could not fetch article details: {ex.Message}");
                    Console.WriteLine($"[Rfq] StackTrace: {ex.StackTrace}");
                    // Continue without article details - use articleName from request as fallback
                    fullDescription = request.ArticleName;
                }

                bool sent = await ordersLogic.SendRfqEmail(
                    userId.Value,
                    request.ArticleNumber,
                    fullDescription ?? request.ArticleName,
                    request.DesiredQuantity,
                    request.Uom ?? "kg",
                    request.Comment,
                    request.Language,
                    length,
                    width,
                    thickness,
                    geometry
                );

                if (sent)
                {
                    try
                    {
                        var user = await _dBContext.reg.FindAsync(userId.Value);
                        string userEmail = user?.email ?? $"user {userId.Value}";
                        logging.AddLogForRegUser(userId.Value, "Rfq", 0, "Create", $"{userEmail} sent RFQ request for article {request.ArticleNumber}");
                    }
                    catch (Exception logEx)
                    {
                        Console.WriteLine($"Failed to log RFQ request: {logEx.Message}");
                    }
                }

                if (sent)
                    return Ok(new { success = true, message = "RFQ request sent successfully" });
                else
                    return StatusCode(500, new { success = false, message = "Failed to send RFQ email" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Rfq] Error: {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [Route("GetInContact")]
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> GetInContact([FromBody] GetInContactDto request)
        {
            var userId = ResolveUserId();
            if (!userId.HasValue)
                return BadRequest("Not authorized");

            if (string.IsNullOrWhiteSpace(request.Email))
                return BadRequest("Email is required");

            try
            {
                bool sent = await ordersLogic.SendContactEmail(
                    userId.Value,
                    request.Name,
                    request.Email,
                    request.Description,
                    request.Language,
                    request.PageUrl
                );

                if (sent)
                {
                    try
                    {
                        var user = await _dBContext.reg.FindAsync(userId.Value);
                        string userEmail = user?.email ?? $"user {userId.Value}";
                        logging.AddLogForRegUser(userId.Value, "Contact", 0, "Create", $"{userEmail} sent contact request from {request.Email}");
                    }
                    catch (Exception logEx)
                    {
                        Console.WriteLine($"Failed to log contact request: {logEx.Message}");
                    }
                }

                if (sent)
                    return Ok(new { success = true, message = "Contact request sent successfully" });
                else
                    return StatusCode(500, new { success = false, message = "Failed to send contact email" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetInContact] Error: {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [Route("UpdateStatus")]
        [HttpPut]
        [Authorize]
        public async Task<IActionResult> UpdateStatus([FromQuery] int orderId, [FromQuery] string status)
        {
            Console.WriteLine($"UpdateStatus called with orderId: {orderId}, status: {status}");
            if (orderId <= 0 || string.IsNullOrWhiteSpace(status))
                return BadRequest("Invalid input");

            if (status != "Pending" && status != "Confirmed")
                return BadRequest("Invalid status");

            var updated = await ordersLogic.UpdateOrderStatus(orderId, status);

            if (!updated)
                return NotFound("Order not found");

            var userId = ResolveUserId();
            if (userId.HasValue)
            {
                try
                {
                    var user = await _dBContext.reg.FindAsync(userId.Value);
                    string userEmail = user?.email ?? $"user {userId.Value}";
                    logging.AddLogForRegUser(userId.Value, "Orders", orderId, "Update", $"{userEmail} updated order status to {status}");
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"Failed to log order status update: {logEx.Message}");
                }
            }

            return Ok(new { message = "Status updated", orderId, status });
        }


        [Route("GetAllOrders")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAllOrders()
        {
            var userId = ResolveUserId();
            if (userId.HasValue)
            {
                var get = await ordersLogic.GetAllOrders();

                // Always fetch payment and delivery terms from ANP_PL_CUSTOMERS for PDFs (to ensure latest values)
                foreach (var order in get)
                {
                    if (order.Registeration != null && !string.IsNullOrWhiteSpace(order.Registeration.firmanumber))
                    {
                        var user = await _dBContext.Companies.FindAsync(order.Registeration.CompanyId);
                        var (paymentTerm, combinedDeliveryTerms, _) = await _paymentDeliveryTermsService
                            .GetTermsForPdfAsync(user?.firmanumber, user?.Mandant, ResolveAppLanguage());

                        // Update order with latest terms from ANP_PL_CUSTOMERS for PDFs
                        order.PaymentTerms = paymentTerm;
                        order.DeliveryTerms = combinedDeliveryTerms;
                    }
                }

                return Ok(get);
            }
            return BadRequest("Not authorized");
        }

        [Route("GetOrderItems/{orderId}")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetOrderItems(int orderId)
        {
            var userId = ResolveUserId();
            if (userId.HasValue)
            {
                var get = await ordersLogic.GetOrderItems(orderId);
                return Ok(get);
            }
            return BadRequest("Not authorized");
        }

        [Route("DownloadFile")]
        [HttpGet]
        [Authorize]
        public IActionResult DownloadFile(string path)
        {
            var userId = ResolveUserId();
            if (userId.HasValue)
            {
                if (!System.IO.File.Exists(path))
                    return NotFound("File not found.");

                var memory = new MemoryStream();
                using (var stream = new FileStream(path, FileMode.Open))
                {
                    stream.CopyTo(memory);
                }

                memory.Position = 0;
                return File(memory, "application/pdf", Path.GetFileName(path));
            }
            return BadRequest("Not authorized");
        }


        [Route("GetAvailableOrderId")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAvailableOrderId()
        {
            var userId = ResolveUserId();
            if (userId.HasValue)
            {
                string get = await ordersLogic.GetAvailableId();
                return Ok(new
                {
                    orderId = get
                });
            }
            return BadRequest("Not authorized");
        }

        [Route("GetTermsForPdf")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetTermsForPdf()
        {
            var userId = ResolveUserId();
            if (!userId.HasValue)
                return BadRequest("Not authorized");

            // Get user's firmanumber to fetch payment and delivery terms for PDFs from ANP_PL_CUSTOMERS
            var reg = await _dBContext.reg.FindAsync(userId.Value);
            var user = await _dBContext.Companies.FindAsync(reg?.CompanyId);
            if (user == null || string.IsNullOrWhiteSpace(user.firmanumber))
            {
                return Ok(new
                {
                    paymentTerm = (string?)null,
                    deliveryTerms = (string?)null
                });
            }

            // Get payment term and combined delivery terms from ANP_PL_CUSTOMERS for PDFs
            var (paymentTerm, combinedDeliveryTerms, deliveryTermNote) = await _paymentDeliveryTermsService
                .GetTermsForPdfAsync(user.firmanumber, user.Mandant, ResolveAppLanguage());

            return Ok(new
            {
                paymentTerm = paymentTerm,
                deliveryTerms = combinedDeliveryTerms,
                deliveryTermNote = deliveryTermNote
            });
        }

        [Route("DownloadOrderConfirmation/{orderId:int}")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> DownloadOrderConfirmation(int orderId)
        {
            var userId = ResolveUserId();
            if (!userId.HasValue)
                return BadRequest("Not authorized");

            // Load order
            var order = await ordersLogic.GetOrderById(orderId);

            if (order == null)
                return NotFound("Order not found.");

            if (string.IsNullOrWhiteSpace(order.file))
                return NotFound("No confirmation PDF stored for this order.");

            // Build full server file path
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), order.file);

            if (!System.IO.File.Exists(fullPath))
                return NotFound("PDF file not found on server.");

            // Load PDF bytes
            var bytes = await System.IO.File.ReadAllBytesAsync(fullPath);

            // Generate filename
            var fileName = $"OrderConfirmation_{order.orderId}.pdf";

            return File(bytes, "application/pdf", fileName);
        }

    }
}

