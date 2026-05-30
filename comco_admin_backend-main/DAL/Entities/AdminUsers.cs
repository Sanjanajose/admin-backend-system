using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DAL.Entities
{
    [Index(nameof(name), IsUnique = true)]
    public class AdminUsers
    {
        public int id { get; set; }
        public string name { get; set; }
        [NotMapped]
        public string? email { get; set; }
        public string type { get; set; }
        [JsonIgnore]
        public string password { get; set; }
        public int RolesId { get; set; } // these are added
        public Roles? Roles { get; set; } // these are added
        [JsonIgnore]
        public ICollection<Logs>? Logs { get; set; }
        public ICollection<EmailLog>? EmailLogs { get; set; }


    }
}
