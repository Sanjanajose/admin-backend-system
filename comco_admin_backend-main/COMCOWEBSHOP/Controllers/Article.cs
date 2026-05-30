using COMCOWEBSHOP.Services;
using DAL.DataContext;
using DAL.Entities;
using DAL.Interfaces;
using LOGIC.SettingsLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text.Json;
using System.Xml.Linq;
using static DAL.Models.ArticlesDTO;

namespace COMCOWEBSHOP.Controllers
{

    public class SmartCutErrorResponse
    {
        public string? error { get; set; }
        public string? message { get; set; }
        public string? version { get; set; }
    }
    public class MaterialColorFilter
    {
        public string material { get; set; } = string.Empty;
        public string? color { get; set; } = "*"; // default to wildcard
        public override string ToString()
        {
            return $"{material}:{color}";
        }

    }

    public class SmartcutRequestDto
    {
        public object saw { get; set; }
        public object parts { get; set; }
        public object stock { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    [EnableCors]
    public class Article : AppControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly DBContext _dBContext;
        private readonly HttpClient _httpClient;
        private readonly IServiceProvider _serviceProvider;
        private readonly IOrders _orders;
        private readonly LoggingLogic logging;
        private readonly ArticlesLogic _articlesLogic;

        private readonly string _smartcutApiUrl = "https://api.smartcut.dev/v3/";
        private readonly string _smartcutApiKey = "524284c3-d488-4364-9efa-33a4daf8af3b";


        private string filePath;

        public Article(IConfiguration configuration, DBContext dBContext, IHttpClientFactory httpClientFactory, IServiceProvider serviceProvider, IOrders orders, LoggingLogic logging, ArticlesLogic articlesLogic)
        {
            _configuration = configuration;
            filePath = _configuration["PricatPath"];
            _dBContext = dBContext;
            _httpClient = httpClientFactory.CreateClient();
            _serviceProvider = serviceProvider;
            _orders = orders;
            _articlesLogic = articlesLogic;
            this.logging = logging;
        }

        private string? NormalizeColorName(string? color)
        {
            if (string.IsNullOrWhiteSpace(color))
                return color;

            // Normalize to uppercase and trim
            var normalized = color.Trim().ToUpperInvariant();

            // Normalize color name variations (e.g., "NATUR" and "NATURAL" should be the same)
            var colorNormalization = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "NATURAL", "NATUR" },
                { "NATURE", "NATUR" },
                { "NATURALE", "NATUR" },
            };

            return colorNormalization.ContainsKey(normalized)
                ? colorNormalization[normalized]
                : normalized;
        }



        [Route("GetAllCategories")]
        [HttpGet]
        public async Task<List<Categories>> GetCategories()
        {
            CategoriesLogic cat = new CategoriesLogic();
            var list = await cat.GetAllCategories();

            return list;
        }

        [Route("GetUserPaymentDeliveryTerms")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetUserPaymentDeliveryTerms()
        {
            try
            {
                var userId = ResolveUserId();
                if (!userId.HasValue)
                {
                    return Unauthorized(new { message = "User not authenticated" });
                }

                registeration? user = await _dBContext.reg.FindAsync(userId.Value);
                if (user == null)
                {
                    return NotFound(new { message = "User not found" });
                }

                if (user.usertype != "Company User")
                {
                    return NotFound(new { message = "User is not a company user" });
                }

                Companies? _Company = await _dBContext.Companies.FindAsync(user.CompanyId);
                if (_Company == null)
                {
                    return NotFound(new { message = "Company not found for user" });
                }

                // Get payment and delivery terms if firmanumber exists
                string? paymentTerms = null;
                string? deliveryTerms = null;
                string? deliveryTermNote = null;

                if (!string.IsNullOrWhiteSpace(_Company.firmanumber))
                {
                    // Single source of truth: Pricelist (ANP_PL_CUSTOMERS)
                    var paymentDeliveryTermsService =
                        _serviceProvider.GetRequiredService<IPaymentDeliveryTermsService>();

                    // Get payment term + combined delivery terms + note from Pricelist
                    var (paymentFromPricelist, deliveryFromPricelist, noteFromPricelist) =
                        await paymentDeliveryTermsService.GetTermsForPdfAsync(_Company.firmanumber, _Company.Mandant,
                        ResolveAppLanguage());

                    paymentTerms = paymentFromPricelist;
                    deliveryTerms = deliveryFromPricelist;
                    deliveryTermNote = noteFromPricelist;
                }

                var response = new
                {
                    freeOfShipping = user.FreeOfShipping,
                    paymentTerms = paymentTerms,
                    deliveryTerms = deliveryTerms,
                    deliveryTermNote = deliveryTermNote,
                    mandant = _Company.Mandant,
                    firmanumber = _Company.firmanumber
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetUserPaymentDeliveryTerms] Error: {ex.Message}");
                return StatusCode(500, new { message = "Error fetching payment/delivery terms", error = ex.Message });
            }
        }

        [Route("GetColorsByMaterial")]
        [HttpGet]
        public async Task<IActionResult> GetColorsByMaterial([FromQuery] GetColorsByMaterialRequest request)
        {
            int? userId = ResolveUserId();
            var result = await _articlesLogic.GetColorsByMaterialAsync(request, userId);
            return Ok(result);
        }

        [Route("GetAllArticles")]
        [HttpGet]
        public async Task<IActionResult> GetArticlelist([FromQuery] GetAllArticlesRequest request)
        {
            var result = await _articlesLogic.GetAllArticlesAsync(request, ResolveUserId());
            return Ok(result);
        }


        [Route("VerifyArticles")]
        [HttpGet]
        public async Task<IActionResult> VerifyAllArticles()
        {
            var res = await _articlesLogic.GetMissingInEcomAsync();
            return Ok(res);
        }

        // [Route("GetAllArticlesQuantities")]
        // [HttpGet]
        // public async Task<IActionResult> GetArticleQuantity(string articlenumber)
        // {
        //     // string query = "SELECT sm.artikel, sm.date, sm.qty, sm.movement_type, sm.id, SUM(sm.qty) OVER (ORDER BY sm.id ASC ROWS UNBOUNDED PRECEDING) + bs.base_stock AS stock_after_movement FROM (SELECT ad.artikel, ad.menge AS qty, ad.termin AS date, ad.id, 1 AS sort_order, 'IN' AS movement_type FROM artikeldispo ad WHERE ad.artikel = '" + articlenumber + "' AND ad.mandant = 'ZA' AND ad.art = 'ZB' UNION ALL SELECT ad.artikel, -ad.menge AS qty, ad.termin AS date, ad.id, 2 AS sort_order, 'OUT' AS movement_type FROM artikeldispo ad WHERE ad.artikel = '" + articlenumber + "'  AND ad.mandant = 'ZA' AND ad.art = 'RK') sm CROSS JOIN (SELECT dbo.anp_udf_istbestandMandant('ZA', ' " + articlenumber + "') AS base_stock) bs ORDER BY sm.id ASC;\r\n";

        //     string query = $@"
        //         WITH StockMovements AS (
        //             SELECT
        //                 ad.artikel,
        //                 ad.menge AS qty,
        //                 ad.termin AS date,
        //                 ad.id,
        //                 'IN' AS movement_type
        //             FROM artikeldispo ad
        //             WHERE ad.artikel = '{articlenumber}'
        //                 AND ad.mandant = 'ZA'
        //                 AND ad.art IN ('ZB', 'ZV', 'ZU')

        //             UNION ALL

        //             SELECT
        //                 ad.artikel,
        //                 -ad.menge AS qty,
        //                 ad.termin AS date,
        //                 ad.id,
        //                 'OUT' AS movement_type
        //             FROM artikeldispo ad
        //             WHERE ad.artikel = '{articlenumber}'
        //                 AND ad.mandant = 'ZA'
        //                 AND ad.art IN ('RK', 'RS')
        //         ),

        //         BaseStock AS (
        //             SELECT
        //                 dbo.anp_udf_istbestandMandant('ZA', '{articlenumber}') AS base_stock
        //         ),

        //         RunningStock AS (
        //             SELECT
        //                 sm.artikel,
        //                 sm.date,
        //                 sm.qty,
        //                 sm.movement_type,
        //                 sm.id,
        //                 SUM(sm.qty) OVER (
        //                     ORDER BY sm.date ASC, sm.id ASC
        //                     ROWS UNBOUNDED PRECEDING
        //                 ) + bs.base_stock AS stock_after_movement
        //             FROM StockMovements sm
        //             CROSS JOIN BaseStock bs
        //         )

        //         SELECT
        //             artikel,
        //             date,
        //             qty,
        //             movement_type,
        //             stock_after_movement AS stock
        //         FROM RunningStock
        //         ORDER BY date ASC, id ASC;
        //     ";

        //     var articles = new List<articleqtz>();
        //     string connectionString = _configuration.GetConnectionString("ExternalDb");

        //     using (SqlConnection conn = new SqlConnection(connectionString))
        //     {
        //         using (SqlCommand cmd = new SqlCommand(query, conn))
        //         {
        //             await conn.OpenAsync();

        //             using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
        //             {
        //                 while (await reader.ReadAsync())
        //                 {
        //                     var article = new articleqtz
        //                     {
        //                         artikel = reader["artikel"]?.ToString(),
        //                         date = reader["date"]?.ToString(),
        //                         qty = reader["qty"]?.ToString(),
        //                         movement_type = reader["movement_type"]?.ToString(),
        //                         stock = reader["stock"]?.ToString(),
        //                     };

        //                     articles.Add(article);
        //                 }
        //             }
        //         }
        //     }

        //     return Ok(articles);
        // }

        private async Task<string> MapOLwithPAC(string artikel)
        {
            if (string.IsNullOrWhiteSpace(artikel))
                return artikel;

            const string mapToken = "PAC6-OL-SCHWARZ";
            var connectionString = _configuration.GetConnectionString("ExternalDb");

            await using var conn = new SqlConnection(connectionString);
            await conn.OpenAsync();

            const string artikelQuery = @"
                SELECT [NAME], [ANP_LAENGE], [ANP_BREITE], [ANP_DICKE]
                FROM [ARTIKEL]
                WHERE [ARTIKEL] = @ArtikelNumber;";

            string? name = null;
            decimal? laenge = null, breite = null, dicke = null;

            await using (var cmd = new SqlCommand(artikelQuery, conn))
            {
                cmd.Parameters.Add("@ArtikelNumber", SqlDbType.NVarChar, 50).Value = artikel;

                await using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SingleRow);
                if (!await reader.ReadAsync())
                    return artikel;

                name = reader["NAME"] as string;

                if (string.IsNullOrWhiteSpace(name) ||
                    name.IndexOf(mapToken, StringComparison.OrdinalIgnoreCase) < 0)
                    return artikel;

                if (reader["ANP_LAENGE"] == DBNull.Value ||
                    reader["ANP_BREITE"] == DBNull.Value ||
                    reader["ANP_DICKE"] == DBNull.Value)
                    return artikel;

                laenge = Convert.ToDecimal(reader["ANP_LAENGE"]);
                breite = Convert.ToDecimal(reader["ANP_BREITE"]);
                dicke = Convert.ToDecimal(reader["ANP_DICKE"]);
            }

            Console.WriteLine("Mapping PAC6 OL SCHWARZ to PAC6 SCHWARZ for stock lookup.");

            // 2) Find matching PAC6-SCHWARZ with same dimensions
            const string searchQuery = @"
                SELECT TOP (1) [ARTIKEL]
                FROM [ARTIKEL]
                WHERE [NAME] LIKE @NameLike
                  AND TRY_CONVERT(decimal(18,3), [ANP_LAENGE]) = @Laenge
                  AND TRY_CONVERT(decimal(18,3), [ANP_BREITE]) = @Breite
                  AND TRY_CONVERT(decimal(18,3), [ANP_DICKE])  = @Dicke
                ORDER BY [ARTIKEL];";

            await using (var cmdSearch = new SqlCommand(searchQuery, conn))
            {
                cmdSearch.Parameters.Add("@NameLike", SqlDbType.NVarChar, 100).Value = "%PAC6-SCHWARZ%";

                // match your TRY_CONVERT(decimal(18,3)) rounding
                cmdSearch.Parameters.Add("@Laenge", SqlDbType.Decimal).Value = Math.Round(laenge!.Value, 3);
                cmdSearch.Parameters.Add("@Breite", SqlDbType.Decimal).Value = Math.Round(breite!.Value, 3);
                cmdSearch.Parameters.Add("@Dicke", SqlDbType.Decimal).Value = Math.Round(dicke!.Value, 3);

                var found = await cmdSearch.ExecuteScalarAsync();
                return found?.ToString() ?? artikel;
            }
        }

        [Route("GetAllArticlesQuantities")]
        [HttpGet]
        public async Task<IActionResult> GetArticleQuantity(string articlenumber, string? origin)
        {
            var mandant = "ZA";
            int? userId = ResolveUserId();

            if (userId != null)
            {
                registeration? Company = await _dBContext.reg.FindAsync(userId);
                if (Company != null && Company.usertype == "Company User")
                {
                    Companies? _Company = await _dBContext.Companies.FindAsync(Company.CompanyId);
                    if (_Company != null && !string.IsNullOrWhiteSpace(_Company.Mandant)) mandant = _Company.Mandant;

                    string email = Company.email;
                    logging.AddLogForRegUser(userId.Value, "Articles", int.Parse(articlenumber), "View Article", $"{email} viewed article {articlenumber}");

                    if (Company.email.Contains("@comco-epp.com", StringComparison.OrdinalIgnoreCase) && origin != null)
                    {
                        mandant = origin;
                    }
                }
            }


            XNamespace ns = "http://www.intentia.com/MBM";

            // 🔹 The article number you want to search for
            string targetArticleNumber = await MapOLwithPAC(articlenumber); // <-- Replace with the article you need

            string connectionString = _configuration.GetConnectionString("ExternalDb");

            // 🔹 Only check docEX for PEEK materials
            bool isPeekMaterial = false;
            const string materialQuery = "SELECT [ANP_MATERIAL] FROM [ARTIKEL] WHERE [ARTIKEL] = @ArtikelNumber";
            using (SqlConnection connMat = new SqlConnection(connectionString))
            using (SqlCommand cmdMat = new SqlCommand(materialQuery, connMat))
            {
                cmdMat.Parameters.AddWithValue("@ArtikelNumber", targetArticleNumber);
                await connMat.OpenAsync();
                var matResult = await cmdMat.ExecuteScalarAsync();
                var material = matResult?.ToString() ?? "";
                isPeekMaterial = material.IndexOf("PEEK-", StringComparison.OrdinalIgnoreCase) >= 0;
            }

            List<sp_article> articlex = new List<sp_article>();

            if (!isPeekMaterial)
            {
                // Load XML file
                XDocument doc = XDocument.Load(filePath);

                // 🔹 Extract ALL matching g033 nodes into a list of sp_article
                articlex = doc.Descendants(ns + "g033")
                .Where(a =>
                    (string)a.Element(ns + "PIA")?.Element(ns + "cmp02")?.Element(ns + "e01_7140")
                    == targetArticleNumber
                )
                .Select(articleElement => new sp_article
                {
                    // Available Stock (6063 = 17)
                    sp_quantity = articleElement
                        .Elements(ns + "QTY")
                        .Where(q =>
                            (string)q.Element(ns + "cmp01")?.Element(ns + "e01_6063") == "17"
                        )
                        .Select(q => (string)q.Element(ns + "cmp01")?.Element(ns + "e02_6060"))
                        .FirstOrDefault(),

                    // Future / Orderable Quantity (6063 = 53)
                    sp_quantity_future = articleElement
                        .Elements(ns + "QTY")
                        .Where(q =>
                            (string)q.Element(ns + "cmp01")?.Element(ns + "e01_6063") == "53"
                        )
                        .Select(q => (string)q.Element(ns + "cmp01")?.Element(ns + "e02_6060"))
                        .FirstOrDefault(),

                    // Price
                    sp_price = (string)
                        articleElement
                            .Element(ns + "g037")
                            ?.Element(ns + "PRI")
                            ?.Element(ns + "cmp01")
                            ?.Element(ns + "e02_5118"),

                    // Valid Date (formatted as dd/MM/yyyy)
                    sp_date = FormatDate(
                        (string)
                            articleElement
                                .Element(ns + "g045")
                                ?.Element(ns + "DTM")
                                ?.Element(ns + "cmp01")
                                ?.Element(ns + "e02_2380")
                    ),
                })
                .ToList();
            }

            // 🔹 Print results
            if (articlex.Any())
            {
                //Console.WriteLine($"=== Found {articlex.Count} Articles for {targetArticleNumber} ===");
                //foreach (var article in articlex)
                //{
                //    Console.WriteLine("----------------------------");
                //    Console.WriteLine($"LineNo          : {article.LineNo}");
                //    Console.WriteLine($"Supplier Article: {article.SupplierArticle}");
                //    Console.WriteLine($"Internal Code   : {article.InternalCode}");
                //    Console.WriteLine($"Description     : {article.Description}");
                //    Console.WriteLine($"Quantity        : {article.Quantity}");
                //    Console.WriteLine($"Price           : {article.Price} {article.Currency}");
                //    Console.WriteLine($"Date            : {article.Date}");
                //}
            }
            else
            {
                Console.WriteLine("No article found in the XML.");
            }


            var articles = new List<articleqtz>();
            string query =
                $@"
                     WITH StockMovements AS (
                        SELECT ad.artikel, ad.menge AS qty, ad.termin AS date, ad.id, 'IN' AS movement_type
                        FROM artikeldispo ad
                        WHERE ad.artikel = @ArtikelNumber AND ad.mandant = @Mandant AND ad.art IN ('ZB','ZV','ZU')
                        UNION ALL
                        SELECT ad.artikel, -ad.menge AS qty, ad.termin AS date, ad.id, 'OUT' AS movement_type
                        FROM artikeldispo ad
                        WHERE ad.artikel = @ArtikelNumber AND ad.mandant = @Mandant AND ad.art IN ('RK','RS')
                    ),
                    BaseStock AS (
                        SELECT dbo.anp_udf_istbestandMandant(@Mandant, @ArtikelNumber) AS base_stock
                    ),
                    RunningStock AS (
                        SELECT sm.artikel, sm.date, sm.qty, sm.movement_type, sm.id,
                               SUM(sm.qty) OVER (ORDER BY sm.date ASC, sm.id ASC ROWS UNBOUNDED PRECEDING)
                               + bs.base_stock AS stock_after_movement
                        FROM StockMovements sm
                        CROSS JOIN BaseStock bs
                    ),
                    ArtikelInfo AS (
                        SELECT TOP (1) a.WIEDBESCHZEIT
                        FROM Artikel a
                        WHERE a.ARTIKEL = @ArtikelNumber
                    )
                    -- 1) normal rows (when movements exist)
                    SELECT
                        rs.artikel,
                        rs.date,
                        rs.qty,
                        rs.movement_type,
                        rs.stock_after_movement AS stock,
                        ai.WIEDBESCHZEIT,
                        1 AS sort_priority
                    FROM RunningStock rs
                    CROSS JOIN ArtikelInfo ai

                    UNION ALL

                    -- 2) current-state row (always first)
                    SELECT
                        @ArtikelNumber AS artikel,
                        COALESCE(
                            (SELECT
                                CASE
                                    WHEN MIN(rs2.date) < CAST(SYSDATETIME() AS DATE)
                                        THEN DATEADD(DAY, -1, MIN(rs2.date))
                                    ELSE SYSDATETIME()
                                END
                             FROM RunningStock rs2),
                            SYSDATETIME()
                        ) AS date,
                        0 AS qty,
                        'OUT' AS movement_type,
                        bs.base_stock AS stock,
                        ai.WIEDBESCHZEIT,
                        0 AS sort_priority
                    FROM BaseStock bs
                    CROSS JOIN ArtikelInfo ai

                    ORDER BY sort_priority ASC, date ASC;
                ";

            string leadTime = "";

            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@ArtikelNumber", targetArticleNumber);
                cmd.Parameters.AddWithValue("@Mandant", mandant);
                cmd.CommandTimeout = 120; // increase timeout for large queries

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var article = new articleqtz
                        {
                            artikel = reader["artikel"]?.ToString(),
                            //date = reader["date"]?.ToString(),
                            date = reader.GetDateTime(reader.GetOrdinal("date")).ToString("yyyy-MM-dd"),
                            qty = reader["qty"]?.ToString(),
                            movement_type = reader["movement_type"]?.ToString(),
                            stock = reader["stock"]?.ToString(),

                            // initialize empty sp_article list
                        };

                        // Optionally, if you have related sp_article data from another source, you can populate it here:
                        // article.Artikle.Add(new sp_article { ... });

                        articles.Add(article);
                        leadTime = reader["WIEDBESCHZEIT"]?.ToString() ?? "0";
                    }
                }
            }


            var articlesAlt = new List<articleqtz>();
            string mandantAlt = mandant == "ZA" ? "GER" : "ZA";
            string leadTimeAlt = "";
            query =
                 $@"
                     WITH StockMovements AS (
                        SELECT ad.artikel, ad.menge AS qty, ad.termin AS date, ad.id, 'IN' AS movement_type
                        FROM artikeldispo ad
                        WHERE ad.artikel = @ArtikelNumber AND ad.mandant = @Mandant AND ad.art IN ('ZB','ZV','ZU')
                        UNION ALL
                        SELECT ad.artikel, -ad.menge AS qty, ad.termin AS date, ad.id, 'OUT' AS movement_type
                        FROM artikeldispo ad
                        WHERE ad.artikel = @ArtikelNumber AND ad.mandant = @Mandant AND ad.art IN ('RK','RS')
                    ),
                    BaseStock AS (
                        SELECT dbo.anp_udf_istbestandMandant(@Mandant, @ArtikelNumber) AS base_stock
                    ),
                    RunningStock AS (
                        SELECT sm.artikel, sm.date, sm.qty, sm.movement_type, sm.id,
                               SUM(sm.qty) OVER (ORDER BY sm.date ASC, sm.id ASC ROWS UNBOUNDED PRECEDING)
                               + bs.base_stock AS stock_after_movement
                        FROM StockMovements sm
                        CROSS JOIN BaseStock bs
                    ),
                    ArtikelInfo AS (
                        SELECT TOP (1) a.WIEDBESCHZEIT
                        FROM Artikel a
                        WHERE a.ARTIKEL = @ArtikelNumber
                    )
                    -- 1) normal rows (when movements exist)
                    SELECT
                        rs.artikel,
                        rs.date,
                        rs.qty,
                        rs.movement_type,
                        rs.stock_after_movement AS stock,
                        ai.WIEDBESCHZEIT,
                        1 AS sort_priority
                    FROM RunningStock rs
                    CROSS JOIN ArtikelInfo ai

                    UNION ALL

                    -- 2) current-state row (always first)
                    SELECT
                        @ArtikelNumber AS artikel,
                        COALESCE(
                            (SELECT
                                CASE
                                    WHEN MIN(rs2.date) < CAST(SYSDATETIME() AS DATE)
                                        THEN DATEADD(DAY, -1, MIN(rs2.date))
                                    ELSE SYSDATETIME()
                                END
                             FROM RunningStock rs2),
                            SYSDATETIME()
                        ) AS date,
                        0 AS qty,
                        'OUT' AS movement_type,
                        bs.base_stock AS stock,
                        ai.WIEDBESCHZEIT,
                        0 AS sort_priority
                    FROM BaseStock bs
                    CROSS JOIN ArtikelInfo ai

                    ORDER BY sort_priority ASC, date ASC;
                ";


            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@ArtikelNumber", targetArticleNumber);
                cmd.Parameters.AddWithValue("@Mandant", mandantAlt);
                cmd.CommandTimeout = 120; // increase timeout for large queries

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var article = new articleqtz
                        {
                            artikel = reader["artikel"]?.ToString(),
                            //date = reader["date"]?.ToString(),
                            date = reader.GetDateTime(reader.GetOrdinal("date")).ToString("yyyy-MM-dd"),
                            qty = reader["qty"]?.ToString(),
                            movement_type = reader["movement_type"]?.ToString(),
                            stock = reader["stock"]?.ToString(),

                            // initialize empty sp_article list
                        };

                        // Optionally, if you have related sp_article data from another source, you can populate it here:
                        // article.Artikle.Add(new sp_article { ... });

                        articlesAlt.Add(article);
                        leadTimeAlt = reader["WIEDBESCHZEIT"]?.ToString() ?? "0";
                    }
                }
            }

            return Ok(new { article = articles, articleAlt = articlesAlt, sparticle = articlex, leadTime = string.IsNullOrWhiteSpace(leadTime) ? "" : leadTime, leadTimeAlt = string.IsNullOrWhiteSpace(leadTimeAlt) ? "" : leadTimeAlt });
        }

        [Route("GetRelevantStock")]
        [HttpPost]
        public async Task<IActionResult> GetRelevantStockAsync([FromBody] SmartcutRequestDto request)
        {
            try
            {
                var calculateUrl = $"{_smartcutApiUrl}calculate";

                var payload = new
                {
                    saw = request.saw,
                    parts = request.parts,
                    stock = request.stock
                };

                using var calculateHttpRequest = new HttpRequestMessage(HttpMethod.Post, calculateUrl)
                {
                    Content = JsonContent.Create(payload)
                };

                calculateHttpRequest.Headers.Add("Authorization", _smartcutApiKey);

                HttpResponseMessage jobIdResponse = await _httpClient.SendAsync(calculateHttpRequest);

                var jobIdResult = await jobIdResponse.Content.ReadAsStringAsync();
                var jobIdRoot = JsonSerializer.Deserialize<JsonElement>(jobIdResult);
                var jobId = jobIdRoot.GetProperty("jobId");


                var readyUrl = $"{_smartcutApiUrl}result/ready?id={jobId}";
                bool isReady = false;
                for (int i = 0; i < 30; i++)
                {
                    using var readyHttpRequest = new HttpRequestMessage(HttpMethod.Get, readyUrl);
                    readyHttpRequest.Headers.Add("Authorization", _smartcutApiKey);
                    using var readyResponse = await _httpClient.SendAsync(readyHttpRequest);

                    if (readyResponse.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        isReady = true;
                        break;
                    }
                    Console.WriteLine(isReady);
                    await Task.Delay(250);
                }

                if (!isReady)
                {
                    return BadRequest("Calculation is still processing. Please try again later.");
                }

                var resultUrl = $"{_smartcutApiUrl}result?id={jobId}";

                using var resultHttpRequest = new HttpRequestMessage(HttpMethod.Get, resultUrl);
                resultHttpRequest.Headers.Add("Authorization", _smartcutApiKey);

                HttpResponseMessage resultResponse = await _httpClient.SendAsync(resultHttpRequest);
                var result = await resultResponse.Content.ReadAsStringAsync();
                var resultJson = JsonSerializer.Deserialize<SmartCutErrorResponse>(result);

                return Ok(result);
            }

            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                return StatusCode(500, ex);
            }
        }



        // 🔹 Helper function
        private static string? FormatDate(string rawDate)
        {
            if (
                DateTime.TryParseExact(
                    rawDate,
                    "yyyyMMdd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out var parsedDate
                )
            )
            {
                if (parsedDate.DayOfWeek == DayOfWeek.Saturday) parsedDate = parsedDate.AddDays(2);
                else if (parsedDate.DayOfWeek == DayOfWeek.Sunday) parsedDate = parsedDate.AddDays(1);
                return parsedDate.ToString("yyyy-MM-dd");
            }
            return null;
        }

        private static string RoundPrice(decimal price)
        {
            decimal roundedPrice = Math.Ceiling(price / 0.05m) * 0.05m;
            return roundedPrice.ToString();

        }

        private static bool CheckIfAvailable(List<articleqtz> article, List<sp_article> sparticle)
        {
            decimal sp_stockcurrentoffer = 0m;
            decimal sp_quantity_future = 0m;

            if (sparticle != null && sparticle.Count > 0)
            {
                // protect against null/empty strings
                decimal.TryParse(sparticle[0].sp_quantity, out sp_stockcurrentoffer);
                decimal.TryParse(sparticle[0].sp_quantity_future, out sp_quantity_future);
            }

            var articleList = (article ?? new List<articleqtz>())
                .Select(e => new
                {
                    artikel = e.artikel,
                    date = e.date,
                    qty = decimal.TryParse(e.qty, out var q) ? q : 0m,
                    movement_type = e.movement_type,
                    stock = e.stock ?? "0"
                })
                .ToList();

            decimal? currentstock = null;

            if (articleList.Count > 0 && articleList[0].movement_type == "IN")
            {
                currentstock = (decimal.TryParse(articleList[0].stock, out var s) ? s : 0m) - articleList[0].qty;
            }
            else
            {
                for (int i = 0; i < articleList.Count; i++)
                {
                    var element = articleList[i];
                    var nextElement = i + 1 < articleList.Count ? articleList[i + 1] : null;

                    if (element.movement_type == "OUT" && nextElement?.movement_type == "IN")
                    {
                        var whole = (element.stock ?? "0").Split('.')[0];
                        currentstock = decimal.TryParse(whole, out var w) ? w : 0m;
                    }
                }
            }

            if (articleList.Count > 0 && articleList[^1].movement_type == "OUT")
            {
                var lastWhole = (articleList[^1].stock ?? "0").Split('.')[0];
                var lastStock = decimal.TryParse(lastWhole, out var ls) ? ls : 0m;

                if ((currentstock == 0m || currentstock == null) && lastStock > 0m)
                    currentstock = lastStock;
            }

            if (currentstock == null || currentstock.Value == 0m)
            {
                var today = DateTime.Now.ToString("yyyy-MM-dd");
                var hasDate = articleList.Any(x => x.date == today);

                currentstock = !hasDate
                    ? 0m
                    : (articleList.Count > 0 && decimal.TryParse(articleList[0].stock, out var s0) ? s0 : 0m);
            }

            var maxAvailability = new[]
            {
                currentstock ?? 0m,
                sp_stockcurrentoffer,
                sp_quantity_future
            }.Max();

            //Console.WriteLine($"Max Availability: {maxAvailability > 0m}");

            return maxAvailability > 0m;
        }

        /// <summary>
        /// Helper comparer to compare article rows by Colour and Articlenumber when filtering.
        /// Used only for logging which PA6C variant rows were removed.
        /// </summary>
        private class ArticleColourComparer : IEqualityComparer<articles>
        {
            public bool Equals(articles? x, articles? y)
            {
                if (ReferenceEquals(x, y)) return true;
                if (x is null || y is null) return false;

                return string.Equals(x.Articlenumber, y.Articlenumber, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(x.Colour, y.Colour, StringComparison.OrdinalIgnoreCase);
            }

            public int GetHashCode(articles obj)
            {
                var articleHash = obj.Articlenumber != null
                    ? StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Articlenumber)
                    : 0;
                var colorHash = obj.Colour != null
                    ? StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Colour)
                    : 0;
                return HashCode.Combine(articleHash, colorHash);
            }
        }
        [HttpGet("GetUserDeliveryOptions")]
        [Authorize]
        public async Task<IActionResult> GetUserDeliveryOptions()
        {
            int? userId = ResolveUserId();
            var firmaNumber = "100001";

            int ordersThisWeek = 0;
            string? deliveryTerm = null;
            string? deliveryTermNote = null;

            if (userId != null)
            {
                registeration? reg = await _dBContext.reg.FindAsync(userId);
                if (reg == null)
                {
                    return NotFound(new { message = "User not found" });
                }

                Companies? Company = await _dBContext.Companies.FindAsync(reg.CompanyId);

                if (Company != null && !string.IsNullOrWhiteSpace(Company.firmanumber))
                {
                    firmaNumber = Company.firmanumber;
                }

                var paymentDeliveryTermsService = _serviceProvider.GetRequiredService<IPaymentDeliveryTermsService>();

                var (_, deliveryFromPricelist, noteFromPricelist) =
                    await paymentDeliveryTermsService.GetTermsForPdfAsync(Company?.firmanumber, Company?.Mandant, ResolveAppLanguage());

                deliveryTerm = deliveryFromPricelist;
                deliveryTermNote = noteFromPricelist;

                ordersThisWeek = await _orders.GetThisWeekOrders(userId.Value);
            }

            if (string.IsNullOrWhiteSpace(firmaNumber))
                return NotFound();

            string query = @"
            SELECT 
                [CUSTOMER],
                [CATEGORY],
                [DELIVERY_TERM_ID],
                [DELIVERY_TERM],
                [ORDER_FREQUENCY],
                [DELIVERY_TERM_NOTE]
            FROM [ANP_PL_CUSTOMERS] 
            WHERE [CUSTOMER] = @customer";

            string connectionString = _configuration.GetConnectionString("ExternalDb");

            using var conn = new SqlConnection(connectionString);
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@customer", firmaNumber);

            await conn.OpenAsync();

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return Ok(new DeliveryOptions
                {
                    DeliveryTerm = deliveryTerm,

                    MinWeight = reader.IsDBNull(reader.GetOrdinal("DELIVERY_TERM_ID"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("DELIVERY_TERM_ID")),

                    OrderFrequency = reader.IsDBNull(reader.GetOrdinal("ORDER_FREQUENCY"))
                        ? null
                        : Convert.ToInt32(reader.GetValue(reader.GetOrdinal("ORDER_FREQUENCY"))),

                    OrdersThisWeek = ordersThisWeek,

                    PriceListGroup = reader.IsDBNull(reader.GetOrdinal("CATEGORY"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("CATEGORY")),

                    DeliveryTermNote = deliveryTermNote,
                });
            }

            return NotFound();
        }

    }

}
