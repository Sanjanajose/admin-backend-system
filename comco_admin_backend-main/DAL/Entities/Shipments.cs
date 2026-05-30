using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class Shipments
    {
        [Key]
        public int id { get; set; }
        public DateTime? date { get; set; }
        public decimal cost { get; set; }
        public int OrdersId { get; set; }
        [JsonIgnore]
        public Orders? Orders { get; set; }
    }
}
