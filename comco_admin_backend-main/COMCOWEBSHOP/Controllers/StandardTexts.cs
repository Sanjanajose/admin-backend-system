using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Linq;

namespace COMCOWEBSHOP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [EnableCors]
    public class StandardTexts : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public StandardTexts(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [Route("GetAllStandardTexts")]
        [HttpGet]
        public async Task<IActionResult> GetAllStandardTexts([FromQuery] string? language = null)
        {
            string connectionString = _configuration.GetConnectionString("ExternalDb");

            // Query with optional language filter; normalize column names to uppercase for frontend compatibility
            string query = "SELECT stdtxt AS STDTXT, text AS TEXT, sprache AS SPRACHE FROM stdtxt";
            var parameters = new List<SqlParameter>();
            
            if (!string.IsNullOrWhiteSpace(language))
            {
                query += " WHERE sprache = @Language";
                parameters.Add(new SqlParameter("@Language", language.ToLowerInvariant()));
            }

            var standardTexts = new List<Dictionary<string, object?>>();

            try
            {
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(query, conn))
                {
                    if (parameters.Count > 0)
                    {
                        cmd.Parameters.AddRange(parameters.ToArray());
                    }

                    await conn.OpenAsync();
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        // Since we're using SELECT with aliases, columns are in order: STDTXT, TEXT, SPRACHE
                        // Use indices 0, 1, 2 directly for reliability
                        while (await reader.ReadAsync())
                        {
                            var textEntry = new Dictionary<string, object?>
                            {
                                ["STDTXT"] = reader.IsDBNull(0) ? null : reader.GetString(0),
                                ["TEXT"] = reader.IsDBNull(1) ? null : reader.GetString(1),
                                ["SPRACHE"] = reader.IsDBNull(2) ? null : reader.GetString(2)
                            };

                            standardTexts.Add(textEntry);
                        }
                    }
                }

                return Ok(standardTexts);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Error retrieving standard texts", message = ex.Message });
            }
        }

        /// <summary>
        /// Get article translations from ARTIKELLNG (AP+)
        /// Optional: filter by language code via ?language=en or ?language=de
        /// </summary>
        [Route("GetArticleTranslations")]
        [HttpGet]
        public async Task<IActionResult> GetArticleTranslations([FromQuery] string? language = null)
        {
            string connectionString = _configuration.GetConnectionString("ExternalDb");

            var translations = new List<Dictionary<string, object?>>();

            // Build base query with optional language filter
            string query = @"
                SELECT
                    ARTIKEL,
                    SPRACHE,
                    NAME,
                    TEXT,
                    MANDANT,
                    INSDATE,
                    UPDDATE
                FROM ARTIKELLNG
            ";

            var parameters = new List<SqlParameter>();
            if (!string.IsNullOrWhiteSpace(language))
            {
                query += " WHERE SPRACHE = @Language";
                parameters.Add(new SqlParameter("@Language", language));
            }

            try
            {
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(query, conn))
                {
                    if (parameters.Count > 0)
                    {
                        cmd.Parameters.AddRange(parameters.ToArray());
                    }

                    await conn.OpenAsync();
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var entry = new Dictionary<string, object?>();

                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                string columnName = reader.GetName(i);
                                object? value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                                entry[columnName] = value?.ToString();
                            }

                            translations.Add(entry);
                        }
                    }
                }

                return Ok(translations);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Error retrieving article translations", message = ex.Message });
            }
        }
    }
}

