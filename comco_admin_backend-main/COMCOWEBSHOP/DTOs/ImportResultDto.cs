namespace COMCOWEBSHOP.DTOs
{
    public class ImportResultDto
    {
        public string Message { get; set; } = string.Empty;
        public int Imported { get; set; }
        public int Updated { get; set; }
        public List<string> Errors { get; set; } = new();
    }
}

