namespace COMCOWEBSHOP.Services
{
    public interface IPaymentDeliveryTermsService
    {
        Task<(string? PaymentTermsCode, string? DeliveryTermsCode)> GetFirmaDefaultsAsync(string? firmanumber);
        Task<string?> ResolvePaymentTermsAsync(string? paymentTermsCode, string? language = "en");
        Task<string?> ResolveDeliveryTermsAsync(string? deliveryTermsCode, string? language = "en");
        Task<(string? PaymentTerms, string? DeliveryTerms)> GetResolvedTermsAsync(string? firmanumber, string? language = "en");
        
        /// <summary>
        /// Gets DELIVERY_TERM_NOTE from ANP_PL_CUSTOMERS table for cart display
        /// </summary>
        Task<string?> GetDeliveryTermNoteAsync(string? firmanumber);
        
        /// <summary>
        /// Gets payment term, combined delivery terms (DELIVERY_TERM + EXTRA_DELIVERY_TERM),
        /// and DELIVERY_TERM_NOTE from ANP_PL_CUSTOMERS table for PDFs.
        /// CombinedDeliveryTerms: "(DELIVERY_TERM) EXTRA_DELIVERY_TERM" (e.g., "(FCA) ab Werk Fachbach,verpackt")
        /// DeliveryTermNote: separate note text that should be shown in its own field/line.
        /// </summary>
        Task<(string? PaymentTerm, string? CombinedDeliveryTerms, string? DeliveryTermNote)> GetTermsForPdfAsync(string? firmanumber, string? mandant, string? lang);
        Task<(string? PaymentTerm, string? DeliveryTerm, string? ExtraDeliveryTerm, string? DeliveryTermNote)> GetTermsForPriceList(string? firmanumber, string? mandant, string? lang);

    }
}

