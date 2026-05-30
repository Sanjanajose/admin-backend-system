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

    public class CompanyUpdateDTO
    {
        public int id { get; set; }
        public string purchasevolume { get; set; }
        public string productrequired { get; set; }
        public string materialpurchased { get; set; }
        public string orderrate { get; set; }
        public string frameworksagreement { get; set; }
        public string industries { get; set; }
        public string keymanager { get; set; }
        public string country { get; set; }
        public string vatno { get; set; }
        public string firmanumber { get; set; }
        public string companyname { get; set; }
        public string companyaddress { get; set; }
        public string postalcode { get; set; }
        public string? Mandant { get; set; }
        public string? PriceGroup { get; set; } 
        public bool vatverified { get; set; }
        public int? UpdatedBy { get; set; }
        public string? Language { get; set; }
    }
    public class Companies
    {

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        public string purchasevolume { get; set; }
        public string productrequired { get; set; }
        public string materialpurchased { get; set; }
        public string orderrate { get; set; }
        public string frameworksagreement { get; set; }
        public string industries { get; set; }
        public string keymanager { get; set; }
        public string country { get; set; }
        public string vatno { get; set; }
        public string firmanumber { get; set; }
        public string companyname { get; set; }
        public string companyaddress { get; set; }
        public string postalcode { get; set; }
        public string? Mandant { get; set; }
        public string? PriceGroup { get; set; }
        public DateTime? CreatedOn { get; set; }
        public DateTime? LastUpdatedOn { get; set; }
        public bool? vatverified { get; set; } = false;

        [ForeignKey(nameof(CreatedByUser))]
        public int? CreatedBy { get; set; }
        public AdminUsers? CreatedByUser { get; set; }

        [ForeignKey(nameof(UpdatedByUser))]
        public int? UpdatedBy { get; set; }
        public AdminUsers? UpdatedByUser { get; set; }

        [ForeignKey(nameof(MainAddressReg))]
        public int? MainAddress { get; set; }
        [JsonIgnore]
        public registeration? MainAddressReg { get; set; }
        public string? Language { get; set; }

    }
}
