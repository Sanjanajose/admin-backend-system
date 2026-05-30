using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class Orders
    {
        [Key]
        public int id { get; set; }
        public string orderId { get; set; }
        public string date { get; set; }
        public string delieveryadress { get; set; }
        public string file { get; set; }
        public string status { get; set; }
        public decimal? net { get; set; }
        public decimal? tax { get; set; }
        public decimal total { get; set; }
        public int? registerationId { get; set; }
        public registeration? Registeration { get; set; }
        public string? CustomerOrderNo { get; set; }
        public string? PaymentTermsCode { get; set; }
        public string? DeliveryTermsCode { get; set; }
        public string? PaymentTerms { get; set; }
        public string? DeliveryTerms { get; set; }

    }
}
