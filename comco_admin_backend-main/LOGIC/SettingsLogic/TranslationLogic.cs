using DAL.Entities;
using DAL.Interfaces;

namespace LOGIC.SettingsLogic
{
    public class TranslationLogic
    {
        private readonly ITranslation _repo;

        public TranslationLogic(ITranslation repo)
        {
            _repo = repo;
        }

        public Task<List<Translation>> GetAllAsync(string? languageCode = null) => _repo.GetAllAsync(languageCode);
        public Task<Translation?> GetAsync(string key, string language) => _repo.GetAsync(key, language);
        public Task<(int inserted, int updated)> UpsertManyAsync(IEnumerable<Translation> translations) => _repo.UpsertManyAsync(translations);
        public Task<Translation> UpsertAsync(Translation translation) => _repo.UpsertAsync(translation);
    }
}

