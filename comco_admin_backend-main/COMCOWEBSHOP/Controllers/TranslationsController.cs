using COMCOWEBSHOP.DTOs;
using COMCOWEBSHOP.Services;
using DAL.Entities;
using LOGIC.SettingsLogic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace COMCOWEBSHOP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TranslationsController : ControllerBase
    {
        private readonly TranslationLogic _logic;
        private readonly ITranslationService _translationService;

        public TranslationsController(TranslationLogic logic, ITranslationService translationService)
        {
            _logic = logic;
            _translationService = translationService;
        }

        [HttpGet("GetAll")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll([FromQuery] string? language = "en")
        {
            try
            {
                var lang = NormalizeLanguage(language ?? "en");
                if (lang == null)
                {
                    return BadRequest(new { error = "Invalid language code. Use 'en' or 'de'" });
                }

                var translations = await _logic.GetAllAsync(lang);
                var response = translations.Select(t => new TranslationResponseDto
                {
                    STDTXT = t.TranslationKey,
                    TEXT = t.TranslationText,
                    SPRACHE = t.LanguageCode
                }).ToList();

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Error retrieving translations", message = ex.Message });
            }
        }

        [HttpGet("Get")]
        [AllowAnonymous]
        public async Task<IActionResult> Get([FromQuery] string key, [FromQuery] string? language = "en")
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return BadRequest("Translation key is required.");
            }

            var lang = NormalizeLanguage(language ?? "en");
            var translation = await _logic.GetAsync(key, lang);
            if (translation == null)
            {
                return NotFound();
            }

            return Ok(new TranslationResponseDto
            {
                STDTXT = translation.TranslationKey,
                TEXT = translation.TranslationText,
                SPRACHE = translation.LanguageCode
            });
        }

        [HttpPost("ImportExcel")]
        [Authorize]
        public async Task<IActionResult> ImportExcel([FromForm] IFormFile file, [FromForm] string? allowDuplicates = null, [FromQuery] string? allowDuplicatesQuery = null)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return BadRequest(new ImportResultDto
                    {
                        Message = "No file provided",
                        Errors = new List<string> { "File is required" }
                    });
                }

                // Parse allowDuplicates from form data or query parameter (defaults to true if not provided or "true")
                // Query parameter takes precedence if both are provided
                string? allowDupsValue = allowDuplicatesQuery ?? allowDuplicates;
                bool allowDups = allowDupsValue == null || 
                                string.IsNullOrWhiteSpace(allowDupsValue) || 
                                (bool.TryParse(allowDupsValue, out bool parsed) && parsed);

                var result = await _translationService.ImportFromExcelAsync(file, allowDups);
                if (result.Errors.Count > 0 && result.Imported == 0 && result.Updated == 0)
                {
                    return BadRequest(result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ImportResultDto
                {
                    Message = "Error importing translations",
                    Errors = new List<string> { ex.Message, ex.StackTrace ?? "" }
                });
            }
        }

        [HttpPost("Import")]
        [Authorize]
        public async Task<IActionResult> Import([FromBody] List<TranslationDto> translations)
        {
            if (translations == null || translations.Count == 0)
            {
                return BadRequest("No translations provided.");
            }

            var entities = new List<Translation>();
            var errors = new List<string>();

            int index = 0;
            foreach (var t in translations)
            {
                index++;
                if (string.IsNullOrWhiteSpace(t.TranslationKey))
                {
                    errors.Add($"Item {index}: TranslationKey is required.");
                    continue;
                }

                var lang = NormalizeLanguage(t.LanguageCode);
                if (lang == null)
                {
                    errors.Add($"Item {index}: Invalid language '{t.LanguageCode}'.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(t.TranslationText))
                {
                    errors.Add($"Item {index}: TranslationText is required.");
                    continue;
                }

                entities.Add(new Translation
                {
                    TranslationKey = t.TranslationKey.Trim(),
                    LanguageCode = lang,
                    TranslationText = t.TranslationText.Trim(),
                    Category = t.Category,
                    Module = t.Module
                });
            }

            if (entities.Count == 0)
            {
                return BadRequest(new { message = "No valid translations to import", errors });
            }

            var result = await _logic.UpsertManyAsync(entities);
            return Ok(new
            {
                message = "Translations imported successfully",
                imported = result.inserted,
                updated = result.updated,
                errors
            });
        }

        [HttpPut("Update")]
        [Authorize]
        public async Task<IActionResult> Update([FromBody] TranslationDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.TranslationKey))
            {
                return BadRequest("TranslationKey is required.");
            }

            var lang = NormalizeLanguage(dto.LanguageCode);
            if (lang == null)
            {
                return BadRequest("Invalid language code.");
            }

            if (string.IsNullOrWhiteSpace(dto.TranslationText))
            {
                return BadRequest("TranslationText is required.");
            }

            var entity = new Translation
            {
                TranslationKey = dto.TranslationKey.Trim(),
                LanguageCode = lang,
                TranslationText = dto.TranslationText.Trim(),
                Category = dto.Category,
                Module = dto.Module
            };

            var updated = await _logic.UpsertAsync(entity);
            return Ok(new
            {
                message = "Translation updated",
                translation = new TranslationResponseDto
                {
                    STDTXT = updated.TranslationKey,
                    TEXT = updated.TranslationText,
                    SPRACHE = updated.LanguageCode
                }
            });
        }

        private static string? NormalizeLanguage(string? lang)
        {
            if (string.IsNullOrWhiteSpace(lang)) return "en";
            var l = lang.Trim().ToLowerInvariant();
            return l switch
            {
                "en" or "english" => "en",
                "de" or "german" or "deutsch" => "de",
                _ => null
            };
        }
    }
}

