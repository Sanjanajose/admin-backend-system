using DAL.DataContext;
using DAL.Entities;
using DAL.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace DAL.Functions
{
    public class TranslationFunction : ITranslation
    {
        private readonly DBContext _context;

        public TranslationFunction(DBContext context)
        {
            _context = context;
        }

        public async Task<List<Translation>> GetAllAsync(string? languageCode = null)
        {
            var query = _context.Translations.AsQueryable();
            if (!string.IsNullOrWhiteSpace(languageCode))
            {
                var lang = NormalizeLang(languageCode);
                query = query.Where(t => t.LanguageCode == lang);
            }
            return await query.AsNoTracking()
                .OrderBy(t => t.TranslationKey)
                .ThenBy(t => t.LanguageCode)
                .ToListAsync();
        }

        public async Task<Translation?> GetAsync(string translationKey, string languageCode)
        {
            var key = translationKey.Trim();
            var lang = NormalizeLang(languageCode);
            return await _context.Translations
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.TranslationKey == key &&
                    t.LanguageCode == lang);
        }

        public async Task<(int inserted, int updated)> UpsertManyAsync(IEnumerable<Translation> translations)
        {
            var list = translations.ToList();
            if (list.Count == 0) return (0, 0);

            // Normalize all incoming translations first
            var normalizedList = list.Select(t => new
            {
                Original = t,
                Key = t.TranslationKey?.Trim() ?? string.Empty,
                Lang = NormalizeLang(t.LanguageCode)
            }).ToList();

            // Get all unique key+language combinations from incoming data
            var incomingKeyLangPairs = normalizedList
                .Select(t => new { t.Key, t.Lang })
                .Distinct()
                .ToList();

            // Build a list of all keys to query (for efficiency)
            var allKeys = incomingKeyLangPairs.Select(k => k.Key).Distinct().ToList();

            // Load existing translations that match any of the incoming keys
            var existing = await _context.Translations
                .Where(t => allKeys.Contains(t.TranslationKey))
                .ToListAsync();

            // Create a lookup dictionary for faster matching (case-insensitive)
            var existingLookup = existing.ToDictionary(
                t => $"{t.TranslationKey.Trim()}|{t.LanguageCode}",
                t => t,
                StringComparer.OrdinalIgnoreCase
            );

            int inserted = 0;
            int updated = 0;
            var processedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in normalizedList)
            {
                if (string.IsNullOrWhiteSpace(item.Key))
                {
                    continue; // Skip invalid entries
                }

                var lookupKey = $"{item.Key}|{item.Lang}";

                // Check if we've already processed this key+lang combination in this batch
                if (processedKeys.Contains(lookupKey))
                {
                    continue; // Skip duplicate within the same import batch
                }

                processedKeys.Add(lookupKey);

                if (existingLookup.TryGetValue(lookupKey, out var existingItem))
                {
                    // Update existing record
                    existingItem.TranslationText = item.Original.TranslationText;
                    existingItem.Category = item.Original.Category;
                    existingItem.Module = item.Original.Module;
                    existingItem.UpdatedAt = DateTime.UtcNow;
                    updated++;
                }
                else
                {
                    // Insert new record
                    var newTranslation = new Translation
                    {
                        TranslationKey = item.Key,
                        LanguageCode = item.Lang,
                        TranslationText = item.Original.TranslationText,
                        Category = item.Original.Category,
                        Module = item.Original.Module,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    _context.Translations.Add(newTranslation);
                    inserted++;
                }
            }

            await _context.SaveChangesAsync();
            return (inserted, updated);
        }

        public async Task<Translation> UpsertAsync(Translation translation)
        {
            var key = translation.TranslationKey.Trim();
            var lang = NormalizeLang(translation.LanguageCode);

            var existing = await _context.Translations
                .FirstOrDefaultAsync(t => t.TranslationKey == key && t.LanguageCode == lang);

            if (existing == null)
            {
                translation.TranslationKey = key;
                translation.LanguageCode = lang;
                translation.CreatedAt = DateTime.UtcNow;
                translation.UpdatedAt = DateTime.UtcNow;
                _context.Translations.Add(translation);
                await _context.SaveChangesAsync();
                return translation;
            }

            existing.TranslationText = translation.TranslationText;
            existing.Category = translation.Category;
            existing.Module = translation.Module;
            existing.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return existing;
        }

        private static string NormalizeLang(string lang)
        {
            var l = lang?.Trim().ToLowerInvariant() ?? "en";
            if (l is "en" or "english") return "en";
            if (l is "de" or "deutsch" or "german") return "de";
            return l;
        }
    }
}

