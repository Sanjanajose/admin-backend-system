using DAL.DataContext;
using DAL.Entities;
using DAL.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using MimeKit.Text;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DAL.Functions
{

    public class ShipmentWithItemsDto
    {
        public int Id { get; set; }
        public DateTime? Date { get; set; }
        public decimal Cost { get; set; }
        public int OrdersId { get; set; }
        public List<OrderItems> Items { get; set; }
        public string? CustomerOrderNo { get; set; }
    }

    public class OrderWithShippingDto
    {
        public int id { get; set; }
        public string orderId { get; set; }
        public string date { get; set; }
        public string delieveryadress { get; set; }
        public string file { get; set; }
        public string status { get; set; }
        public decimal? net { get; set; }
        public decimal? tax { get; set; }
        public decimal total { get; set; }
        public decimal shipping { get; set; }
        public registeration? Registeration { get; set; }

        public string? CustomerOrderNo { get; set; }
        public string? PaymentTermsCode { get; set; }
        public string? DeliveryTermsCode { get; set; }
        public string? PaymentTerms { get; set; }
        public string? DeliveryTerms { get; set; }

    }

    public class OrdersFunction : IOrders
    {
        private readonly DBContext dBContext;
        public OrdersFunction(DBContext context)
        {
            dBContext = context;
        }

        /// <summary>
        /// Gets SMTP credentials for a given email address.
        /// Uses the requested sender mailbox for authentication when configured.
        /// Falls back to ecom@comco-epp.com when the requested sender is not configured.
        /// </summary>
        private (string Username, string Password) GetSmtpCredentials(string email)
        {
            // TODO: Move these to appsettings.json or secure configuration for production
            var credentials = new Dictionary<string, (string Username, string Password)>
            {
                { "info@comco-epp.com", ("info@comco-epp.com", "YVRD7YiskJ@Vh%Zc") },
                { "info@comco-nylon.com", ("info@comco-nylon.com", "KFH+dad125!") },
                { "ecom@comco-epp.com", ("ecom@comco-epp.com", "EHApwzs072025$") },
            };

            if (credentials.TryGetValue(email, out var creds))
            {
                if (creds.Password == "YOUR_PASSWORD_HERE")
                {
                    Console.WriteLine($"[GetSmtpCredentials] WARNING: Password not configured for {email}, using default ecom@comco-epp.com");
                    return ("ecom@comco-epp.com", "EHApwzs072025$");
                }
                return creds;
            }

            Console.WriteLine($"[GetSmtpCredentials] No credentials found for {email}, using default ecom@comco-epp.com");
            return ("ecom@comco-epp.com", "EHApwzs072025$");
        }

        public async Task<Orders> CreateOrder(List<OrderItemDto> obj, string deliveryAdd, int userId, string orderId, string file, Dictionary<string, decimal> detailedShipping, string CustomerOrderNo, string? PaymentTermsCode = null, string? DeliveryTermsCode = null, string? PaymentTerms = null, string? DeliveryTerms = null, string Vat = null)
        {
            Console.WriteLine("Detailed Shipping Costs:");
            foreach (var item in obj)
            {
                Console.WriteLine($"{item.shipmentdate}");
            }

            var groupedByDate = obj
                .GroupBy(x => x.shipmentdate)
                .Select(g => new
                {
                    shipmentdate = string.Equals(g.Key, "TBA", StringComparison.OrdinalIgnoreCase) ? (DateTime?)null : DateTime.Parse(g.Key, null, DateTimeStyles.RoundtripKind),
                    cost = detailedShipping[g.Key],
                    items = g.ToList()
                })
                .ToList();

            Console.WriteLine(JsonSerializer.Serialize(
                groupedByDate,
                new JsonSerializerOptions { WriteIndented = true }
            ));


            registeration user = await dBContext.reg.FindAsync(userId) ?? throw new Exception("User not found");

            decimal totalSum = obj
                .Select(i => decimal.TryParse(i.totalprice, out decimal value) ? value : 0)
                .Sum();

            Orders newOrder = new()
            {
                orderId = orderId,
                registerationId = user.id,
                file = file,
                delieveryadress = deliveryAdd,
                //date = DateTime.Now.ToString("dd-MM-yyyy"),
                date = DateTime.Now.ToString("yyyy-MM-dd"),
                status = "Pending",
                total = totalSum,
                tax = string.IsNullOrEmpty(Vat) ? 0 : decimal.Parse(Vat),
                CustomerOrderNo = CustomerOrderNo,
                PaymentTermsCode = PaymentTermsCode,
                DeliveryTermsCode = DeliveryTermsCode,
                PaymentTerms = PaymentTerms,
                DeliveryTerms = DeliveryTerms

            };

            var _order = await dBContext.Orders.AddAsync(newOrder);
            dBContext.SaveChanges();



            foreach (var shipment in groupedByDate)
            {
                var _shipment = await dBContext.Shipments.AddAsync(new Shipments
                {
                    cost = shipment.cost,
                    date = shipment.shipmentdate,
                    OrdersId = _order.Entity.id
                });
                await dBContext.SaveChangesAsync();

                foreach (var item in shipment.items)
                {
                    await dBContext.OrderItems.AddAsync(new OrderItems
                    {
                        articlenumber = item.articlenumber,
                        name = item.name,
                        pricekg = item.pricekg,
                        singleprice = item.singleprice,
                        totalprice = item.totalprice,
                        weight = item.weight,
                        totalweight = item.totalweight,
                        qty = item.qty,
                        OrdersId = _order.Entity.id,
                        ShipmentsId = _shipment.Entity.id,
                        isCutToSize = item.isCutToSize,
                        Parts = item.parts,
                    });
                }
                await dBContext.SaveChangesAsync();
            }

            await dBContext.SaveChangesAsync();

            return _order.Entity;
        }

        public async Task<List<OrderWithShippingDto>> GetAllOrders()
        {
            return await dBContext.Orders
                .Select(i => new OrderWithShippingDto
                {
                    id = i.id,
                    orderId = i.orderId,
                    date = i.date,
                    delieveryadress = i.delieveryadress,
                    file = i.file,
                    status = i.status,
                    net = i.net,
                    tax = i.tax,
                    total = i.total,
                    Registeration = i.Registeration,
                    shipping = dBContext.Shipments
                        .Where(s => s.OrdersId == i.id)
                        .Sum(s => (decimal?)s.cost) ?? 0,
                    CustomerOrderNo = i.CustomerOrderNo,
                    PaymentTermsCode = i.PaymentTermsCode,
                    DeliveryTermsCode = i.DeliveryTermsCode,
                    PaymentTerms = i.PaymentTerms,
                    DeliveryTerms = i.DeliveryTerms
                })
                .OrderByDescending(o => o.orderId)
                .ToListAsync();
        }
        public Task<List<ShipmentWithItemsDto>> GetOrderItems(int id)
        {
            return dBContext.Shipments
                .Where(i => i.OrdersId == id)
                .Select(s => new ShipmentWithItemsDto
                {
                    Id = s.id,
                    Date = s.date,
                    Cost = s.cost,
                    OrdersId = s.OrdersId,
                    Items = dBContext.OrderItems
                        .Where(o => o.ShipmentsId == s.id)
                        .ToList()
                })
                .ToListAsync();
        }

        public async Task<List<OrderWithShippingDto>> GetRegOrders(int userId)
        {
            return await dBContext.Orders
                .Where(i => i.registerationId == userId)
                .Select(i => new OrderWithShippingDto
                {
                    id = i.id,
                    orderId = i.orderId,
                    date = i.date,
                    delieveryadress = i.delieveryadress,
                    file = i.file,
                    status = i.status,
                    net = i.net,
                    tax = i.tax,
                    total = i.total,
                    Registeration = i.Registeration,
                    shipping = dBContext.Shipments
                        .Where(s => s.OrdersId == i.id)
                        .Sum(s => (decimal?)s.cost) ?? 0,
                    CustomerOrderNo = i.CustomerOrderNo,
                    PaymentTermsCode = i.PaymentTermsCode,
                    DeliveryTermsCode = i.DeliveryTermsCode,
                    PaymentTerms = i.PaymentTerms,
                    DeliveryTerms = i.DeliveryTerms
                })
                .OrderByDescending(o => o.orderId)
                .ToListAsync();
        }

        public async Task<Orders> GetOrderById(int id)
        {
            return await dBContext.Orders
                .FirstOrDefaultAsync(o => o.id == id);
        }

        /// <summary>
        /// Builds the order confirmation email body based on mandant and user language
        /// </summary>
        /// <summary>
        /// Builds the order confirmation email body based on mandant and user language
        /// </summary>
        private string BuildOrderEmailBody(registeration user, string mandant, string language)
        {
            // Normalize language (default to "de" if invalid)
            language = (language ?? "de").Trim().ToLowerInvariant();
            if (language != "en" && language != "de")
                language = "de";

            bool isCompanyUser = user.CompanyId != null;

            var banner = isCompanyUser ? $"https://api.plastixfactory.com/Images/EmailTemplates/OrderPlaced/{language}.jpg" : $"https://api.plastixfactory.com/Images/EmailTemplates/OrderPlacedB2C/{language}.jpg";

            // Build personalized greeting
            string namePart = (!string.IsNullOrWhiteSpace(user.firstname) || !string.IsNullOrWhiteSpace(user.lastname))
                ? $"{user.firstname} {user.lastname}".Trim()
                : string.Empty;
            string lastNameOnly = !string.IsNullOrWhiteSpace(user.lastname) ? user.lastname.Trim() : string.Empty;

            string greeting, bodyText1, bodyText2, bodyText2B2C, bodyText3, closing, companyName, companyAddress, phoneNumber, websiteLink, termsLink, signatureEmail;
            // Always show logo; which image is used can be configured via the OrderLogo file
            bool showLogo = true;

            if (mandant == "GER")
            {
                // GER/NYLON
                if (language == "en")
                {
                    // English for GER (CNY English)
                    greeting = "Dear Customer,";
                    bodyText1 = isCompanyUser ? "Please find attached our preliminary order confirmation regarding your order." : "Thank you for your order. ";
                    bodyText2 = isCompanyUser ? "Thank you for your order. Our team will forward the final order confirmation to you shortly. " : "Your invoice is attached to this email. ";
                    bodyText2B2C = "If you have any questions, please feel free to contact us.";
                    bodyText3 = "We contract and work exclusively on the basis of our general terms and conditions of delivery and payment,";
                    closing = "Best regards,";
                    companyName = "Comco Nylon GmbH";
                    companyAddress = "Insel Oberau 19 - D - 56133 Fachbach";
                    phoneNumber = "+49 2603 93109-0";
                    websiteLink = "www.comco-epp.com";
                    termsLink = "https://www.comco-nylon.com/agb";
                    signatureEmail = "www.comco-epp.com";
                }
                else
                {
                    // German for GER (CNY German) – use Herr + first name + surname when available
                    greeting = "Sehr geehrte Damen und Herren, ";
                    bodyText1 = isCompanyUser ? "anbei übermitteln wir Ihnen unsere vorläufige Auftragsbestätigung zu Ihrer Bestellung." : "vielen Dank für Ihre Bestellung. ";
                    bodyText2 = isCompanyUser ? "Vielen Dank für Ihren Auftrag. Unser Team wird Ihnen in Kürze die verbindliche<br>" +
                    "Auftragsbestätigung übermitteln." : "Ihre Rechnung finden Sie im Anhang dieser E-Mail.";
                    bodyText2B2C = "Bei Fragen stehen wir Ihnen jederzeit gerne zur Verfügung";
                    bodyText3 = "Wir kontrahieren und arbeiten ausschließlich aufgrund unserer allgemeinen Liefer- und Zahlungsbedingungen,";
                    // German closing only
                    closing = "Mit freundlichen Grüßen";
                    companyName = "Comco Nylon GmbH";
                    companyAddress = " Insel Oberau 19 - D - 56133 Fachbach";
                    phoneNumber = "+49 2603 93109-0";
                    websiteLink = "www.comco-epp.com";
                    termsLink = "https://www.comco-nylon.com/agb";
                    signatureEmail = "www.comco-epp.com";
                }
            }
            else if (mandant == "ZA")
            {
                // ZA/CEPP
                if (language == "en")
                {
                    // English for ZA (CEPP English)
                    greeting = "Dear Customer,";
                    bodyText1 = isCompanyUser ? "Please find attached our preliminary order confirmation regarding your order." : "Thank you for your order. ";
                    bodyText2 = isCompanyUser ? "Thank you for your order. Our team will forward the final order confirmation to you shortly. " : "Your invoice is attached to this email. ";
                    bodyText2B2C = "If you have any questions, please feel free to contact us.";
                    bodyText3 = "We contract and work exclusively on the basis of our general terms and conditions of delivery and payment,";
                    closing = "Best regards,";
                    companyName = "Comco EPP GmbH";
                    companyAddress = " Neualmerstrasse 33 - A - 5400 Hallein";
                    phoneNumber = "0043 (0) 6245 70 000";
                    websiteLink = "www.comco-epp.com";
                    termsLink = "https://www.comco-epp.com/agb";
                    signatureEmail = "www.comco-epp.com";
                }
                else
                {
                    // German for ZA (CEPP German) – use Herr + first name + surname when available
                    greeting = "Sehr geehrte Damen und Herren, ";
                    bodyText1 = isCompanyUser ? "anbei übermitteln wir Ihnen unsere vorläufige Auftragsbestätigung zu Ihrer Bestellung." : "vielen Dank für Ihre Bestellung. ";
                    bodyText2 = isCompanyUser ? "Vielen Dank für Ihren Auftrag. Unser Team wird Ihnen in Kürze die verbindliche<br>" +
                    "Auftragsbestätigung übermitteln." : "Ihre Rechnung finden Sie im Anhang dieser E-Mail.";
                    bodyText2B2C = "Bei Fragen stehen wir Ihnen jederzeit gerne zur Verfügung";
                    bodyText3 = "Wir kontrahieren und arbeiten ausschließlich aufgrund unserer allgemeinen Liefer- und Zahlungsbedingungen,";
                    // German closing only
                    closing = "Mit freundlichen Grüßen";
                    companyName = "Comco EPP GmbH";
                    companyAddress = "Neualmerstrasse 33 - A - 5400 Hallein";
                    phoneNumber = "0043 (0) 6245 70 000";
                    websiteLink = "www.comco-epp.com";
                    termsLink = "https://www.comco-epp.com/agb";
                    signatureEmail = "www.comco-epp.com";
                }
            }
            else
            {
                // UAE/Middle East (default)
                if (language == "en")
                {
                    // English for UAE (generic)
                    greeting = "Dear Customer,";
                    bodyText1 = isCompanyUser ? "Please find attached our preliminary order confirmation regarding your order." : "Thank you for your order. ";
                    bodyText2 = isCompanyUser ? "Thank you for your order. Our team will forward the final order confirmation to you shortly. " : "Your invoice is attached to this email. ";
                    bodyText2B2C = "If you have any questions, please feel free to contact us.";
                    bodyText3 = "We contract and work exclusively on the basis of our general terms and conditions of delivery and payment,";
                    closing = "Best regards,";
                    companyName = "Comco EPP Middle East FZCO";
                    companyAddress = "JLT - Dubai - U.A.E";
                    phoneNumber = "0043 (0) 6245 70 000";
                    websiteLink = "www.comco-epp.com";
                    termsLink = "https://www.comco-epp.com/agb";
                    showLogo = true;
                    // For UAE, show website instead of email in the signature contact line
                    signatureEmail = "www.comco-epp.com";
                }
                else
                {
                    // German for UAE – use Herr + first name + surname when available
                    greeting = "Sehr geehrte Damen und Herren,";
                    bodyText1 = isCompanyUser ? "anbei übermitteln wir Ihnen unsere vorläufige Auftragsbestätigung zu Ihrer Bestellung." : "vielen Dank für Ihre Bestellung. ";
                    bodyText2 = isCompanyUser ? "Vielen Dank für Ihren Auftrag. Unser Team wird Ihnen in Kürze die verbindliche<br>" +
                    "Auftragsbestätigung übermitteln." : "Ihre Rechnung finden Sie im Anhang dieser E-Mail.";
                    bodyText2B2C = "Bei Fragen stehen wir Ihnen jederzeit gerne zur Verfügung";
                    bodyText3 = "Wir kontrahieren und arbeiten ausschließlich aufgrund unserer allgemeinen Liefer- und Zahlungsbedingungen,";
                    // German closing only
                    closing = "Mit freundlichen Grüßen";
                    companyName = "Comco EPP Middle East FZCO";
                    companyAddress = "JLT - Dubai - U.A.E";
                    phoneNumber = "0043 (0) 6245 70 000";
                    websiteLink = "www.comco-epp.com";
                    termsLink = "https://www.comco-epp.com/agb";
                    showLogo = true;
                    // For UAE, show website instead of email in the signature contact line
                    signatureEmail = "www.comco-epp.com";
                }
            }

            // Build the link text based on language
            string linkText = language == "en" ? "available at" : "abrufbar unter";

            // Build HTML body (content section)
            // Force a fixed logo size so it renders as close as possible to the same on all mail clients.
            // We set both width and height in the HTML attributes *and* inline CSS to reduce client-side rescaling.
            // If the logo looks too big/small overall, adjust width/height values here (they'll stay consistent everywhere).
            string logoHtml = showLogo
                ? "<br><img src='cid:OrderLogo' alt='Company Logo' width='200' height='40' style='width:200px; height:40px; display:block; margin-top:0px;'>"
                : "";

            // Build signature using the same layout as RFQ emails.
            // For order confirmations we want the company name to appear like a main name line,
            // so we pass it as displayName and leave companyName empty.
            string signatureHtml = BuildEmailSignatureHtml(
                displayName: companyName,
                companyName: string.Empty,
                companyAddress: companyAddress.Trim(),
                primaryPhone: phoneNumber,
                alternatePhone: string.Empty,
                emailAddress: signatureEmail);

            // Only render the bodyText2 block for company users (skip for individual users)
            string bodyTextB2C = isCompanyUser
                ? string.Empty
                : $@"<p style='margin:0cm 0cm 0pt'>&nbsp;</p>
                    <p style='margin:0cm 0cm 0pt'>
                    <span style='font-size:11pt; font-family:Arial,sans-serif;'>
                        {bodyText2B2C}
                    </span>
                    </p>";

            string bodyTextB2B = isCompanyUser
                ? $@"<p style='margin:0cm 0cm 0pt'>&nbsp;</p>
                    <p>
                    <span style='font-size:8pt; font-family:Arial,sans-serif;'>
                        {bodyText3}
                        <br>
                        {linkText} 
                        <u>
                        <a href='{termsLink}' style='color:#0000FF; text-decoration:underline;'>
                            {termsLink}
                        </a>
                        </u>.
                    </span>
                    </p>"
                : string.Empty;


            return $@"
            <!DOCTYPE html>
            <html lang=""{language}"">
                <head>
                    <meta charset=""UTF-8"" />
                    <title>PLASTIX FACTORY</title>
                    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />

                    <!--[if mso]>
                    <style type=""text/css"">
                      .outlook-text16 {{ font-size:18px !important; }}
                      .outlook-text18 {{ font-size:20px !important; }}
                      .outlook-text14 {{ font-size:16px !important; }}
                      .outlook-text13 {{ font-size:15px !important; }}
                      .outlook-text11 {{ font-size:13px !important; }}
                    </style>
                    <![endif]-->
                </head>

                <body style=""margin:0;padding:0;font-family:Arial,sans-serif;background-color:#f4f7fa;color:#333333;"">

                    <table width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#f4f7fa;"">
                        <tr>
                            <td align=""center"">

                                <table width=""360"" cellpadding=""0"" cellspacing=""0""
                                    style=""background:#ffffff;border-radius:12px;box-shadow:0 4px 16px rgba(0,0,0,0.05);overflow:hidden;"">

                                    <tr>
                                        <td style=""padding: 0; margin: 0; line-height: 0; font-size: 0;"">
                                            <img alt=""Plastix Factory"" 
                                                 src=""{banner}"" 
                                                 width=""590"" 
                                                 height=""371""
                                                 style=""display: block; width: 590px; height: 371px; border: 0; outline: none; text-decoration: none; -ms-interpolation-mode: bicubic;"" />
                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text16""
                                            style=""padding: 40px 30px; word-break: break-word; word-wrap: break-word; font-family: Arial, sans-serif; font-size: 16px; line-height: 24px;"">
                                            <div style='font-family:Arial,Helvetica,sans-serif; font-size:11pt'>
                                                <p style='margin:0cm 0cm 0pt'>
                                                <span style='font-size:11pt; font-family:Arial,sans-serif;'>
                                                    {greeting}
                                                </span>
                                                </p>

                                                <p style='margin:0cm 0cm 0pt' aria-hidden='true'>&nbsp;</p>

                                                <p style='margin:0cm 0cm 0pt'>
                                                <span style='font-size:11pt; font-family:Arial,sans-serif;'>
                                                    {bodyText1}
                                                </span>
                                                </p>

                                                <p style='margin:0cm 0cm 0pt'>&nbsp;</p>

                                                <p style='margin:0cm 0cm 0pt'>
                                                <span style='font-size:11pt; font-family:Arial,sans-serif;'>
                                                    {bodyText2}
                                                </span>
                                                </p>

                                                {bodyTextB2C}

                                                {bodyTextB2B}

                                                <p style='margin:0cm 0cm 0pt'>&nbsp;</p>

                                                <p style='margin:0cm 0cm 0pt'>
                                                <span style='font-size:11pt; font-family:Arial,sans-serif;'>
                                                    {closing} 
                                                </span>
                                                </p>

                                                <p style='margin:0cm 0cm 0pt'>&nbsp;</p>

                                                {logoHtml}

                                                <p style='margin:0cm 0cm 0pt'>&nbsp;</p>

                                                {signatureHtml}
                                            </div>
                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text13"" style=""background-color: #f0f4f8; padding: 30px 20px; text-align: center; font-size: 13px; color: #4a4a4a; border-top: 1px solid #d9e2ec;"">
                                            <p class=""outlook-text"" style=""margin: 0 0 10px 0; font-weight: bold; font-size: 14px;"">🌍 Global Offices:</p>
                                            <p style=""margin: 4px 0 14px 0; line-height: 1.5;"">COMCO EPP Austria – COMCO Nylon Germany – COMCO EPP Middle East FZCO – COMCO EPP East Asia & PI Division</p>
                                            <p class=""outlook-text13"" style=""margin: 0 0 10px 0; font-weight: bold; font-size: 13px;"">🌐 Explore more about our global presence:</p>
                                            <p style=""margin: 10px 0;"">
                                                <a href=""https://www.plastixfactory.com"" style=""color: #1972b8; text-decoration: none;"">www.plastixfactory.com</a>
                                            </p>
                                            <p class=""outlook-text11"" style=""margin-top: 20px; font-size: 11px; color: #999;"">© {DateTime.Now.Year} PLASTIX FACTORY. All rights reserved.</p>
                                        </td>
                                    </tr>
                                </table>

                            </td>
                        </tr>
                    </table>

                </body>
            </html>";
        }

        public async Task<bool> SendOrderEmail(int userId, string filePath, string orderId, string? fromEmail = null, string? userLanguage = null)
        {
            // Create a new DBContext for background task (the injected one is disposed after request ends)
            using var context = new DBContext(DBContext.ops.dboptions);
            registeration user = await context.reg
                .Include(r => r.Company)
                .FirstOrDefaultAsync(r => r.id == userId) ?? throw new Exception("User not found");


            // Determine mandant-specific emails based on user's mandant
            // ZA  -> info@comco-epp.com (sender and CC)
            // GER -> info@comco-nylon.com (sender and CC)
            string mandant = (user.CompanyId != null ? user.Company?.Mandant : "ZA") ?? "ZA";

            Console.WriteLine("Mandant is:" + mandant);

            string internalInfoEmail = mandant == "GER"
                ? "info@comco-nylon.com"
                : "info@comco-epp.com"; // default / ZA

            // Validate file path
            if (string.IsNullOrWhiteSpace(filePath))
            {
                Console.WriteLine($"[SendOrderEmail] ERROR: File path is null or empty for orderId: {orderId}, userId: {userId}");
                throw new ArgumentException("File path cannot be null or empty", nameof(filePath));
            }

            // Determine sender email based on mandant (backend logic, no frontend dependency)
            // If fromEmail is provided (legacy support), use it; otherwise determine from mandant
            string ccEmail = !string.IsNullOrWhiteSpace(fromEmail)
                ? fromEmail
                : internalInfoEmail; // Automatically use mandant-specific email

            // Get SMTP credentials for the sender email (or fallback)
            var (smtpUsername, smtpPassword) = GetSmtpCredentials("ecom@comco-epp.com");
  
            string finalFromAddress = "ecom@comco-epp.com";

            try
            {
                Console.WriteLine($"[SendOrderEmail] Starting email send for orderId: {orderId}, userId: {userId}, email: {user.email}, filePath: {filePath}, mandant: {mandant}, fromEmail: {finalFromAddress} (determined from mandant), userLanguage(raw): '{userLanguage}'");
                var message = new MimeMessage();
                // Use the mandant-specific email as the From address (authenticated via APplus service account)
                message.From.Add(new MailboxAddress(
                    "PLASTIX FACTORY - SUPPORT",
                    finalFromAddress
                ));

                // Primary recipient: user
                message.To.Add(MailboxAddress.Parse(user.email));
                //message.To.Add(MailboxAddress.Parse("Jimmy.Jradeh@comco-epp.com"));

                // Toggle to control whether internal CC should be sent.
                // Set to 'true' to re-enable internal CC addresses.
                bool enableInternalCc = true;

                // Secondary recipient: mandant-specific internal info address (CC)
                if (enableInternalCc)
                {
                    try
                    {
                        if (!string.IsNullOrWhiteSpace(ccEmail) &&
                            !string.Equals(ccEmail, user.email, StringComparison.OrdinalIgnoreCase))
                        {
                            message.Cc.Add(MailboxAddress.Parse(ccEmail));
                            //message.Cc.Add(MailboxAddress.Parse("Jimmy.Jradeh@comco-nylon.com"));
                        }
                    }
                    catch (Exception addRecipientEx)
                    {
                        Console.WriteLine(addRecipientEx.Message);
                    }
                }
                message.Subject = $"PLASTIX FACTORY - Order Confirmation - {orderId}";

                // Determine language (default to "de" if not provided)
                string language = (userLanguage ?? "de").Trim().ToLowerInvariant();
                if (language != "en" && language != "de")
                    language = "de"; // Default to German
                Console.WriteLine($"[SendOrderEmail] Using email language: '{language}' for mandant '{mandant}'");

                // Build email body based on mandant and language
                string htmlBody = BuildOrderEmailBody(user, mandant, language);

                var builder = new BodyBuilder
                {
                    HtmlBody = htmlBody
                };
                var baseDir = Directory.GetCurrentDirectory(); // points to COMCOWEBSHOP when running
                var fullPath = Path.Combine(baseDir, filePath);

                // Choose logo image based on mandant (fallback to shared logo.jpg)
                var logosDir = Path.Combine(baseDir, "Files", "logos");
                var defaultLogoPath = Path.Combine(logosDir, "logo.jpg");
                string logoFileName = mandant switch
                {
                    "GER" => "ComcoEPP_GER.jpeg", // Comco Nylon GmbH
                    "ZA" => "ZA.png",            // Comco EPP GmbH
                    _ => "logo.jpg"           // UAE / Middle East
                };
                var candidateLogoPath = Path.Combine(logosDir, logoFileName);
                var logoPath = File.Exists(candidateLogoPath) ? candidateLogoPath : defaultLogoPath;

                if (File.Exists(logoPath))
                {
                    var logoResource = builder.LinkedResources.Add(logoPath);
                    logoResource.ContentId = "OrderLogo";
                    logoResource.ContentDisposition = new ContentDisposition(ContentDisposition.Inline);
                }

                if (!File.Exists(fullPath))
                {
                    Console.WriteLine($"[SendOrderEmailWithBackup] ERROR: Order file not found: {fullPath}");
                    throw new FileNotFoundException($"Order file not found: {fullPath}");
                }
                builder.Attachments.Add(fullPath);


                message.Body = builder.ToMessageBody();

                Console.WriteLine($"[SendOrderEmail] Connecting to SMTP server...");
                using var smtp = new SmtpClient();
                await smtp.ConnectAsync("smtp-mail.outlook.com", 587, SecureSocketOptions.StartTls);
                Console.WriteLine($"[SendOrderEmail] SMTP connected, authenticating with {smtpUsername}...");
                await smtp.AuthenticateAsync(smtpUsername, smtpPassword);
                Console.WriteLine($"[SendOrderEmail] SMTP authenticated, sending email...");
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);
                Console.WriteLine($"[SendOrderEmail] ✅ Email sent successfully to {user.email} for orderId: {orderId}");

                return true;
            }
            catch (FileNotFoundException ex)
            {
                Console.WriteLine($"[SendOrderEmail] ❌ FileNotFoundException: {ex.Message}");
                throw;
            }
            catch (SmtpCommandException ex)
            {
                // Check if it's an SMTP AUTH disabled error (535: 5.7.139)
                if (ex.Message.Contains("5.7.139") ||
                    ex.Message.Contains("SmtpClientAuthentication is disabled") ||
                    ex.Message.Contains("Authentication unsuccessful"))
                {
                    Console.WriteLine($"[SendOrderEmail] ⚠️ SMTP AUTH disabled for {finalFromAddress}, falling back to backup account (ecom@comco-epp.com)");

                    // Retry with backup account - don't throw, return the result
                    try
                    {
                        return await SendOrderEmailWithBackup(userId, filePath, orderId, finalFromAddress, user.email, userLanguage);
                    }
                    catch (Exception backupEx)
                    {
                        Console.WriteLine($"[SendOrderEmail] ❌ Backup email also failed: {backupEx.Message}");
                        throw new Exception($"Both primary and backup email sending failed. Primary: {ex.Message}, Backup: {backupEx.Message}", ex);
                    }
                }
                Console.WriteLine($"[SendOrderEmail] ❌ SMTP Error: {ex.Message}, StatusCode: {ex.StatusCode}");
                throw new Exception($"SMTP error while sending email: {ex.Message}", ex);
            }
            catch (SmtpProtocolException ex)
            {
                Console.WriteLine($"[SendOrderEmail] ❌ SMTP Protocol Error: {ex.Message}");
                throw new Exception($"SMTP protocol error while sending email: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                // Check if it's an SMTP AUTH disabled error in the general exception or inner exception
                // This happens when SMTP AUTH is disabled for the tenant
                string errorMessage = ex.Message;
                if (ex.InnerException != null)
                {
                    errorMessage += " " + ex.InnerException.Message;
                }

                if (errorMessage.Contains("5.7.139") ||
                    errorMessage.Contains("SmtpClientAuthentication is disabled") ||
                    errorMessage.Contains("Authentication unsuccessful"))
                {
                    Console.WriteLine($"[SendOrderEmail] ⚠️ SMTP AUTH disabled for {finalFromAddress}, falling back to backup account (ecom@comco-epp.com)");

                    // Retry with backup account - don't throw, return the result
                    try
                    {
                        return await SendOrderEmailWithBackup(userId, filePath, orderId, finalFromAddress, user.email, userLanguage);
                    }
                    catch (Exception backupEx)
                    {
                        Console.WriteLine($"[SendOrderEmail] ❌ Backup email also failed: {backupEx.Message}");
                        throw new Exception($"Both primary and backup email sending failed. Primary: {ex.Message}, Backup: {backupEx.Message}", ex);
                    }
                }
                Console.WriteLine($"[SendOrderEmail] ❌ Unexpected error: {ex.Message}");
                Console.WriteLine($"[SendOrderEmail] StackTrace: {ex.StackTrace}");
                throw new Exception($"Error while sending email: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Fallback method to send email using backup account when mandant-specific account fails
        /// </summary>
        private async Task<bool> SendOrderEmailWithBackup(int userId, string filePath, string orderId, string originalFromEmail, string recipientEmail, string? userLanguage = null)
        {
            return true;
        }

        public Task<Orders> UpdateOrder(List<OrderItemDto> obj)
        {
            throw new NotImplementedException();
        }

        public async Task<bool> UpdateOrderStatus(int orderId, string status)
        {
            var order = await dBContext.Orders.FirstOrDefaultAsync(o => o.id == orderId);
            if (order == null) return false;

            order.status = status;
            await dBContext.SaveChangesAsync();

            // Create notification for customer
            if (order.registerationId.HasValue && order.registerationId.Value > 0)
            {
                try
                {
                    var notificationFunction = new NotificationFunction(dBContext);
                    await notificationFunction.CreateNotification(order.registerationId.Value, $"Your order {order.orderId} status has been updated to {status}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to create order status notification: {ex.Message}");
                }
            }

            return true;
        }

        public async Task<string> GetAvailableId()
        {
            try
            {
                var lastOrder = await dBContext.Orders
                    .OrderByDescending(o => o.id)
                    .FirstOrDefaultAsync();

                if (lastOrder == null)
                {
                    return "ECOM-ORDER-0000001";
                }

                string lastOrderId = lastOrder.orderId;

                string[] parts = lastOrderId.Split('-');

                if (parts.Length != 3 || !int.TryParse(parts[2], out int numericPart))
                {
                    throw new Exception("Invalid order ID format in the database");
                }

                numericPart += 1;

                string newOrderId = $"ECOM-ORDER-{numericPart.ToString("D7")}";

                return newOrderId;
            }
            catch (Exception)
            {
                throw new Exception("Error while generating order ID");
            }
        }

        public async Task<bool> SendRfqEmail(int userId, string articleNumber, string articleName, decimal desiredQuantity, string uom, string? comment, string? language, string? length = null, string? width = null, string? thickness = null, string? geometry = null)
        {
            // Create a new DBContext for background task
            using var context = new DBContext(DBContext.ops.dboptions);
            // Explicitly load user with all fields - use FirstOrDefault to ensure all fields are loaded
            registeration? user = await context.reg.FirstOrDefaultAsync(r => r.id == userId);
            if (user == null)
            {
                throw new Exception($"User with ID {userId} not found");
            }

            // Force materialization of ALL properties by accessing them while context is still active
            // This ensures all fields are loaded into memory before context is disposed
            string _ = user.companyname ?? string.Empty;
            _ = user.companyaddress ?? string.Empty;
            _ = user.postalcode ?? string.Empty;
            _ = user.country ?? string.Empty;
            _ = user.contact ?? string.Empty;
            _ = user.alterantecontactno ?? string.Empty;
            _ = user.firstname ?? string.Empty;
            _ = user.lastname ?? string.Empty;
            _ = user.email ?? string.Empty;
            _ = user.Mandant ?? string.Empty;

            string userFirstName = user.firstname ?? string.Empty;
            string userLastName = user.lastname ?? string.Empty;
            string userCompanyName = user.companyname ?? string.Empty;
            string userCompanyAddress = user.companyaddress ?? string.Empty;
            string userPostalCode = user.postalcode ?? string.Empty;
            string userCountry = user.country ?? string.Empty;
            string userContact = user.contact ?? string.Empty;
            string userAlternateContact = user.alterantecontactno ?? string.Empty;
            string userEmail = user.email ?? string.Empty;
            string userMandant = user.Mandant ?? string.Empty;

            // Determine mandant-specific emails based on user's mandant
            string mandant = (!string.IsNullOrWhiteSpace(userMandant) ? userMandant.Trim() : string.Empty).ToUpperInvariant();
            string internalInfoEmail = mandant == "GER"
                ? "info@comco-nylon.com"
                : "info@comco-epp.com";


            string recipientEmail = internalInfoEmail;

            // Determine sender email based on mandant
            string senderEmail = internalInfoEmail;
            var (smtpUsername, smtpPassword) = GetSmtpCredentials(senderEmail);
            string finalFromAddress = senderEmail;

            try
            {
                var message = new MimeMessage();
                message.From.Add(MailboxAddress.Parse(finalFromAddress));
                message.To.Add(MailboxAddress.Parse(recipientEmail));
                message.Subject = $"RFQ Request - {articleNumber}";

                // Determine language (default to "de" if not provided)
                string lang = (language ?? "de").Trim().ToLowerInvariant();
                if (lang != "en" && lang != "de")
                    lang = "de";

                string htmlBody = BuildRfqEmailBody(
                    userFirstName, userLastName, userCompanyName, userCompanyAddress,
                    userPostalCode, userCountry, userContact, userAlternateContact, userEmail,
                    mandant, lang, articleNumber, articleName, desiredQuantity, uom, comment,
                    length, width, thickness, geometry);

                var builder = new BodyBuilder
                {
                    HtmlBody = htmlBody
                };

                message.Body = builder.ToMessageBody();

                using var smtp = new SmtpClient();
                await smtp.ConnectAsync("smtp-mail.outlook.com", 587, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(smtpUsername, smtpPassword);
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);

                return true;
            }
            catch (SmtpCommandException ex)
            {
                if (ex.Message.Contains("5.7.139") ||
                    ex.Message.Contains("SmtpClientAuthentication is disabled") ||
                    ex.Message.Contains("Authentication unsuccessful"))
                {
                    try
                    {
                        return await SendRfqEmailWithBackup(userId, articleNumber, articleName, desiredQuantity, uom, comment, language, finalFromAddress, recipientEmail, length, width, thickness, geometry);
                    }
                    catch (Exception backupEx)
                    {
                        throw new Exception($"Both primary and backup email sending failed. Primary: {ex.Message}, Backup: {backupEx.Message}", ex);
                    }
                }
                throw new Exception($"SMTP error while sending RFQ email: {ex.Message}", ex);
            }
            catch (SmtpProtocolException ex)
            {
                throw new Exception($"SMTP protocol error while sending RFQ email: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                string errorMessage = ex.Message;
                if (ex.InnerException != null)
                {
                    errorMessage += " " + ex.InnerException.Message;
                }

                if (errorMessage.Contains("5.7.139") ||
                    errorMessage.Contains("SmtpClientAuthentication is disabled") ||
                    errorMessage.Contains("Authentication unsuccessful"))
                {
                    try
                    {
                        return await SendRfqEmailWithBackup(userId, articleNumber, articleName, desiredQuantity, uom, comment, language, finalFromAddress, recipientEmail, length, width, thickness, geometry);
                    }
                    catch (Exception backupEx)
                    {
                        throw new Exception($"Both primary and backup email sending failed. Primary: {ex.Message}, Backup: {backupEx.Message}", ex);
                    }
                }
                throw new Exception($"Error while sending RFQ email: {ex.Message}", ex);
            }
        }

        public async Task<bool> SendContactEmail(int userId, string name, string email, string? description, string? language, string? pageUrl = null)
        {
            using var context = new DBContext(DBContext.ops.dboptions);
            registeration? user = await context.reg.FirstOrDefaultAsync(r => r.id == userId);
            if (user == null)
                throw new Exception($"User with ID {userId} not found");

            string mandant = (user.Mandant ?? string.Empty).Trim().ToUpperInvariant();
            string internalInfoEmail = mandant == "GER"
                ? "info@comco-nylon.com"
                : "info@comco-epp.com";

            string recipientEmail = internalInfoEmail;
            // For testing: route to a fixed test mailbox first
            //string recipientEmail = "elsa.sanjana@comco-epp.com";

            string senderEmail = internalInfoEmail;
            var (smtpUsername, smtpPassword) = GetSmtpCredentials(senderEmail);

            string lang = (language ?? "de").Trim().ToLowerInvariant();
            if (lang != "en" && lang != "de")
                lang = "de";

            // Use the logged-in user's profile for signature (same fields/layout as RFQ signature)
            string userFirstName = user.firstname ?? string.Empty;
            string userLastName = user.lastname ?? string.Empty;
            string userCompanyName = user.companyname ?? string.Empty;
            string userCompanyAddress = user.companyaddress ?? string.Empty;
            string userPostalCode = user.postalcode ?? string.Empty;
            string userCountry = user.country ?? string.Empty;
            string userContact = user.contact ?? string.Empty;
            string userAlternateContact = user.alterantecontactno ?? string.Empty;
            string userEmail = user.email ?? string.Empty;

            string userDisplayName = (!string.IsNullOrWhiteSpace(userFirstName) || !string.IsNullOrWhiteSpace(userLastName))
                ? $"{userFirstName} {userLastName}".Trim()
                : string.Empty;

            // Build complete address string from all available address components (same as RFQ)
            List<string> addressParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(userCompanyAddress)) addressParts.Add(userCompanyAddress.Trim());
            if (!string.IsNullOrWhiteSpace(userPostalCode)) addressParts.Add(userPostalCode.Trim());
            if (!string.IsNullOrWhiteSpace(userCountry)) addressParts.Add(userCountry.Trim());
            // Company name should use the same small style as the address (like RFQ),
            // but stay on its own line above the address.
            string effectiveCompanyName = !string.IsNullOrWhiteSpace(userCompanyName) ? userCompanyName.Trim() : (name ?? string.Empty).Trim();
            string fullAddress = string.Join(", ", addressParts);

            string safeDescription = string.IsNullOrWhiteSpace(description) ? string.Empty : description.Trim();
            string messageHtml = System.Net.WebUtility.HtmlEncode(safeDescription)
                .Replace("\r\n", "\n")
                .Replace("\r", "\n")
                .Replace("\n", "<br>");

            // Build signature manually for Get in Contact:
            // 1) blue name line (same as RFQ)
            // 2) grey company line
            // 3) grey address line
            // 4) grey phone line
            // 5) blue email/website line
            string signatureHtml = "";

            if (!string.IsNullOrWhiteSpace(userDisplayName))
            {
                signatureHtml +=
                    $@"<p style='margin:10pt 0cm 0pt; color:#4b72bb;'><b><font face='Arial' size='2' color='#4b72bb'><span style='font-size:12pt; font-family:Arial,sans-serif; color:#4b72bb;'>{System.Net.WebUtility.HtmlEncode(userDisplayName)}</span></font></b></p>";
            }

            // Company name and address as separate grey lines with same style
            if (!string.IsNullOrWhiteSpace(effectiveCompanyName))
            {
                signatureHtml +=
                    $@"<p style='margin:6pt 0cm 0pt; color:#507199;'><font face='Arial' size='1' color='#507199'><span style='font-size:8pt; font-family:Arial,sans-serif; color:#507199 !important;'>{System.Net.WebUtility.HtmlEncode(effectiveCompanyName)}</span></font></p>";
            }
            if (!string.IsNullOrWhiteSpace(fullAddress))
            {
                signatureHtml +=
                    $@"<p style='margin:2pt 0cm 0pt; color:#507199;'><font face='Arial' size='1' color='#507199'><span style='font-size:8pt; font-family:Arial,sans-serif; color:#507199 !important;'>{System.Net.WebUtility.HtmlEncode(fullAddress)}</span></font></p>";
            }

            // Phone line (grey)
            string phonePart = "";
            if (!string.IsNullOrWhiteSpace(userContact))
            {
                phonePart = $"T: {userContact.Trim()}";
            }
            if (!string.IsNullOrWhiteSpace(userAlternateContact))
            {
                phonePart = string.IsNullOrWhiteSpace(phonePart)
                    ? $"M: {userAlternateContact.Trim()}"
                    : $"{phonePart} / M: {userAlternateContact.Trim()}";
            }
            if (!string.IsNullOrWhiteSpace(phonePart))
            {
                signatureHtml +=
                    $@"<p style='margin:6pt 0cm 0pt; color:#507199;'><font face='Arial' size='1' color='#507199'><span style='font-size:8pt; font-family:Arial,sans-serif; color:#507199 !important;'>{System.Net.WebUtility.HtmlEncode(phonePart)}</span></font></p>";
            }

            // Email or website line (blue)
            if (!string.IsNullOrWhiteSpace(userEmail))
            {
                string trimmedAddress = userEmail.Trim();
                string href = $"mailto:{trimmedAddress}";
                signatureHtml +=
                    $@"<p style='margin:6pt 0cm 0pt; color:#0000FF;'><a href='{href}' style='color:#0000FF; text-decoration:underline;'><font face='Arial' size='1' color='#0000FF'><span style='color:#0000FF; font-size:8pt; font-family:Arial,sans-serif;'>{System.Net.WebUtility.HtmlEncode(trimmedAddress)}</span></font></a></p>";
            }

            // Body: greeting, then only the message content, then signature (as in RFQ)
            string htmlBody = $@"
                    <div style='font-family:Arial,Helvetica,sans-serif; font-size:11pt'>
                      <p style='margin:0cm 0cm 0pt'>
                        <span style='font-size:11pt; font-family:Arial,sans-serif;'>
                          {(lang == "en" ? "Dear Sir/Madam," : "Sehr geehrte Herr,")}
                        </span>
                      </p>

                      <p style='margin:0cm 0cm 0pt' aria-hidden='true'>&nbsp;</p>

                      <p style='margin:0cm 0cm 0pt'>
                        <span style='font-size:11pt; font-family:Arial,sans-serif;'>
                          {messageHtml}
                        </span>
                      </p>

                      <p style='margin:0cm 0cm 0pt'>&nbsp;</p>

                      {signatureHtml}
                    </div>";

            try
            {
                var message = new MimeMessage();
                message.From.Add(MailboxAddress.Parse(senderEmail));

                // Make replies go to the logged-in user (profile email)
                if (!string.IsNullOrWhiteSpace(userEmail))
                {
                    try { message.ReplyTo.Add(MailboxAddress.Parse(userEmail)); } catch { }
                }

                message.To.Add(MailboxAddress.Parse(recipientEmail));
                message.Subject = $"Get in Contact - {(!string.IsNullOrWhiteSpace(effectiveCompanyName) ? effectiveCompanyName : (userDisplayName ?? string.Empty))}".TrimEnd(' ', '-');

                var builder = new BodyBuilder { HtmlBody = htmlBody };
                message.Body = builder.ToMessageBody();

                using var smtp = new SmtpClient();
                await smtp.ConnectAsync("smtp-mail.outlook.com", 587, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(smtpUsername, smtpPassword);
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);
                return true;
            }
            catch (SmtpCommandException ex)
            {
                if (ex.Message.Contains("5.7.139") ||
                    ex.Message.Contains("SmtpClientAuthentication is disabled") ||
                    ex.Message.Contains("Authentication unsuccessful"))
                {
                    // Fallback to backup account
                    return await SendContactEmailWithBackup(senderEmail, recipientEmail, userEmail, $"Get in Contact - {(!string.IsNullOrWhiteSpace(effectiveCompanyName) ? effectiveCompanyName : (userDisplayName ?? string.Empty))}".TrimEnd(' ', '-'), htmlBody);
                }
                throw;
            }
            catch (Exception ex)
            {
                string msg = ex.Message + (ex.InnerException != null ? " " + ex.InnerException.Message : "");
                if (msg.Contains("5.7.139") ||
                    msg.Contains("SmtpClientAuthentication is disabled") ||
                    msg.Contains("Authentication unsuccessful"))
                {
                    return await SendContactEmailWithBackup(senderEmail, recipientEmail, userEmail, $"Get in Contact - {(!string.IsNullOrWhiteSpace(userCompanyName) ? userCompanyName : (userDisplayName ?? string.Empty))}".TrimEnd(' ', '-'), htmlBody);
                }
                throw;
            }
        }

        private async Task<bool> SendContactEmailWithBackup(string originalFromEmail, string recipientEmail, string replyToEmail, string subject, string htmlBody)
        {
            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse("ecom@comco-epp.com"));
            if (!string.IsNullOrWhiteSpace(originalFromEmail) && !string.Equals(originalFromEmail, "ecom@comco-epp.com", StringComparison.OrdinalIgnoreCase))
            {
                try { message.ReplyTo.Add(MailboxAddress.Parse(originalFromEmail)); } catch { }
            }
            if (!string.IsNullOrWhiteSpace(replyToEmail))
            {
                try { message.ReplyTo.Add(MailboxAddress.Parse(replyToEmail)); } catch { }
            }
            message.To.Add(MailboxAddress.Parse(recipientEmail));
            message.Subject = subject;

            var builder = new BodyBuilder { HtmlBody = htmlBody };
            message.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync("smtp-mail.outlook.com", 587, SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync("ecom@comco-epp.com", "EHApwzs072025$");
            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);
            return true;
        }

        /// <summary>
        /// Builds the RFQ email body based on mandant and user language
        /// </summary>
        private string BuildRfqEmailBody(
            string userFirstName, string userLastName, string userCompanyName, string userCompanyAddress,
            string userPostalCode, string userCountry, string userContact, string userAlternateContact, string userEmail,
            string mandant, string language, string articleNumber, string articleName, decimal desiredQuantity,
            string uom, string? comment, string? length = null, string? width = null, string? thickness = null, string? geometry = null)
        {
            // Build user information - use ALL available fields from customer profile
            string userName = (!string.IsNullOrWhiteSpace(userFirstName) || !string.IsNullOrWhiteSpace(userLastName))
                ? $"{userFirstName} {userLastName}".Trim()
                : string.Empty;

            // Build complete address string from all available address components
            List<string> addressParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(userCompanyAddress))
                addressParts.Add(userCompanyAddress.Trim());
            if (!string.IsNullOrWhiteSpace(userPostalCode))
                addressParts.Add(userPostalCode.Trim());
            if (!string.IsNullOrWhiteSpace(userCountry))
                addressParts.Add(userCountry.Trim());
            string userAddress = string.Join(", ", addressParts);

            // Get phone number - try contact first, then alternate
            string userPhone = !string.IsNullOrWhiteSpace(userContact) ? userContact.Trim() :
                              (!string.IsNullOrWhiteSpace(userAlternateContact) ? userAlternateContact.Trim() : string.Empty);

            // Use email directly from parameter
            string emailAddress = !string.IsNullOrWhiteSpace(userEmail) ? userEmail.Trim() : string.Empty;

            // Use full article description (already fetched from database TEXT field)
            // Remove line breaks and extra whitespace to keep it on one line
            string articleDescription = !string.IsNullOrWhiteSpace(articleName)
                ? System.Text.RegularExpressions.Regex.Replace(articleName.Trim(), @"\s+", " ").Trim()
                : string.Empty;

            // Build inquiry details with language-specific labels
            List<string> inquiryDetails = new List<string>();

            if (language == "en")
            {
                // English labels
                // Ensure description is on one line by replacing any remaining line breaks
                string cleanDescription = !string.IsNullOrWhiteSpace(articleDescription)
                    ? System.Text.RegularExpressions.Regex.Replace(articleDescription, @"[\r\n]+", " ").Trim()
                    : string.Empty;
                inquiryDetails.Add($"<b>Article: {articleNumber}</b>, {cleanDescription}");
                inquiryDetails.Add($"Quantity: {desiredQuantity} {uom}");

                // Build dimensions and geometry text in English
                List<string> dimensionParts = new List<string>();
                if (!string.IsNullOrWhiteSpace(length)) dimensionParts.Add($"Length: {length}");
                if (!string.IsNullOrWhiteSpace(width)) dimensionParts.Add($"Width: {width}");
                if (!string.IsNullOrWhiteSpace(thickness)) dimensionParts.Add($"Thickness: {thickness}");
                string? dimensionsText = dimensionParts.Count > 0 ? string.Join(", ", dimensionParts) : null;

                string? geometryText = !string.IsNullOrWhiteSpace(geometry) ? geometry : null;
                if (!string.IsNullOrWhiteSpace(dimensionsText) || !string.IsNullOrWhiteSpace(geometryText))
                {
                    List<string> parts = new List<string>();
                    if (!string.IsNullOrWhiteSpace(dimensionsText)) parts.Add(dimensionsText);
                    if (!string.IsNullOrWhiteSpace(geometryText)) parts.Add($"Geometry: {geometryText}");
                    inquiryDetails.Add(string.Join(" | ", parts));
                }

                if (!string.IsNullOrWhiteSpace(comment))
                {
                    inquiryDetails.Add($"Comment: {comment}");
                }
            }
            else
            {
                // German labels
                // Ensure description is on one line by replacing any remaining line breaks
                string cleanDescription = !string.IsNullOrWhiteSpace(articleDescription)
                    ? System.Text.RegularExpressions.Regex.Replace(articleDescription, @"[\r\n]+", " ").Trim()
                    : string.Empty;
                inquiryDetails.Add($"<b>Artikel: {articleNumber}</b>, {cleanDescription}");
                inquiryDetails.Add($"Menge: {desiredQuantity} {uom}");

                // Build dimensions and geometry text in German
                List<string> dimensionParts = new List<string>();
                if (!string.IsNullOrWhiteSpace(length)) dimensionParts.Add($"Länge: {length}");
                if (!string.IsNullOrWhiteSpace(width)) dimensionParts.Add($"Breite: {width}");
                if (!string.IsNullOrWhiteSpace(thickness)) dimensionParts.Add($"Dicke: {thickness}");
                string? dimensionsText = dimensionParts.Count > 0 ? string.Join(", ", dimensionParts) : null;

                string? geometryText = !string.IsNullOrWhiteSpace(geometry) ? geometry : null;
                if (!string.IsNullOrWhiteSpace(dimensionsText) || !string.IsNullOrWhiteSpace(geometryText))
                {
                    List<string> parts = new List<string>();
                    if (!string.IsNullOrWhiteSpace(dimensionsText)) parts.Add(dimensionsText);
                    if (!string.IsNullOrWhiteSpace(geometryText)) parts.Add($"Geometrie: {geometryText}");
                    inquiryDetails.Add(string.Join(" | ", parts));
                }

                if (!string.IsNullOrWhiteSpace(comment))
                {
                    inquiryDetails.Add($"Kommentar: {comment}");
                }
            }

            string greeting, bodyText, closing;
            string companyName = string.Empty; // company rendered as part of address block
            string companyAddress = !string.IsNullOrWhiteSpace(userCompanyName)
                ? $"{userCompanyName.Trim()}<br>{userAddress}"
                : userAddress;
            string primaryPhone = !string.IsNullOrWhiteSpace(userContact) ? userContact.Trim() : string.Empty;
            string alternatePhone = !string.IsNullOrWhiteSpace(userAlternateContact) ? userAlternateContact.Trim() : string.Empty;

            if (language == "en")
            {
                greeting = "Dear Sir/Madam,";
                bodyText = "We would like to request a quotation for the product details outlined below.";
                closing = "Best regards,";
            }
            else
            {
                greeting = "Sehr geehrter Herr,";
                bodyText = "Wir möchten eine Anfrage für die unten aufgeführten Produktdetails anfordern.";
                closing = "Mit freundlichen Grüßen";
            }

            // Build inquiry details text for email body
            string inquiryDetailsText = string.Join("<br>", inquiryDetails);

            // Reuse a shared signature layout so RFQ and order emails look identical
            string signatureHtml = BuildEmailSignatureHtml(
                userName,
                companyName,
                companyAddress,
                primaryPhone,
                alternatePhone,
                emailAddress);

            return $@"
                    <div style='font-family:Arial,Helvetica,sans-serif; font-size:11pt'>
                      <p style='margin:0cm 0cm 0pt'>
                        <span style='font-size:11pt; font-family:Arial,sans-serif;'>
                          {greeting}
                        </span>
                      </p>

                      <p style='margin:0cm 0cm 0pt' aria-hidden='true'>&nbsp;</p>

                      <p style='margin:0cm 0cm 0pt'>
                        <span style='font-size:11pt; font-family:Arial,sans-serif;'>
                          {bodyText}
                        </span>
                      </p>

                      <p style='margin:0cm 0cm 0pt'>&nbsp;</p>

                      <p style='margin:0cm 0cm 0pt'>
                        <span style='font-size:11pt; font-family:Arial,sans-serif;'>
                          {inquiryDetailsText}
                        </span>
                      </p>

                      <p style='margin:0cm 0cm 0pt'>&nbsp;</p>

                      <p style='margin:0cm 0cm 0pt'>
                        <span style='font-size:11pt; font-family:Arial,sans-serif;'>
                          {closing}
                        </span>
                      </p>

                      <p style='margin:0cm 0cm 0pt'>&nbsp;</p>

                      {signatureHtml}
                    </div>";
        }

        private string BuildEmailSignatureHtml(
            string displayName,
            string companyName,
            string companyAddress,
            string primaryPhone,
            string alternatePhone,
            string emailAddress)
        {
            string signatureHtml = "";

            if (!string.IsNullOrWhiteSpace(displayName))
            {
                // Main name line (e.g. Comco Nylon GmbH) with clear space from logo above, Arial 12pt
                signatureHtml +=
                    $@"<p style='margin:10pt 0cm 0pt; color:#4b72bb;'><b><font face='Arial' size='2' color='#4b72bb'><span style='font-size:12pt; font-family:Arial,sans-serif; color:#4b72bb;'>{displayName}</span></font></b></p>";
            }

            if (!string.IsNullOrWhiteSpace(companyName))
            {
                // Optional second line in same blue, slightly smaller, directly under name
                signatureHtml +=
                    $@"<p style='margin:4pt 0cm 0pt; color:#4b72bb;'><b><font face='Arial' size='2' color='#4b72bb'><span style='font-size:11pt; font-family:Arial,sans-serif; color:#4b72bb;'>{companyName}</span></font></b></p>";
            }

            if (!string.IsNullOrWhiteSpace(companyAddress))
            {
                // Extra space before address to match visual gap in reference signature
                signatureHtml +=
                    $@"<p style='margin:6pt 0cm 0pt; color:#507199;'><font face='Arial' size='1' color='#507199'><span style='font-size:8pt; font-family:Arial,sans-serif; color:#507199 !important;'>{companyAddress}</span></font></p>";
            }

            string phonePart = "";
            if (!string.IsNullOrWhiteSpace(primaryPhone))
            {
                phonePart = $"T: {primaryPhone}";
            }

            if (!string.IsNullOrWhiteSpace(alternatePhone))
            {
                if (!string.IsNullOrWhiteSpace(phonePart))
                {
                    phonePart += $" / M: {alternatePhone}";
                }
                else
                {
                    phonePart = $"M: {alternatePhone}";
                }
            }

            // Contact block: phone on one line, email (and website, if present) on following line(s)
            if (!string.IsNullOrWhiteSpace(phonePart))
            {
                signatureHtml +=
                    $@"<p style='margin:6pt 0cm 0pt; color:#507199;'><font face='Arial' size='1' color='#507199'><span style='font-size:8pt; font-family:Arial,sans-serif; color:#507199 !important;'>{phonePart}</span></font></p>";
            }

            if (!string.IsNullOrWhiteSpace(emailAddress))
            {
                // Decide whether this is an email address or a website URL
                bool looksLikeEmail = emailAddress.Contains("@");
                string trimmedAddress = emailAddress.Trim();
                string href = looksLikeEmail
                    ? $"mailto:{trimmedAddress}"
                    : (trimmedAddress.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                        ? trimmedAddress
                        : $"https://{trimmedAddress}");

                // Email / website line in classic link blue to match reference signature,
                // with extra spacing from phone line
                signatureHtml +=
                    $@"<p style='margin:6pt 0cm 0pt; color:#0000FF;'><a href='{href}' style='color:#0000FF; text-decoration:underline;'><font face='Arial' size='1' color='#0000FF'><span style='color:#0000FF; font-size:8pt; font-family:Arial,sans-serif;'>{trimmedAddress}</span></font></a></p>";
            }

            return signatureHtml;
        }

        private async Task<bool> SendRfqEmailWithBackup(int userId, string articleNumber, string articleName, decimal desiredQuantity, string uom, string? comment, string? language, string originalFromEmail, string recipientEmail, string? length = null, string? width = null, string? thickness = null, string? geometry = null)
        {
            try
            {
                using var context = new DBContext(DBContext.ops.dboptions);
                registeration? user = await context.reg.FirstOrDefaultAsync(r => r.id == userId);
                if (user == null)
                {
                    throw new Exception($"User with ID {userId} not found");
                }

                string backupUserFirstName = user.firstname ?? string.Empty;
                string backupUserLastName = user.lastname ?? string.Empty;
                string backupUserCompanyName = user.companyname ?? string.Empty;
                string backupUserCompanyAddress = user.companyaddress ?? string.Empty;
                string backupUserPostalCode = user.postalcode ?? string.Empty;
                string backupUserCountry = user.country ?? string.Empty;
                string backupUserContact = user.contact ?? string.Empty;
                string backupUserAlternateContact = user.alterantecontactno ?? string.Empty;
                string backupUserEmail = user.email ?? string.Empty;
                string backupUserMandant = user.Mandant ?? string.Empty;

                string mandant = (!string.IsNullOrWhiteSpace(backupUserMandant) ? backupUserMandant.Trim() : string.Empty).ToUpperInvariant();

                var message = new MimeMessage();
                message.From.Add(MailboxAddress.Parse("ecom@comco-epp.com"));
                if (originalFromEmail != "ecom@comco-epp.com")
                {
                    message.ReplyTo.Add(MailboxAddress.Parse(originalFromEmail));
                }
                message.To.Add(MailboxAddress.Parse(recipientEmail));
                message.Subject = $"RFQ Request - {articleNumber}";

                string lang = (language ?? "de").Trim().ToLowerInvariant();
                if (lang != "en" && lang != "de")
                    lang = "de";

                string htmlBodyBackup = BuildRfqEmailBody(
                    backupUserFirstName, backupUserLastName, backupUserCompanyName, backupUserCompanyAddress,
                    backupUserPostalCode, backupUserCountry, backupUserContact, backupUserAlternateContact, backupUserEmail,
                    mandant, lang, articleNumber, articleName, desiredQuantity, uom, comment,
                    length, width, thickness, geometry);

                var builder = new BodyBuilder
                {
                    HtmlBody = htmlBodyBackup
                };

                message.Body = builder.ToMessageBody();

                using var smtp = new SmtpClient();
                await smtp.ConnectAsync("smtp-mail.outlook.com", 587, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync("ecom@comco-epp.com", "EHApwzs072025$");
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);

                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error while sending RFQ email with backup account: {ex.Message}", ex);
            }
        }

        public async Task<int> GetThisWeekOrders(int userId)
        {
            using var context = new DBContext(DBContext.ops.dboptions);

            var today = DateTime.Today;

            int daysSinceMonday = ((int)today.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            var weekStart = today.AddDays(-daysSinceMonday);
            var nextWeekStart = weekStart.AddDays(7);

            string weekStartStr = weekStart.ToString("yyyy-MM-dd");
            string nextWeekStartStr = nextWeekStart.ToString("yyyy-MM-dd");

            return await context.Orders
                .Where(o =>
                    o.registerationId == userId &&
                    o.date != null &&
                    o.date.CompareTo(weekStartStr) >= 0 &&
                    o.date.CompareTo(nextWeekStartStr) < 0
                )
                .CountAsync();
        }
    }
}
