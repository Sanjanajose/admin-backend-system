using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace DAL.Entities
{
    public class registeration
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
        public string firstname { get; set; }
        public string lastname { get; set; }
        public string contact { get; set; }
        public string alterantecontactno { get; set; }
        public string email { get; set; }
        [JsonIgnore]
        public string password { get; set; }
        public string usertype { get; set; }
        public bool ispublished { get; set; }
        public bool isdisabled { get; set; }
        public string? EmailStatusJson { get; set; }
        public Dictionary<string, bool> EmailStatus
        {
            get => string.IsNullOrEmpty(EmailStatusJson)
                ? new Dictionary<string, bool>()
                : JsonSerializer.Deserialize<Dictionary<string, bool>>(EmailStatusJson);
        }
        public DateTime? CreatedOn { get; set; }
        public DateTime? LastUpdatedOn { get; set; }
        public bool? vatverified { get; set; } = false;
        public bool FreeOfShipping { get; set; } = false;
        [ForeignKey(nameof(CreatedByUser))]
        public int? CreatedBy { get; set; }
        public AdminUsers? CreatedByUser { get; set; }

        [ForeignKey(nameof(UpdatedByUser))]
        public int? UpdatedBy { get; set; }
        public AdminUsers? UpdatedByUser { get; set; }

        [JsonIgnore]
        public ICollection<Logs>? Logs { get; set; }

        [ForeignKey(nameof(Company))]
        public int? CompanyId { get; set; }
        public Companies? Company { get; set; }
        public string? Language { get; set; }

    }

    public class regDTO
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
        public string firstname { get; set; }
        public string lastname { get; set; }
        public string contact { get; set; }
        public string alterantecontactno { get; set; }
        public string email { get; set; }
        public string? password { get; set; }
        public string usertype { get; set; }
        public bool ispublished { get; set; }
        public bool isdisabled { get; set; }
        public string? EmailStatusJson { get; set; }
        public Dictionary<string, bool> EmailStatus
        {
            get => string.IsNullOrEmpty(EmailStatusJson)
                ? new Dictionary<string, bool>()
                : JsonSerializer.Deserialize<Dictionary<string, bool>>(EmailStatusJson);
        }
        public DateTime? CreatedOn { get; set; }
        public DateTime? LastUpdatedOn { get; set; }
        public bool? vatverified { get; set; } = false;
        public bool FreeOfShipping { get; set; } = false;

        public int? companyid { get; set; }
        public int? userid { get; set; }
        public string? Language { get; set; }
    }
}
