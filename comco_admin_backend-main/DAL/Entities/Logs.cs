using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class Logs
    {
        [Key]
        public int Id { get; set; }

        public int? AdminUsersId { get; set; }  // Nullable for regular users
        public AdminUsers? AdminUsers { get; set; }

        public int? UserId { get; set; }  // Nullable for admin users - used for regular users (registeration)
        public registeration? RegUsers { get; set; }

        public string Loggable { get; set; }
        public int LoggableId { get; set; }
        public string ActionType { get; set; }
        public string Message { get; set; }
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
