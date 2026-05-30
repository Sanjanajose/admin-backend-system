using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class Part
    {
        public decimal? partWidth { get; set; }
        public decimal? partLength { get; set; }
        public int? partQuantity { get; set; }
        public decimal? partArea { get; set; }
        public decimal? partWeight { get; set; }
        public decimal? partPrice { get; set; }
        public decimal? partTotalPrice { get; set; }
        public string? planingMode { get; set; } = "none";
        public decimal? planingCost { get; set; }
    }

    public class OrderItems
    {
        [Key]
        public int id { get; set; }
        public string articlenumber { get; set; }
        public string name { get; set; }
        public string pricekg { get; set; }
        public string singleprice { get; set; }
        public string totalprice { get; set; }
        public string weight { get; set; }
        public string totalweight { get; set; }
        public string qty { get; set; }
        public bool? isCutToSize { get; set; } = false;
        public List<Part>? Parts { get; set; } = new List<Part>();
        public int OrdersId { get; set; }
        [JsonIgnore]
        public Orders? Orders { get; set; }
        public int ShipmentsId { get; set; }
        public Shipments? Shipments { get; set; }
    }
}
