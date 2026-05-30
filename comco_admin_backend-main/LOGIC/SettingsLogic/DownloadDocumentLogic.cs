using DAL.Entities;
using DAL.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LOGIC.SettingsLogic
{
    public class DownloadDocumentLogic
    {
        private readonly IDownloadDocument _repo;

        public DownloadDocumentLogic(IDownloadDocument repo)
        {
            _repo = repo;
        }

        public Task<List<DownloadDocument>> GetAll() => _repo.GetAll();
        public Task<DownloadDocument?> GetById(int id) => _repo.GetById(id);
        public Task<DownloadDocument> Add(DownloadDocument doc) => _repo.Add(doc);
        public Task<DownloadDocument?> Update(DownloadDocument doc) => _repo.Update(doc);
        public Task<bool> Delete(int id) => _repo.Delete(id);
        
        // NEW: Filtering methods
        public Task<List<DownloadDocument>> GetByScope(string? scope = null) => _repo.GetByScope(scope);
        public Task<List<DownloadDocument>> GetByUserId(int? userId = null) => _repo.GetByUserId(userId);
        public Task<List<DownloadDocument>> GetByScopeAndUserId(string? scope = null, int? userId = null) => _repo.GetByScopeAndUserId(scope, userId);
        public Task<List<DownloadDocument>> GetDocumentsForUser(int currentUserId) => _repo.GetDocumentsForUser(currentUserId);
        public Task<PriceListRequest?> GetPriceList(int currentUserId, string lang) => _repo.GetPriceList(currentUserId, lang);
    }
}
