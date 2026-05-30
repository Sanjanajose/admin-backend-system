using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class Version
    {
        public string id { get; set; }
        public string? price { get; set; }
        public string? qty { get; set; }
        public string? shipmentdate { get; set; }
        public string? weight { get; set; }
        public float? partArea { get; set; }
        public float? partLength { get; set; }
        public float? partPrice { get; set; }
        public float? partQuantity { get; set; }
        public float? partTotalPrice { get; set; }
        public float? partWeight { get; set; }
        public float? partWidth { get; set; }
        public float? planingCost { get; set; }
        public string? planingMode { get; set; }
    }

    public class draftlist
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
        public int? width { get; set; }
        public int? thickness { get; set; }
        public int? length { get; set; }
        public string draftid { get; set; }
        public bool? isCombined { get; set; } = false;
        public bool? isCutToSize { get; set; } = false;
        public string? deliveryDate { get; set; }
        public List<Version>? versions { get; set; } = new List<Version>();
    }
}
