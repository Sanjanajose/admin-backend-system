using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class articles
    {
       

        [Key] 
        public string id { get; set; }
        public string Name { get; set; }
        public string Articlenumber { get; set; }
        public string Colour { get; set; }
        public string? LeadTime { get; set; }
        public string Moq { get; set; }
        public string Tags { get; set; }
        public string Length { get; set; }
        public string Thickness { get; set; }
        public string Width { get; set; }
        public string VariantSku { get; set; }
        public string VariantWeight { get; set; }
        public string CeppCurrentStock { get; set; }
        public string CnyCurrentStock { get; set; }
        public string CeppActualStock { get; set; }
        public string CnyActualStock { get; set; }
        public string VariantWeightUnit { get; set; }
        public string CustomsCode { get; set; }
        public string Price { get; set; }
        public string Text { get; set; }
    }
}
