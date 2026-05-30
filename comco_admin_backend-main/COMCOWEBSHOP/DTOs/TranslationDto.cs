namespace COMCOWEBSHOP.DTOs
{
    public class TranslationDto
    {
        public string TranslationKey { get; set; } = string.Empty;
        public string LanguageCode { get; set; } = "en";
        public string TranslationText { get; set; } = string.Empty;
        public string? Category { get; set; }
        public string? Module { get; set; }
    }
}

