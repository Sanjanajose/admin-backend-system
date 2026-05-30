using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace COMCOWEBSHOP.Services
{
    public class PaymentDeliveryTermsService : IPaymentDeliveryTermsService
    {
        private readonly string _apPlusConnectionString;
        private readonly ILogger<PaymentDeliveryTermsService>? _logger;

        public PaymentDeliveryTermsService(
            IConfiguration configuration,
            ILogger<PaymentDeliveryTermsService>? logger = null)
        {
            // Use ExternalDb connection string (same as AP+ database)
            _apPlusConnectionString = configuration.GetConnectionString("ExternalDb");
            _logger = logger;
        }

        /// <summary>
        /// Gets payment and delivery terms codes from AP+ FIRMA table based on firmanumber
        /// </summary>
        public async Task<(string? PaymentTermsCode, string? DeliveryTermsCode)> GetFirmaDefaultsAsync(string? firmanumber)
        {
            if (string.IsNullOrWhiteSpace(firmanumber))
            {
                _logger?.LogWarning("Firmanumber is null or empty, returning null defaults");
                return (null, null);
            }

            try
            {
                Console.WriteLine($"[GetFirmaDefaultsAsync] Starting lookup for firmanumber: '{firmanumber}'");
                var connStrPreview = _apPlusConnectionString != null && _apPlusConnectionString.Length > 50
                    ? _apPlusConnectionString.Substring(0, 50) + "..."
                    : _apPlusConnectionString ?? "NULL";
                Console.WriteLine($"[GetFirmaDefaultsAsync] Connection string: {connStrPreview}");

                using var connection = new SqlConnection(_apPlusConnectionString);
                await connection.OpenAsync();
                Console.WriteLine($"[GetFirmaDefaultsAsync] Connected to AP+ database successfully");

                // Query FIRMA table for payment and delivery terms codes
                var trimmedFirma = firmanumber.Trim();

                var sql = @"
                    SELECT TOP 1 
                        FIRMA,
                        BED_ZAHLUNG AS PaymentTermsCode,
                        BED_LIEFER AS DeliveryTermsCode
                    FROM FIRMA 
                    WHERE LTRIM(RTRIM(CAST(FIRMA AS NVARCHAR(50)))) = @Firmanumber";

                Console.WriteLine($"[GetFirmaDefaultsAsync] Executing query with firmanumber: '{trimmedFirma}'");

                var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@Firmanumber", trimmedFirma);

                using (command)
                {
                    using var reader = await command.ExecuteReaderAsync();
                    if (await reader.ReadAsync())
                    {
                        var foundFirma = reader["FIRMA"]?.ToString();
                        var paymentCode = reader["PaymentTermsCode"]?.ToString();
                        var deliveryCode = reader["DeliveryTermsCode"]?.ToString();

                        Console.WriteLine($"[GetFirmaDefaultsAsync] Found FIRMA record: FIRMA={foundFirma}, PaymentCode={paymentCode ?? "NULL"}, DeliveryCode={deliveryCode ?? "NULL"}");
                        _logger?.LogInformation($"FIRMA lookup for {firmanumber}: Found FIRMA={foundFirma}, PaymentCode={paymentCode ?? "NULL"}, DeliveryCode={deliveryCode ?? "NULL"}");

                        // Return codes even if they're NULL - let the caller decide what to do
                        return (paymentCode, deliveryCode);
                    }
                    else
                    {
                        Console.WriteLine($"[GetFirmaDefaultsAsync] No FIRMA record found for firmanumber: '{firmanumber}'");
                        _logger?.LogWarning($"No FIRMA record found for firmanumber: {firmanumber}");
                        return (null, null);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetFirmaDefaultsAsync] ERROR: {ex.Message}");
                Console.WriteLine($"[GetFirmaDefaultsAsync] StackTrace: {ex.StackTrace}");
                _logger?.LogError(ex, $"Error fetching FIRMA defaults for firmanumber: {firmanumber}");
                return (null, null);
            }
        }

        /// <summary>
        /// Resolves payment terms code to text from AP+ ZAHLUNGSBEDINGUNGLNG table
        /// </summary>
        public async Task<string?> ResolvePaymentTermsAsync(string? paymentTermsCode, string? language = "en")
        {
            if (string.IsNullOrWhiteSpace(paymentTermsCode))
            {
                return null;
            }

            try
            {
                using var connection = new SqlConnection(_apPlusConnectionString);
                await connection.OpenAsync();

                var sql = @"
                    SELECT TOP 1 TEXT
                    FROM ZAHLUNGSBEDINGUNGLNG
                    WHERE ZAHLUNGSBEDINGUNG = @PaymentTermsCode
                      AND (SPRACHE = @Language OR SPRACHE IS NULL)
                    ORDER BY CASE WHEN SPRACHE = @Language THEN 0 ELSE 1 END";

                var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@PaymentTermsCode", paymentTermsCode);
                command.Parameters.AddWithValue("@Language", language ?? "en");

                using (command)
                {
                    var result = await command.ExecuteScalarAsync();
                    if (result != null && result != DBNull.Value)
                    {
                        var resolvedText = result.ToString();
                        Console.WriteLine($"[ResolvePaymentTermsAsync] Resolved '{paymentTermsCode}' to '{resolvedText}'");
                        return resolvedText;
                    }
                }

                // Fallback: try to get German text from ZAHLUNGSBEDINGUNG table if available
                var fallbackSql = @"
                    SELECT TOP 1 TEXT
                    FROM ZAHLUNGSBEDINGUNG
                    WHERE ZAHLUNGSBEDINGUNG = @PaymentTermsCode";

                var fallbackCommand = new SqlCommand(fallbackSql, connection);
                fallbackCommand.Parameters.AddWithValue("@PaymentTermsCode", paymentTermsCode);

                using (fallbackCommand)
                {
                    var fallbackResult = await fallbackCommand.ExecuteScalarAsync();
                    if (fallbackResult != null && fallbackResult != DBNull.Value)
                    {
                        var fallbackText = fallbackResult.ToString();
                        Console.WriteLine($"[ResolvePaymentTermsAsync] Fallback resolved '{paymentTermsCode}' to '{fallbackText}'");
                        return fallbackText;
                    }
                }

                Console.WriteLine($"[ResolvePaymentTermsAsync] No translation found for payment terms code: '{paymentTermsCode}'");
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ResolvePaymentTermsAsync] ERROR resolving payment terms '{paymentTermsCode}': {ex.Message}");
                _logger?.LogError(ex, $"Error resolving payment terms for code: {paymentTermsCode}");
                return null;
            }
        }

        /// <summary>
        /// Resolves delivery terms code to text from AP+ STDTXT table
        /// </summary>
        public async Task<string?> ResolveDeliveryTermsAsync(string? deliveryTermsCode, string? language = "en")
        {
            if (string.IsNullOrWhiteSpace(deliveryTermsCode))
            {
                return null;
            }

            try
            {
                using var connection = new SqlConnection(_apPlusConnectionString);
                await connection.OpenAsync();

                // Handle comma-separated delivery codes (e.g., "VERPACKT,EXW")
                if (deliveryTermsCode.Contains(','))
                {
                    var codes = deliveryTermsCode.Split(new[] { ',' }, StringSplitOptions.TrimEntries);
                    var resolvedParts = new List<string>();

                    foreach (var code in codes)
                    {
                        if (!string.IsNullOrWhiteSpace(code))
                        {
                            var resolved = await ResolveSingleDeliveryCodeAsync(code.Trim(), language, connection);
                            if (!string.IsNullOrWhiteSpace(resolved))
                            {
                                resolvedParts.Add(resolved);
                            }
                        }
                    }

                    if (resolvedParts.Any())
                    {
                        var combined = string.Join(", ", resolvedParts);
                        Console.WriteLine($"[ResolveDeliveryTermsAsync] Resolved '{deliveryTermsCode}' to '{combined}'");
                        return combined;
                    }
                }

                // Single code resolution
                var resolvedText = await ResolveSingleDeliveryCodeAsync(deliveryTermsCode, language, connection);
                if (!string.IsNullOrWhiteSpace(resolvedText))
                {
                    Console.WriteLine($"[ResolveDeliveryTermsAsync] Resolved '{deliveryTermsCode}' to '{resolvedText}'");
                    return resolvedText;
                }

                Console.WriteLine($"[ResolveDeliveryTermsAsync] No translation found for delivery terms code: '{deliveryTermsCode}'");
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ResolveDeliveryTermsAsync] ERROR resolving delivery terms '{deliveryTermsCode}': {ex.Message}");
                _logger?.LogError(ex, $"Error resolving delivery terms for code: {deliveryTermsCode}");
                return null;
            }
        }

        private async Task<string?> ResolveSingleDeliveryCodeAsync(string code, string? language, SqlConnection connection)
        {
            var sql = @"
                SELECT TOP 1 TEXT
                FROM STDTXT
                WHERE STDTXT = @DeliveryTermsCode
                  AND MARK = 'LB'
                  AND (SPRACHE = @Language OR SPRACHE IS NULL)
                ORDER BY CASE WHEN SPRACHE = @Language THEN 0 ELSE 1 END";

            var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@DeliveryTermsCode", code);
            command.Parameters.AddWithValue("@Language", language ?? "en");

            using (command)
            {
                var result = await command.ExecuteScalarAsync();
                if (result != null && result != DBNull.Value)
                {
                    return result.ToString();
                }
            }

            return null;
        }

        /// <summary>
        /// Gets resolved payment and delivery terms for a firmanumber
        /// </summary>
        public async Task<(string? PaymentTerms, string? DeliveryTerms)> GetResolvedTermsAsync(string? firmanumber, string? language = "en")
        {
            if (string.IsNullOrWhiteSpace(firmanumber))
            {
                _logger?.LogWarning("Firmanumber is null or empty, returning null terms");
                return (null, null);
            }

            try
            {
                // First, get the codes from FIRMA
                var (paymentCode, deliveryCode) = await GetFirmaDefaultsAsync(firmanumber);

                // Then resolve the codes to text
                var paymentTerms = paymentCode != null
                    ? await ResolvePaymentTermsAsync(paymentCode, language)
                    : null;

                var deliveryTerms = deliveryCode != null
                    ? await ResolveDeliveryTermsAsync(deliveryCode, language)
                    : null;

                Console.WriteLine($"[GetResolvedTermsAsync] For firmanumber '{firmanumber}': PaymentTerms={paymentTerms ?? "NULL"}, DeliveryTerms={deliveryTerms ?? "NULL"}");
                _logger?.LogInformation($"Resolved terms for {firmanumber}: PaymentTerms={paymentTerms ?? "NULL"}, DeliveryTerms={deliveryTerms ?? "NULL"}");

                return (paymentTerms, deliveryTerms);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetResolvedTermsAsync] ERROR: {ex.Message}");
                Console.WriteLine($"[GetResolvedTermsAsync] StackTrace: {ex.StackTrace}");
                _logger?.LogError(ex, $"Error fetching resolved terms for firmanumber: {firmanumber}");
                return (null, null);
            }
        }

        /// <summary>
        /// Gets DELIVERY_TERM_NOTE from ANP_PL_CUSTOMERS table for cart display
        /// </summary>
        public async Task<string?> GetDeliveryTermNoteAsync(string? firmanumber)
        {
            if (string.IsNullOrWhiteSpace(firmanumber))
            {
                _logger?.LogWarning("Firmanumber is null or empty, returning null delivery term note");
                return null;
            }

            try
            {
                Console.WriteLine($"[GetDeliveryTermNoteAsync] Fetching delivery term note from ANP_PL_CUSTOMERS, firmanumber: '{firmanumber}'");

                using var connection = new SqlConnection(_apPlusConnectionString);
                await connection.OpenAsync();

                var trimmedFirma = firmanumber.Trim();

                var sql = @"
                    SELECT TOP 1 
                        DELIVERY_TERM_NOTE AS DeliveryTermNote
                    FROM ANP_PL_CUSTOMERS 
                    WHERE LTRIM(RTRIM(CAST(CUSTOMER AS NVARCHAR(50)))) = @Firmanumber";

                var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@Firmanumber", trimmedFirma);

                using (command)
                {
                    using var reader = await command.ExecuteReaderAsync();
                    if (await reader.ReadAsync())
                    {
                        var deliveryTermNote = reader["DeliveryTermNote"]?.ToString();
                        Console.WriteLine($"[GetDeliveryTermNoteAsync] Found delivery term note: {deliveryTermNote ?? "NULL"}");
                        return deliveryTermNote;
                    }
                    else
                    {
                        Console.WriteLine($"[GetDeliveryTermNoteAsync] No ANP_PL_CUSTOMERS record found for firmanumber: '{firmanumber}'");
                        return null;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetDeliveryTermNoteAsync] ERROR: {ex.Message}");
                _logger?.LogError(ex, $"Error fetching delivery term note from ANP_PL_CUSTOMERS (firmanumber: {firmanumber})");
                return null;
            }
        }


        private async Task<(string? PaymentTerm, string? DeliveryTerm, string? ExtraDeliveryTerm, string? DeliveryTermNote)> GetTerms(string? firmanumber, string? mandant, string? lang)
        {
            if (string.IsNullOrWhiteSpace(firmanumber))
            {
                _logger?.LogWarning("Firmanumber is null or empty, returning null terms for PDF");
                return (null, null, null, null);
            }

            if (string.IsNullOrWhiteSpace(mandant))
            {
                _logger?.LogWarning("Mandant is null or empty, returning null terms for PDF");
                return (null, null, null, null);
            }

            var normalizedLanguage = lang ?? "en";
            var isGerman = normalizedLanguage == "de";

            try
            {
                using var connection = new SqlConnection(_apPlusConnectionString);
                await connection.OpenAsync();

                var trimmedFirma = firmanumber.Trim();
                var trimmedMandant = mandant.Trim();

                // 1) Read STDTXT + ZAHLUNGSBEDINGUNG from STDTXTLINK
                const string stdtxtLinkSql = @"
                SELECT TOP (1)
                STDTXT,
                ZAHLUNGSBEDINGUNG
                FROM STDTXTLINK
                WHERE LTRIM(RTRIM(CAST(FIRMA AS NVARCHAR(50)))) = @Firmanumber
                AND MANDANT = @Mandant";

                string? stdtxtRaw = null;
                string? zahlungsbedingungCode = null;

                await using (var command = new SqlCommand(stdtxtLinkSql, connection))
                {
                    command.Parameters.AddWithValue("@Firmanumber", trimmedFirma);
                    command.Parameters.AddWithValue("@Mandant", trimmedMandant);

                    await using var reader = await command.ExecuteReaderAsync();
                    if (await reader.ReadAsync())
                    {
                        stdtxtRaw = reader["STDTXT"]?.ToString()?.Trim();
                        zahlungsbedingungCode = reader["ZAHLUNGSBEDINGUNG"]?.ToString()?.Trim();
                    }
                }

                if (string.IsNullOrWhiteSpace(stdtxtRaw) && string.IsNullOrWhiteSpace(zahlungsbedingungCode))
                {
                    _logger?.LogWarning("No STDTXTLINK record found for PDF (firmanumber: {Firmanumber}, mandant: {Mandant})", trimmedFirma, trimmedMandant);
                    return (null, null, null, null);
                }

                // 2) Split STDTXT by comma
                var stdtxtTokens = (stdtxtRaw ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();


                // 3) Resolve token texts from STDTXT by language
                var tokenTextMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                if (stdtxtTokens.Count > 0)
                {
                    var parameterNames = new List<string>();
                    var textSql = new StringBuilder(@"
                SELECT STDTXT, [TEXT]
                FROM STDTXT
                WHERE SPRACHE = @Language
                  AND STDTXT IN (");

                    for (int i = 0; i < stdtxtTokens.Count; i++)
                    {
                        var paramName = $"@p{i}";
                        parameterNames.Add(paramName);
                        textSql.Append(i == 0 ? paramName : $", {paramName}");
                    }

                    textSql.Append(")");

                    await using var textCommand = new SqlCommand(textSql.ToString(), connection);
                    textCommand.Parameters.AddWithValue("@Language", normalizedLanguage);

                    for (int i = 0; i < stdtxtTokens.Count; i++)
                    {
                        textCommand.Parameters.AddWithValue(parameterNames[i], stdtxtTokens[i]);
                    }

                    await using var textReader = await textCommand.ExecuteReaderAsync();
                    while (await textReader.ReadAsync())
                    {
                        var code = textReader["STDTXT"]?.ToString()?.Trim();
                        var text = textReader["TEXT"]?.ToString()?.Trim();

                        if (!string.IsNullOrWhiteSpace(code) && !string.IsNullOrWhiteSpace(text))
                        {
                            tokenTextMap[code] = text;
                        }
                    }
                }

                var deliveryTermNoteToken = stdtxtTokens
                  .FirstOrDefault(x =>
                  x.StartsWith("kg-", StringComparison.OrdinalIgnoreCase) ||
                  x.StartsWith("ww-", StringComparison.OrdinalIgnoreCase));

                string? deliveryTermNote = null;
                if (!string.IsNullOrWhiteSpace(deliveryTermNoteToken))
                {
                    tokenTextMap.TryGetValue(deliveryTermNoteToken, out deliveryTermNote);
                    deliveryTermNote ??= deliveryTermNoteToken;
                }

                // 4) Build combinedDeliveryTerms
                // First part: FCA / EXW
                var incotermToken = stdtxtTokens.FirstOrDefault(x =>
                    x.Equals("FCA", StringComparison.OrdinalIgnoreCase) ||
                    x.Equals("EXW", StringComparison.OrdinalIgnoreCase));

                // Second part: packaging term
                var packagingToken = stdtxtTokens.FirstOrDefault(x =>
                    x.Equals("VERPACKT", StringComparison.OrdinalIgnoreCase) ||
                    x.Equals("PACKED", StringComparison.OrdinalIgnoreCase) ||
                    x.Equals("UNPACKED", StringComparison.OrdinalIgnoreCase) ||
                    x.Equals("VER_GEW", StringComparison.OrdinalIgnoreCase));

                string? incotermText = null;
                string? packagingText = null;

                if (!string.IsNullOrWhiteSpace(incotermToken))
                {
                    tokenTextMap.TryGetValue(incotermToken, out incotermText);
                    incotermText ??= incotermToken;
                }

                if (!string.IsNullOrWhiteSpace(packagingToken))
                {
                    tokenTextMap.TryGetValue(packagingToken, out packagingText);
                    packagingText ??= packagingToken;
                }

                string? combinedDeliveryTerms = null;
                if (!string.IsNullOrWhiteSpace(incotermText) && !string.IsNullOrWhiteSpace(packagingText))
                {
                    combinedDeliveryTerms = $"{incotermText}, {packagingText}";
                }
                else if (!string.IsNullOrWhiteSpace(incotermText))
                {
                    combinedDeliveryTerms = incotermText;
                }
                else if (!string.IsNullOrWhiteSpace(packagingText))
                {
                    combinedDeliveryTerms = packagingText;
                }

                // 5) Resolve payment term text
                string? paymentTerm = null;
                if (!string.IsNullOrWhiteSpace(zahlungsbedingungCode))
                {
                    if (isGerman)
                    {
                        const string germanPaymentSql = @"
                        SELECT TOP (1) [TEXT]
                        FROM ZAHLUNGSBEDINGUNG
                        WHERE ZAHLUNGSBEDINGUNG = @Zahlungsbedingung";

                        await using var paymentCommand = new SqlCommand(germanPaymentSql, connection);
                        paymentCommand.Parameters.AddWithValue("@Zahlungsbedingung", zahlungsbedingungCode);

                        var paymentObj = await paymentCommand.ExecuteScalarAsync();
                        paymentTerm = paymentObj?.ToString()?.Trim();
                    }
                    else
                    {
                        const string englishPaymentSql = @"
                        SELECT TOP (1) [TEXT]
                        FROM ZAHLUNGSBEDINGUNGLNG
                        WHERE ZAHLUNGSBEDINGUNG = @Zahlungsbedingung
                          AND MANDANT = @Mandant";

                        await using (var paymentCommand = new SqlCommand(englishPaymentSql, connection))
                        {
                            paymentCommand.Parameters.AddWithValue("@Zahlungsbedingung", zahlungsbedingungCode);
                            paymentCommand.Parameters.AddWithValue("@Mandant", trimmedMandant);

                            var paymentObj = await paymentCommand.ExecuteScalarAsync();
                            paymentTerm = paymentObj?.ToString()?.Trim();
                        }

                        // fallback to German if English text is missing
                        if (string.IsNullOrWhiteSpace(paymentTerm))
                        {
                            const string germanFallbackSql = @"
                            SELECT TOP (1) [TEXT]
                            FROM ZAHLUNGSBEDINGUNG
                            WHERE ZAHLUNGSBEDINGUNG = @Zahlungsbedingung";

                            await using var fallbackCommand = new SqlCommand(germanFallbackSql, connection);
                            fallbackCommand.Parameters.AddWithValue("@Zahlungsbedingung", zahlungsbedingungCode);

                            var fallbackObj = await fallbackCommand.ExecuteScalarAsync();
                            paymentTerm = fallbackObj?.ToString()?.Trim();
                        }
                    }
                }

                _logger?.LogInformation(
                    "PDF terms resolved for firmanumber {Firmanumber}, mandant {Mandant}, language {Language}: PaymentTerm={PaymentTerm}, CombinedDeliveryTerms={CombinedDeliveryTerms}, DeliveryTermNote={DeliveryTermNote}, RawSTDTXT={RawSTDTXT}, Zahlungsbedingung={Zahlungsbedingung}",
                    trimmedFirma,
                    trimmedMandant,
                    normalizedLanguage,
                    paymentTerm ?? "NULL",
                    combinedDeliveryTerms ?? "NULL",
                    deliveryTermNote ?? "NULL",
                    stdtxtRaw ?? "NULL",
                    zahlungsbedingungCode ?? "NULL");

                paymentTerm = CleanHtml(paymentTerm);
                incotermText = CleanHtml(incotermText);
                packagingText = CleanHtml(packagingText);
                deliveryTermNote = CleanHtml(deliveryTermNote);

                return (paymentTerm, incotermText, packagingText, deliveryTermNote);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex,
                    "Error fetching PDF terms using STDTXTLINK/STDTXT/ZAHLUNGSBEDINGUNG for firmanumber {Firmanumber}, mandant {Mandant}, language de",
                    firmanumber, mandant);

                return (null, null, null, null);
            }
        }
        
        public async Task<(string? PaymentTerm, string? CombinedDeliveryTerms, string? DeliveryTermNote)> GetTermsForPdfAsync(string? firmanumber, string? mandant, string? lang)
        {
            var (paymentTerm, incotermText, packagingText, deliveryTermNote) = await GetTerms(firmanumber, mandant, lang);

            string? combinedDeliveryTerms = null;
            if (!string.IsNullOrWhiteSpace(incotermText) && !string.IsNullOrWhiteSpace(packagingText))
            {
                combinedDeliveryTerms = $"{incotermText}, {packagingText}";
            }
            else if (!string.IsNullOrWhiteSpace(incotermText))
            {
                combinedDeliveryTerms = incotermText;
            }
            else if (!string.IsNullOrWhiteSpace(packagingText))
            {
                combinedDeliveryTerms = packagingText;
            }

            return (paymentTerm, combinedDeliveryTerms, deliveryTermNote);
        }

        public async Task<(string? PaymentTerm, string? DeliveryTerm, string? ExtraDeliveryTerm, string? DeliveryTermNote)> GetTermsForPriceList(string? firmanumber, string? mandant, string? lang)
        {
            var (paymentTerm, incotermText, packagingText, deliveryTermNote) = await GetTerms(firmanumber, mandant, lang);
            return (paymentTerm, incotermText, packagingText, deliveryTermNote);
        }

        private static string? CleanHtml(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            // Remove HTML tags
            var noHtml = Regex.Replace(input, "<.*?>", string.Empty);

            // Decode HTML entities (e.g. &nbsp;, &amp;)
            var decoded = WebUtility.HtmlDecode(noHtml);

            return decoded.Trim();
        }
    }
}
