using DAL.Entities;

namespace DAL.Interfaces
{
    public interface ITranslation
    {
        Task<List<Translation>> GetAllAsync(string? languageCode = null);
        Task<Translation?> GetAsync(string translationKey, string languageCode);
        Task<(int inserted, int updated)> UpsertManyAsync(IEnumerable<Translation> translations);
        Task<Translation> UpsertAsync(Translation translation);
    }
}

