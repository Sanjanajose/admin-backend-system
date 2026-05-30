using COMCOWEBSHOP.Services;
using DAL.DataContext;
using DAL.Entities;
using DAL.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace DAL.Functions
{
    public class DownloadDocumentFunction : IDownloadDocument
    {
        private readonly DBContext _context;
        private readonly AppConfiguration _configuration;
        private readonly IPaymentDeliveryTermsService _paymentDeliveryTermsService;

        public DownloadDocumentFunction(DBContext context, IPaymentDeliveryTermsService paymentDeliveryTermsService)
        {
            AppConfiguration config = new AppConfiguration();
            _context = context;
            _configuration = config;
            _paymentDeliveryTermsService = paymentDeliveryTermsService;
        }

        public async Task<List<DownloadDocument>> GetAll()
        {
            return await _context.DownloadDocuments
                .OrderByDescending(x => x.UploadedAt)
                .ToListAsync();
        }

        public async Task<DownloadDocument?> GetById(int id)
        {
            return await _context.DownloadDocuments.FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<DownloadDocument> Add(DownloadDocument doc)
        {
            _context.DownloadDocuments.Add(doc);
            await _context.SaveChangesAsync();
            return doc;
        }

        public async Task<DownloadDocument?> Update(DownloadDocument doc)
        {
            var existing = await _context.DownloadDocuments.FindAsync(doc.Id);
            if (existing == null) return null;

            existing.FileName = doc.FileName;
            existing.FilePath = doc.FilePath;
            existing.FileNameEn = doc.FileNameEn;
            existing.FilePathEn = doc.FilePathEn;
            existing.FileNameDe = doc.FileNameDe;
            existing.FilePathDe = doc.FilePathDe;
            existing.Title = doc.Title;
            existing.TitleEn = doc.TitleEn;
            existing.TitleDe = doc.TitleDe;
            existing.DocumentScope = doc.DocumentScope;
            existing.UserId = doc.UserId;

            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> Delete(int id)
        {
            var record = await _context.DownloadDocuments.FindAsync(id);
            if (record == null) return false;

            _context.DownloadDocuments.Remove(record);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<DownloadDocument>> GetByScope(string? scope = null)
        {
            var query = _context.DownloadDocuments.AsQueryable();

            if (!string.IsNullOrWhiteSpace(scope))
            {
                query = query.Where(d => d.DocumentScope == scope);
            }

            return await query.OrderByDescending(x => x.UploadedAt).ToListAsync();
        }

        public async Task<List<DownloadDocument>> GetByUserId(int? userId = null)
        {
            var query = _context.DownloadDocuments.AsQueryable();

            if (userId.HasValue)
            {
                query = query.Where(d => d.UserId == userId.Value);
            }

            return await query.OrderByDescending(x => x.UploadedAt).ToListAsync();
        }

        public async Task<List<DownloadDocument>> GetByScopeAndUserId(string? scope = null, int? userId = null)
        {
            var query = _context.DownloadDocuments.AsQueryable();

            if (!string.IsNullOrWhiteSpace(scope))
            {
                query = query.Where(d => d.DocumentScope == scope);
            }

            if (userId.HasValue)
            {
                query = query.Where(d => d.UserId == userId.Value);
            }

            return await query.OrderByDescending(x => x.UploadedAt).ToListAsync();
        }

        public async Task<List<DownloadDocument>> GetDocumentsForUser(int currentUserId)
        {

            registeration? reg = await _context.reg.FindAsync(currentUserId);
            if (reg == null)
                throw new Exception("Address not found");
           
            Companies? Company = await _context.Companies.FindAsync(reg.CompanyId);
            if (Company != null)
            {
                var firma = Company.firmanumber;
                var name = Company.companyname;
                if (firma != null)
                {
                    try
                    {
                        var connString = _configuration.externalconnectionstring;
                        using var conn = new SqlConnection(connString);
                        using var cmd = new SqlCommand(
                            "SELECT [CATEGORY] FROM [ANP_PL_CUSTOMERS] WHERE [CUSTOMER] = @customer",
                            conn
                        );
                        cmd.Parameters.AddWithValue("@customer", firma);
                        await conn.OpenAsync();
                        var result = await cmd.ExecuteScalarAsync();
                        if (result != null && result != DBNull.Value)
                        {
                            DownloadDocument priceList = new DownloadDocument
                            {
                                Id = 0,
                                FileName = "PriceList",
                                FileNameDe = $"Price List - {name}",
                                FileNameEn = $"PriceList - {name}",
                                FilePath = "/documents/pricelist.pdf",
                                FilePathDe = "/GetPricelist?lang=de",
                                FilePathEn = "/GetPricelist?lang=en",
                                TitleDe = $"Preisliste - {name}",
                                TitleEn = $"Price List - {name}",
                                Title = "Price List",
                                UploadedAt = DateTime.UtcNow,
                                UploadedBy = 1,
                                DocumentScope = "priceList"
                            };

                            List<DownloadDocument> documents = await _context.DownloadDocuments
                                .Where(d =>
                                    d.DocumentScope == "global" ||
                                    (d.DocumentScope == "user" && d.UserId == currentUserId)
                                )
                                .OrderByDescending(x => x.UploadedAt)
                                .ToListAsync();

                            documents.Insert(0, priceList);

                            return documents;
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(
                            $"Failed to fetch firma details for {firma}: {ex.Message}"
                        );
                    }
                }
            }


            return await _context.DownloadDocuments
                .Where(d =>
                    d.DocumentScope == "global" ||
                    (d.DocumentScope == "user" && d.UserId == currentUserId)
                )
                .OrderByDescending(x => x.UploadedAt)
                .ToListAsync();
        }

        public async Task<PriceListRequest?> GetPriceList(int currentUserId, string lang)
        {
            registeration? reg = await _context.reg.FindAsync(currentUserId);
            if (reg == null)
                throw new Exception("Address not found");

            Companies? Company = await _context.Companies.FindAsync(reg.CompanyId);
            if (Company != null)
            {
                var firma = Company.firmanumber;
                var name = Company.companyname;
                if (firma != null)
                {
                    try
                    {
                        var connString = _configuration.externalconnectionstring;
                        using var conn = new SqlConnection(connString);
                        await conn.OpenAsync();

                        // Load materials dynamically (ordered by SORT_ORDER)
                        var materials = new List<string>();
                        using (var matCmd = new SqlCommand(
                            "SELECT [MATERIAL] FROM [ANP_PL_MATERIALS] ORDER BY [SORT_ORDER] ASC",
                            conn))
                        using (var matReader = await matCmd.ExecuteReaderAsync())
                        {
                            while (await matReader.ReadAsync())
                            {
                                var m = matReader["MATERIAL"]?.ToString();
                                if (!string.IsNullOrWhiteSpace(m))
                                    materials.Add(m);
                            }
                        }

                        using var cmd = new SqlCommand(
                            "SELECT * FROM [ANP_PL_CUSTOMERS] WHERE [CUSTOMER] = @customer",
                            conn
                        );
                        cmd.Parameters.AddWithValue("@customer", firma);
                        var result = await cmd.ExecuteScalarAsync();
                        if (result != null && result != DBNull.Value)
                        {
                            using var reader = await cmd.ExecuteReaderAsync();
                            while (await reader.ReadAsync())
                            {
                                var (paymentTerm, deliveryTerm, extraDeliveryTerm, deliveryTermNote) = await _paymentDeliveryTermsService.GetTermsForPriceList(firma, Company.Mandant, lang);

                                PriceListRequest request = new PriceListRequest
                                {
                                    Firma = firma,
                                    Customer = reader["CUSTOMER_NAME"].ToString() ?? "",
                                    Category = reader["CATEGORY"].ToString() ?? "",
                                    Surcharge = reader["SURCHARGE"].ToString() ?? "",
                                    Skonto = reader["SKONTO"].ToString() ?? "",
                                    PlDate = DateTime.Now.ToString("MM/dd/yyyy"),
                                    DeliveryTermId = reader["DELIVERY_TERM_ID"].ToString() ?? "",
                                    PaymentTermId = reader["PAYMENT_TERM_ID"].ToString() ?? "",
                                    DeliveryTerm = deliveryTerm ?? "",
                                    ExtraDeliveryTerm = extraDeliveryTerm ?? "",
                                    PaymentTerm = paymentTerm ?? "",
                                    DeliveryTermNote = deliveryTermNote ?? "",
                                    Language = lang == "de" ? "German" : "English",
                                    Materials = materials,
                                    GeneralTemplate = false
                                };

                                return request;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(
                            $"Failed to fetch firma details for {firma}: {ex.Message}"
                        );
                    }
                }
            }


            return null;
        }
    }
}
