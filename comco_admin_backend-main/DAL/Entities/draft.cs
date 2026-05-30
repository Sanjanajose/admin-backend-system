using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class draft
    {

        [Key]
        public int id { get; set; }
        public string date { get; set; }
        public string companyaddress { get; set; }
        public string delieveryadress { get; set; }
        public string requestno { get; set; }
        public string country { get; set; }
        public string city { get; set; }
        public string adress { get; set; }
        public string postalcode { get; set; }
        public string projectname { get; set; }
        public int? registerationId { get; set; }
        public registeration? Registeration { get; set; }
        public string? PaymentTermsCode { get; set; }
        public string? DeliveryTermsCode { get; set; }
        public string? PaymentTerms { get; set; }
        public string? DeliveryTerms { get; set; }

    }
}
