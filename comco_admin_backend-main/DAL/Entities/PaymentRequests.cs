using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class PaymentRequests
    {
        [Key]
        public int id { get; set; }
        public string PaymentIntentId { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public bool IsPaid { get; set; }
        public int? registerationId { get; set; }
        public registeration? Registeration { get; set; }
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
