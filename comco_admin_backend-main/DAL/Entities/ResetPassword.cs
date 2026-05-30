using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class ResetPassword
    {
        [Key]
        public int id { get; set; }
        public string code { get; set; }
        public DateTime createdAt { get; set; }
        public int? registerationId { get; set; }
        public registeration? Registeration { get; set; }
    }
}
