using COMCOWEBSHOP.DTOs;
using Microsoft.AspNetCore.Http;

namespace COMCOWEBSHOP.Services
{
    public interface ITranslationService
    {
        Task<ImportResultDto> ImportFromExcelAsync(IFormFile file, bool allowDuplicates = true);
    }
}

