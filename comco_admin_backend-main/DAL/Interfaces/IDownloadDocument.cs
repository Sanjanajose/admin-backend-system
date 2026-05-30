using DAL.Entities;
using System.Text.Json.Serialization;

namespace DAL.Interfaces
{

    public sealed class PriceListRequest
    {
        [JsonPropertyName("firma")]
        public string Firma { get; set; } = null!;

        [JsonPropertyName("customer")]
        public string Customer { get; set; } = null!;

        [JsonPropertyName("category")]
        public string Category { get; set; } = null!;

        // API sends these as strings, keep them as string
        [JsonPropertyName("surcharge")]
        public string Surcharge { get; set; } = null!;

        [JsonPropertyName("skonto")]
        public string Skonto { get; set; } = null!;

        [JsonPropertyName("pldate")]
        public string PlDate { get; set; } = null!;

        [JsonPropertyName("delivery_term_id")]
        public string DeliveryTermId { get; set; } = null!;

        [JsonPropertyName("payment_term_id")]
        public string PaymentTermId { get; set; } = null!;

        [JsonPropertyName("delivery_term")]
        public string DeliveryTerm { get; set; } = null!;

        [JsonPropertyName("extra_delivery_term")]
        public string ExtraDeliveryTerm { get; set; } = null!;

        [JsonPropertyName("payment_term")]
        public string PaymentTerm { get; set; } = null!;

        [JsonPropertyName("delivery_term_note")]
        public string DeliveryTermNote { get; set; } = null!;

        [JsonPropertyName("language")]
        public string Language { get; set; } = null!;

        [JsonPropertyName("materials")]
        public List<string> Materials { get; set; } = new();

        [JsonPropertyName("general_template")]
        public bool GeneralTemplate { get; set; }
    }

    public interface IDownloadDocument
    {
        Task<List<DownloadDocument>> GetAll();
        Task<DownloadDocument?> GetById(int id);
        Task<DownloadDocument> Add(DownloadDocument doc);
        Task<DownloadDocument?> Update(DownloadDocument doc);
        Task<bool> Delete(int id);
        
        // NEW: Filtering methods
        Task<List<DownloadDocument>> GetByScope(string? scope = null);
        Task<List<DownloadDocument>> GetByUserId(int? userId = null);
        Task<List<DownloadDocument>> GetByScopeAndUserId(string? scope = null, int? userId = null);
        Task<List<DownloadDocument>> GetDocumentsForUser(int currentUserId);

        Task<PriceListRequest?> GetPriceList(int currentUserId, string lang);
    }
}
