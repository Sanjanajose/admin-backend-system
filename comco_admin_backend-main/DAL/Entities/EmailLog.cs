using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class EmailLog
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }
        public string ToEmail { get; set; }
        public string? Subject { get; set; }
        public string? Body { get; set; }
        public DateTime SentOn { get; set; }
        public string Status { get; set; } // e.g., "Pending", "Sent", "Failed"
        public string? ErrorMessage { get; set; } // nullable
        public int AdminUsersId { get; set; }
    }
}





