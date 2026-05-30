using System;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace DAL.Entities
{
    public class DownloadDocument
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string? FileNameEn { get; set; }
        public string? FilePathEn { get; set; }
        public string? FileNameDe { get; set; }
        public string? FilePathDe { get; set; }
        public string? TitleEn { get; set; }
        public string? TitleDe { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public int UploadedBy { get; set; }
        
        [MaxLength(10)]
        public string DocumentScope { get; set; } = "global"; // 'global' or 'user'
        
        [ForeignKey(nameof(User))]
        public int? UserId { get; set; } // NULL for global, user ID for user-specific
        public virtual Companies? User { get; set; }
    }
}
