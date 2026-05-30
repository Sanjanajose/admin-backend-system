using COMCOWEBSHOP.DTOs;
using DAL.Entities;
using LOGIC.SettingsLogic;
using Microsoft.AspNetCore.Http;
using OfficeOpenXml;
using System.Collections.Generic;
using System.Linq;

namespace COMCOWEBSHOP.Services
{
    public class TranslationService : ITranslationService
    {
        private readonly TranslationLogic _logic;

        public TranslationService(TranslationLogic logic)
        {
            _logic = logic;
        }

        public async Task<ImportResultDto> ImportFromExcelAsync(IFormFile file, bool allowDuplicates = true)
        {
            if (file == null || file.Length == 0)
            {
                return new ImportResultDto
                {
                    Message = "No file provided",
                    Errors = new List<string> { "File is required" }
                };
            }

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var package = new ExcelPackage(stream);
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();
            if (worksheet == null)
            {
                return new ImportResultDto
                {
                    Message = "No worksheet found",
                    Errors = new List<string> { "The uploaded Excel file has no worksheets." }
                };
            }

            var headers = GetHeaderMap(worksheet);
            bool isWide = IsWideFormat(headers);
            bool isLong = IsLongFormat(headers);

            if (!isWide && !isLong)
            {
                return new ImportResultDto
                {
                    Message = "Invalid format",
                    Errors = new List<string> 
                    { 
                        "Could not detect a supported Excel format (wide or long).",
                        $"Found columns: {string.Join(", ", headers.Keys)}",
                        "Expected formats:",
                        "  - Wide: TranslationKey, English, German (optional: Category, Module)",
                        "  - Long: TranslationKey, LanguageCode (or Language), TranslationText (or Text) (optional: Category, Module)"
                    }
                };
            }

            var translations = new List<Translation>();
            var errors = new List<string>();

            if (isWide)
            {
                ParseWideFormat(worksheet, headers, translations, errors);
            }
            else
            {
                ParseLongFormat(worksheet, headers, translations, errors);
            }

            if (translations.Count == 0)
            {
                return new ImportResultDto
                {
                    Message = "No valid translations found",
                    Errors = errors.Count > 0 ? errors : new List<string> { "No translations could be parsed from the Excel file. Please check the format." }
                };
            }

            try
            {
                // If allowDuplicates is false, filter out translations that already exist
                if (!allowDuplicates)
                {
                    var existingTranslations = await _logic.GetAllAsync(null);
                    var existingKeys = new HashSet<string>(
                        existingTranslations.Select(t => $"{t.TranslationKey.Trim()}|{t.LanguageCode}"),
                        StringComparer.OrdinalIgnoreCase
                    );

                    var filteredTranslations = translations
                        .Where(t =>
                        {
                            var key = t.TranslationKey.Trim();
                            var lang = NormalizeLanguage(t.LanguageCode) ?? "en";
                            return !existingKeys.Contains($"{key}|{lang}");
                        })
                        .ToList();

                    if (filteredTranslations.Count < translations.Count)
                    {
                        int skipped = translations.Count - filteredTranslations.Count;
                        errors.Add($"{skipped} duplicate translation(s) skipped (allowDuplicates=false)");
                    }

                    translations = filteredTranslations;
                }

                var result = await _logic.UpsertManyAsync(translations);

                return new ImportResultDto
                {
                    Message = "Translations imported successfully",
                    Imported = result.inserted,
                    Updated = result.updated,
                    Errors = errors
                };
            }
            catch (Exception ex)
            {
                return new ImportResultDto
                {
                    Message = "Error saving translations to database",
                    Errors = new List<string> { ex.Message, ex.InnerException?.Message ?? "", ex.StackTrace ?? "" }
                };
            }
        }

        private static Dictionary<string, int> GetHeaderMap(ExcelWorksheet sheet)
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int col = 1;
            while (!string.IsNullOrWhiteSpace(sheet.Cells[1, col].Text))
            {
                map[sheet.Cells[1, col].Text.Trim()] = col;
                col++;
            }
            return map;
        }

        private static bool IsWideFormat(Dictionary<string, int> headers)
        {
            return headers.Keys.Any(h => h.Equals("TranslationKey", StringComparison.OrdinalIgnoreCase))
                   && (headers.Keys.Any(IsEnglishHeader) || headers.Keys.Any(IsGermanHeader));
        }

        private static bool IsLongFormat(Dictionary<string, int> headers)
        {
            // Check for TranslationKey (required)
            bool hasKey = headers.ContainsKey("TranslationKey");
            
            // Check for Language or LanguageCode
            bool hasLanguage = headers.ContainsKey("Language") || headers.ContainsKey("LanguageCode");
            
            // Check for Text or TranslationText
            bool hasText = headers.ContainsKey("Text") || headers.ContainsKey("TranslationText");
            
            return hasKey && hasLanguage && hasText;
        }

        private static void ParseWideFormat(ExcelWorksheet sheet, Dictionary<string, int> headers, List<Translation> translations, List<string> errors)
        {
            int keyCol = headers.First(h => h.Key.Equals("TranslationKey", StringComparison.OrdinalIgnoreCase)).Value;
            int? enCol = headers.Where(h => IsEnglishHeader(h.Key)).Select(h => h.Value).Cast<int?>().FirstOrDefault();
            int? deCol = headers.Where(h => IsGermanHeader(h.Key)).Select(h => h.Value).Cast<int?>().FirstOrDefault();
            int? categoryCol = headers.Where(h => IsCategoryHeader(h.Key)).Select(h => h.Value).Cast<int?>().FirstOrDefault();
            int? moduleCol = headers.Where(h => IsModuleHeader(h.Key)).Select(h => h.Value).Cast<int?>().FirstOrDefault();

            int maxRow = sheet.Dimension?.End.Row ?? 1000; // Default to 1000 if dimension is null
            int row = 2;
            while (row <= maxRow)
            {
                var keyCell = sheet.Cells[row, keyCol];
                if (keyCell.Value == null || string.IsNullOrWhiteSpace(keyCell.Text))
                {
                    row++;
                    continue; // Skip empty rows
                }

                var key = keyCell.Text.Trim();
                if (string.IsNullOrWhiteSpace(key))
                {
                    row++;
                    continue;
                }

                var category = categoryCol.HasValue ? sheet.Cells[row, categoryCol.Value].Text?.Trim() : null;
                var module = moduleCol.HasValue ? sheet.Cells[row, moduleCol.Value].Text?.Trim() : null;

                if (enCol.HasValue)
                {
                    var text = sheet.Cells[row, enCol.Value].Text?.Trim();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        translations.Add(new Translation
                        {
                            TranslationKey = key,
                            LanguageCode = "en",
                            TranslationText = text,
                            Category = category,
                            Module = module
                        });
                    }
                }

                if (deCol.HasValue)
                {
                    var text = sheet.Cells[row, deCol.Value].Text?.Trim();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        translations.Add(new Translation
                        {
                            TranslationKey = key,
                            LanguageCode = "de",
                            TranslationText = text,
                            Category = category,
                            Module = module
                        });
                    }
                }

                row++;
            }
        }

        private static void ParseLongFormat(ExcelWorksheet sheet, Dictionary<string, int> headers, List<Translation> translations, List<string> errors)
        {
            int keyCol = headers.First(h => h.Key.Equals("TranslationKey", StringComparison.OrdinalIgnoreCase)).Value;

            // Accept either Language or LanguageCode
            int langCol = headers.First(h =>
                    h.Key.Equals("Language", StringComparison.OrdinalIgnoreCase) ||
                    h.Key.Equals("LanguageCode", StringComparison.OrdinalIgnoreCase))
                .Value;

            // Accept either Text or TranslationText
            int textCol = headers.First(h =>
                    h.Key.Equals("Text", StringComparison.OrdinalIgnoreCase) ||
                    h.Key.Equals("TranslationText", StringComparison.OrdinalIgnoreCase))
                .Value;

            int? categoryCol = headers.Where(h => IsCategoryHeader(h.Key)).Select(h => h.Value).Cast<int?>().FirstOrDefault();
            int? moduleCol = headers.Where(h => IsModuleHeader(h.Key)).Select(h => h.Value).Cast<int?>().FirstOrDefault();

            int maxRow = sheet.Dimension?.End.Row ?? 1000;
            int row = 2;
            while (row <= maxRow)
            {
                var keyCell = sheet.Cells[row, keyCol];
                if (keyCell.Value == null || string.IsNullOrWhiteSpace(keyCell.Text))
                {
                    row++;
                    continue; // Skip empty rows
                }

                var key = keyCell.Text.Trim();
                var langRaw = sheet.Cells[row, langCol].Text?.Trim();
                var text = sheet.Cells[row, textCol].Text?.Trim();

                if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(langRaw) || string.IsNullOrWhiteSpace(text))
                {
                    errors.Add($"Row {row}: key/language/text is required.");
                    row++;
                    continue;
                }

                var lang = NormalizeLanguage(langRaw);
                if (lang == null)
                {
                    errors.Add($"Row {row}: Unsupported language '{langRaw}'.");
                    row++;
                    continue;
                }

                var category = categoryCol.HasValue ? sheet.Cells[row, categoryCol.Value].Text?.Trim() : null;
                var module = moduleCol.HasValue ? sheet.Cells[row, moduleCol.Value].Text?.Trim() : null;

                translations.Add(new Translation
                {
                    TranslationKey = key,
                    LanguageCode = lang,
                    TranslationText = text,
                    Category = category,
                    Module = module
                });

                row++;
            }
        }

        private static bool IsEnglishHeader(string header) =>
            header.Equals("English", StringComparison.OrdinalIgnoreCase) ||
            header.Equals("EN", StringComparison.OrdinalIgnoreCase) ||
            header.Equals("En", StringComparison.OrdinalIgnoreCase);

        private static bool IsGermanHeader(string header) =>
            header.Equals("German", StringComparison.OrdinalIgnoreCase) ||
            header.Equals("DE", StringComparison.OrdinalIgnoreCase) ||
            header.Equals("De", StringComparison.OrdinalIgnoreCase) ||
            header.Equals("Deutsch", StringComparison.OrdinalIgnoreCase);

        private static bool IsCategoryHeader(string header) =>
            header.Equals("Category", StringComparison.OrdinalIgnoreCase);

        private static bool IsModuleHeader(string header) =>
            header.Equals("Module", StringComparison.OrdinalIgnoreCase);

        private static string? NormalizeLanguage(string? lang)
        {
            if (string.IsNullOrWhiteSpace(lang)) return null;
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

