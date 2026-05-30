using DAL.Entities;
using LOGIC.SettingsLogic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DAL.Interfaces;
using DAL.DataContext;
using Microsoft.EntityFrameworkCore;

namespace COMCOWEBSHOP.Controllers
{
    public class UploadDocumentDto
    {
        public IFormFile? FileEn { get; set; }
        public IFormFile? FileDe { get; set; }
        public string? FileNameEn { get; set; }
        public string? FileNameDe { get; set; }
        public string? TitleEn { get; set; }
        public string? TitleDe { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? UserId { get; set; }
    }

    public class UpdateDocumentDto
    {
        public IFormFile? FileEn { get; set; }
        public IFormFile? FileDe { get; set; }
        public string? FileNameEn { get; set; }
        public string? FileNameDe { get; set; }
        public string? Title { get; set; }
        public string? TitleEn { get; set; }
        public string? TitleDe { get; set; }
        public int? UserId { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class DownloadDocumentController : ControllerBase
    {
        private readonly DownloadDocumentLogic _logic;
        private readonly IPriceListService _priceListService;
        private readonly string _downloadsFolder;
        private readonly DBContext _context;

        public DownloadDocumentController(DownloadDocumentLogic logic, IPriceListService priceListService, DBContext context)
        {
            _logic = logic;
            // Use relative path like Orders does
            _downloadsFolder = Path.Combine("Files", "Downloads");
            Directory.CreateDirectory(_downloadsFolder);
            _priceListService = priceListService;
            _context = context;
        }

        [HttpPost("upload")]
        [Authorize]
        public async Task<IActionResult> Upload([FromForm] UploadDocumentDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId <= 0)
            {
                return Unauthorized("User not authenticated or invalid user ID.");
            }

            if (dto == null)
            {
                return BadRequest("Invalid request data.");
            }

            // Validate at least one file is provided
            if ((dto.FileEn == null || dto.FileEn.Length == 0) && (dto.FileDe == null || dto.FileDe.Length == 0))
            {
                return BadRequest("At least one file (fileEn or fileDe) must be provided.");
            }

            if (string.IsNullOrWhiteSpace(dto.Title))
            {
                return BadRequest("Document title is required.");
            }

            var folder = EnsureDownloadsFolder();
            string? dbPathEn = null;
            string? dbPathDe = null;
            string? savedFileNameEn = null;
            string? savedFileNameDe = null;
            string? legacyFileName = null;
            string? legacyFilePath = null;

            // Process English file
            if (dto.FileEn != null && dto.FileEn.Length > 0)
            {
                if (!string.Equals(Path.GetExtension(dto.FileEn.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Only PDF files are allowed for fileEn.");
                }

                var originalFileName = !string.IsNullOrWhiteSpace(dto.FileNameEn)
                    ? dto.FileNameEn
                    : Path.GetFileName(dto.FileEn.FileName);

                foreach (var c in Path.GetInvalidFileNameChars())
                {
                    originalFileName = originalFileName.Replace(c, '_');
                }

                if (string.IsNullOrWhiteSpace(originalFileName))
                {
                    originalFileName = $"document_en_{DateTime.UtcNow:yyyyMMddHHmmss}.pdf";
                }
                else if (!originalFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    originalFileName += ".pdf";
                }

                savedFileNameEn = originalFileName;
                var filePath = Path.Combine(folder, originalFileName);
                dbPathEn = Path.Combine("Files", "Downloads", originalFileName).Replace('/', '\\');

                await using (var readStream = dto.FileEn.OpenReadStream())
                {
                    var header = new byte[4];
                    int got = await readStream.ReadAsync(header, 0, header.Length);
                    var headerStr = Encoding.ASCII.GetString(header, 0, got);
                    if (!headerStr.StartsWith("%PDF", StringComparison.Ordinal))
                    {
                        return BadRequest("Invalid PDF file for fileEn.");
                    }

                    readStream.Position = 0;
                    await using var writeStream = new FileStream(filePath, FileMode.Create);
                    await readStream.CopyToAsync(writeStream);
                }

                // Set legacy fields to English file for backward compatibility
                legacyFileName = originalFileName;
                legacyFilePath = dbPathEn;
            }

            // Process German file
            if (dto.FileDe != null && dto.FileDe.Length > 0)
            {
                if (!string.Equals(Path.GetExtension(dto.FileDe.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Only PDF files are allowed for fileDe.");
                }

                var originalFileName = !string.IsNullOrWhiteSpace(dto.FileNameDe)
                    ? dto.FileNameDe
                    : Path.GetFileName(dto.FileDe.FileName);

                foreach (var c in Path.GetInvalidFileNameChars())
                {
                    originalFileName = originalFileName.Replace(c, '_');
                }

                if (string.IsNullOrWhiteSpace(originalFileName))
                {
                    originalFileName = $"document_de_{DateTime.UtcNow:yyyyMMddHHmmss}.pdf";
                }
                else if (!originalFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    originalFileName += ".pdf";
                }

                savedFileNameDe = originalFileName;
                var filePath = Path.Combine(folder, originalFileName);
                dbPathDe = Path.Combine("Files", "Downloads", originalFileName).Replace('/', '\\');

                await using (var readStream = dto.FileDe.OpenReadStream())
                {
                    var header = new byte[4];
                    int got = await readStream.ReadAsync(header, 0, header.Length);
                    var headerStr = Encoding.ASCII.GetString(header, 0, got);
                    if (!headerStr.StartsWith("%PDF", StringComparison.Ordinal))
                    {
                        return BadRequest("Invalid PDF file for fileDe.");
                    }

                    readStream.Position = 0;
                    await using var writeStream = new FileStream(filePath, FileMode.Create);
                    await readStream.CopyToAsync(writeStream);
                }

                // If no English file, set legacy fields to German file
                if (string.IsNullOrWhiteSpace(legacyFileName))
                {
                    legacyFileName = originalFileName;
                    legacyFilePath = dbPathDe;
                }
            }

            // Get titleEn and titleDe from DTO, with fallback to title
            var finalTitleEn = !string.IsNullOrWhiteSpace(dto.TitleEn) ? dto.TitleEn : dto.Title;
            var finalTitleDe = !string.IsNullOrWhiteSpace(dto.TitleDe) ? dto.TitleDe : dto.Title;

            // Set DocumentScope based on UserId
            string documentScope = "global";
            int? finalUserId = null;
            if (dto.UserId.HasValue && dto.UserId.Value > 0)
            {
                documentScope = "user";
                finalUserId = dto.UserId.Value;
            }

            var doc = new DownloadDocument
            {
                FileName = legacyFileName ?? string.Empty,
                FilePath = legacyFilePath ?? string.Empty,
                FileNameEn = savedFileNameEn,
                FilePathEn = dbPathEn,
                FileNameDe = savedFileNameDe,
                FilePathDe = dbPathDe,
                Title = dto.Title,
                TitleEn = finalTitleEn,
                TitleDe = finalTitleDe,
                UploadedAt = DateTime.UtcNow,
                UploadedBy = userId,
                UserId = finalUserId,
                DocumentScope = documentScope
            };

            await _logic.Add(doc);

            return Ok(MapDocumentForResponse(doc));
        }

        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> Update(int id, [FromForm] UpdateDocumentDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId <= 0)
            {
                return Unauthorized("User not authenticated or invalid user ID.");
            }

            if (dto == null)
            {
                return BadRequest("Invalid request data.");
            }

            var existing = await _logic.GetById(id);
            if (existing == null)
            {
                return NotFound();
            }

            var folder = EnsureDownloadsFolder();
            bool hasChanges = false;

            // Process English file if provided
            if (dto.FileEn != null && dto.FileEn.Length > 0)
            {
                if (!string.Equals(Path.GetExtension(dto.FileEn.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Only PDF files are allowed for fileEn.");
                }

                // Delete old English file if exists
                if (!string.IsNullOrWhiteSpace(existing.FilePathEn) && System.IO.File.Exists(existing.FilePathEn))
                {
                    System.IO.File.Delete(existing.FilePathEn);
                }

                var originalFileName = !string.IsNullOrWhiteSpace(dto.FileNameEn)
                    ? dto.FileNameEn
                    : Path.GetFileName(dto.FileEn.FileName);

                foreach (var c in Path.GetInvalidFileNameChars())
                {
                    originalFileName = originalFileName.Replace(c, '_');
                }

                if (string.IsNullOrWhiteSpace(originalFileName))
                {
                    originalFileName = $"document_en_{DateTime.UtcNow:yyyyMMddHHmmss}.pdf";
                }
                else if (!originalFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    originalFileName += ".pdf";
                }

                existing.FileNameEn = originalFileName;
                var filePath = Path.Combine(folder, originalFileName);
                existing.FilePathEn = Path.Combine("Files", "Downloads", originalFileName).Replace('/', '\\');

                await using (var readStream = dto.FileEn.OpenReadStream())
                {
                    var header = new byte[4];
                    int got = await readStream.ReadAsync(header, 0, header.Length);
                    var headerStr = Encoding.ASCII.GetString(header, 0, got);
                    if (!headerStr.StartsWith("%PDF", StringComparison.Ordinal))
                    {
                        return BadRequest("Invalid PDF file for fileEn.");
                    }

                    readStream.Position = 0;
                    await using var writeStream = new FileStream(filePath, FileMode.Create);
                    await readStream.CopyToAsync(writeStream);
                }

                hasChanges = true;
            }
            else if (!string.IsNullOrWhiteSpace(dto.FileNameEn))
            {
                // Only fileNameEn provided without file - update the name
                existing.FileNameEn = dto.FileNameEn;
                hasChanges = true;
            }

            // Process German file if provided
            if (dto.FileDe != null && dto.FileDe.Length > 0)
            {
                if (!string.Equals(Path.GetExtension(dto.FileDe.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Only PDF files are allowed for fileDe.");
                }

                // Delete old German file if exists
                if (!string.IsNullOrWhiteSpace(existing.FilePathDe) && System.IO.File.Exists(existing.FilePathDe))
                {
                    System.IO.File.Delete(existing.FilePathDe);
                }

                var originalFileName = !string.IsNullOrWhiteSpace(dto.FileNameDe)
                    ? dto.FileNameDe
                    : Path.GetFileName(dto.FileDe.FileName);

                foreach (var c in Path.GetInvalidFileNameChars())
                {
                    originalFileName = originalFileName.Replace(c, '_');
                }

                if (string.IsNullOrWhiteSpace(originalFileName))
                {
                    originalFileName = $"document_de_{DateTime.UtcNow:yyyyMMddHHmmss}.pdf";
                }
                else if (!originalFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    originalFileName += ".pdf";
                }

                existing.FileNameDe = originalFileName;
                var filePath = Path.Combine(folder, originalFileName);
                existing.FilePathDe = Path.Combine("Files", "Downloads", originalFileName).Replace('/', '\\');

                await using (var readStream = dto.FileDe.OpenReadStream())
                {
                    var header = new byte[4];
                    int got = await readStream.ReadAsync(header, 0, header.Length);
                    var headerStr = Encoding.ASCII.GetString(header, 0, got);
                    if (!headerStr.StartsWith("%PDF", StringComparison.Ordinal))
                    {
                        return BadRequest("Invalid PDF file for fileDe.");
                    }

                    readStream.Position = 0;
                    await using var writeStream = new FileStream(filePath, FileMode.Create);
                    await readStream.CopyToAsync(writeStream);
                }

                hasChanges = true;
            }
            else if (!string.IsNullOrWhiteSpace(dto.FileNameDe))
            {
                // Only fileNameDe provided without file - update the name
                existing.FileNameDe = dto.FileNameDe;
                hasChanges = true;
            }

            // Update titles if provided
            if (!string.IsNullOrWhiteSpace(dto.Title))
            {
                existing.Title = dto.Title;
                hasChanges = true;
            }

            // Update titleEn if provided
            if (!string.IsNullOrWhiteSpace(dto.TitleEn))
            {
                existing.TitleEn = dto.TitleEn;
                hasChanges = true;
            }
            else if (!string.IsNullOrWhiteSpace(dto.Title) && string.IsNullOrWhiteSpace(existing.TitleEn))
            {
                // Fallback: if titleEn not provided but title is, use title for titleEn
                existing.TitleEn = dto.Title;
                hasChanges = true;
            }

            // Update titleDe if provided
            if (!string.IsNullOrWhiteSpace(dto.TitleDe))
            {
                existing.TitleDe = dto.TitleDe;
                hasChanges = true;
            }
            else if (!string.IsNullOrWhiteSpace(dto.Title) && string.IsNullOrWhiteSpace(existing.TitleDe))
            {
                // Fallback: if titleDe not provided but title is, use title for titleDe
                existing.TitleDe = dto.Title;
                hasChanges = true;
            }

            // Update legacy fields for backward compatibility (use English if available, otherwise German)
            if (!string.IsNullOrWhiteSpace(existing.FilePathEn))
            {
                existing.FileName = existing.FileNameEn ?? string.Empty;
                existing.FilePath = existing.FilePathEn;
            }
            else if (!string.IsNullOrWhiteSpace(existing.FilePathDe))
            {
                existing.FileName = existing.FileNameDe ?? string.Empty;
                existing.FilePath = existing.FilePathDe;
            }

            // Update UserId and DocumentScope together
            int? finalUserId = null;
            string documentScope = "global";
            if (dto.UserId.HasValue && dto.UserId.Value > 0)
            {
                documentScope = "user";
                finalUserId = dto.UserId.Value;
            }

            if (dto.UserId != existing.UserId)
            {
                existing.UserId = finalUserId;
                existing.DocumentScope = documentScope;
                hasChanges = true;
            }
            else if (existing.UserId.HasValue && existing.DocumentScope != "user")
            {
                // Fix case where UserId exists but DocumentScope is wrong
                existing.DocumentScope = "user";
                hasChanges = true;
            }
            else if (!existing.UserId.HasValue && existing.DocumentScope != "global")
            {
                // Fix case where UserId is null but DocumentScope is wrong
                existing.DocumentScope = "global";
                hasChanges = true;
            }


            if (hasChanges)
            {
                var updated = await _logic.Update(existing);
                if (updated == null)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, "Unable to update document.");
                }

                return Ok(MapDocumentForResponse(updated));
            }

            return Ok(MapDocumentForResponse(existing));
        }

        [HttpGet("list")]
        [AllowAnonymous]
        public async Task<IActionResult> List([FromQuery] int? userId = null, [FromQuery] bool all = false)
        {
            try
            {
                List<DownloadDocument> documents;

                // If userId is provided as query parameter, return documents for that specific user
                // (global documents + user-specific documents for that user)
                // This takes priority over 'all' parameter
                if (userId.HasValue && userId.Value > 0)
                {
                    documents = await _logic.GetDocumentsForUser(userId.Value);
                }
                // If 'all=true' parameter is provided (and no userId), return ALL documents (for admin panel)
                else if (all)
                {
                    documents = await _logic.GetAll();
                }
                else
                {
                    // No userId provided, try to get from authentication
                    int? currentUserId = GetCurrentUserId();

                    if (currentUserId.HasValue && currentUserId.Value > 0)
                    {
                        // Authenticated user: get global documents + user-specific documents
                        documents = await _logic.GetDocumentsForUser(currentUserId.Value);
                    }
                    else
                    {
                        // Anonymous user: only global documents
                        // Fallback to GetAll if GetByScope fails (columns might not exist)
                        try
                        {
                            documents = await _logic.GetByScope("global");
                        }
                        catch
                        {
                            // If new columns don't exist, return all documents (backward compatibility)
                            documents = await _logic.GetAll();
                        }
                    }
                }

                var response = documents
                    .Select(MapDocumentForResponse)
                    .ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Failed to retrieve documents",
                    message = ex.Message
                });
            }
        }


        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> Delete(int id)
        {
            var existing = await _logic.GetById(id);
            if (existing == null)
            {
                return NotFound();
            }

            var success = await _logic.Delete(id);
            if (!success)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Unable to delete document.");
            }

            // Delete all associated files
            if (!string.IsNullOrWhiteSpace(existing.FilePath) && System.IO.File.Exists(existing.FilePath))
            {
                System.IO.File.Delete(existing.FilePath);
            }
            if (!string.IsNullOrWhiteSpace(existing.FilePathEn) && System.IO.File.Exists(existing.FilePathEn))
            {
                System.IO.File.Delete(existing.FilePathEn);
            }
            if (!string.IsNullOrWhiteSpace(existing.FilePathDe) && System.IO.File.Exists(existing.FilePathDe))
            {
                System.IO.File.Delete(existing.FilePathDe);
            }

            return NoContent();
        }

        [HttpGet("download/{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> DownloadById(int id, [FromQuery] string? lang = null)
        {
            var document = await _logic.GetById(id);
            if (document == null)
            {
                return NotFound();
            }

            string? filePath = null;
            string? fileName = null;

            // Select file based on language parameter
            if (lang?.Equals("en", StringComparison.OrdinalIgnoreCase) == true && !string.IsNullOrWhiteSpace(document.FilePathEn))
            {
                filePath = document.FilePathEn;
                fileName = document.FileNameEn;
            }
            else if (lang?.Equals("de", StringComparison.OrdinalIgnoreCase) == true && !string.IsNullOrWhiteSpace(document.FilePathDe))
            {
                filePath = document.FilePathDe;
                fileName = document.FileNameDe;
            }
            else
            {
                // Fallback to legacy FilePath or try English/German
                if (!string.IsNullOrWhiteSpace(document.FilePath))
                {
                    filePath = document.FilePath;
                    fileName = document.FileName;
                }
                else if (!string.IsNullOrWhiteSpace(document.FilePathEn))
                {
                    filePath = document.FilePathEn;
                    fileName = document.FileNameEn;
                }
                else if (!string.IsNullOrWhiteSpace(document.FilePathDe))
                {
                    filePath = document.FilePathDe;
                    fileName = document.FileNameDe;
                }
            }

            if (string.IsNullOrWhiteSpace(filePath))
            {
                return NotFound("No file path available for this document.");
            }

            var resolvedPath = ResolveDocumentPathFromDbPath(filePath);
            if (!System.IO.File.Exists(resolvedPath))
            {
                return NotFound("File not found.");
            }

            return BuildFileResult(resolvedPath, fileName ?? Path.GetFileName(resolvedPath));
        }

        [Route("DownloadFile")]
        [HttpGet]
        [AllowAnonymous]
        public IActionResult DownloadFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return BadRequest("Invalid file path.");
            }

            // URL decode the path
            path = Uri.UnescapeDataString(path);

            // If path is /downloads/... format from frontend, convert to Files\Downloads\...
            string resolvedPath = path;
            if (path.StartsWith("/downloads/", StringComparison.OrdinalIgnoreCase))
            {
                var fileName = Path.GetFileName(path);
                resolvedPath = Path.Combine("Files", "Downloads", fileName).Replace('/', '\\');
            }
            // If path is already Files\Downloads\... or Files/Downloads/..., use as-is
            else if (!path.StartsWith("Files", StringComparison.OrdinalIgnoreCase))
            {
                // Try to resolve it
                resolvedPath = ResolvePhysicalPath(path);
            }

            // Check if file exists (works with relative paths like Orders)
            if (!System.IO.File.Exists(resolvedPath))
            {
                return NotFound("File not found.");
            }

            return BuildFileResult(resolvedPath, Path.GetFileName(resolvedPath));
        }

        [Route("GetPriceList/{lang}")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetPriceList(string lang, [FromQuery] int? reg)
        {
            int userId;
            if (reg.HasValue) userId = reg.Value;
            else
            {
                userId = GetCurrentUserId();
                if (userId <= 0) return Unauthorized("User not authenticated or invalid user ID.");
            }

            PriceListRequest? priceListRequest = await _logic.GetPriceList(userId, lang);
            if (priceListRequest == null) return NotFound("Price list not found");

            var file = await _priceListService.DownloadPriceList(userId, lang, priceListRequest);
            return File(file.Content, file.ContentType, file.FileName);
        }

        [Route("SaveOldPriceLists")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> UploadPriceListsForCompanies(CancellationToken ct)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId <= 0)
                return Unauthorized("User not authenticated or invalid user ID.");

            var companies = await _context.Companies.ToListAsync(ct);
            var folder = EnsureDownloadsFolder();
            var created = new List<DownloadDocument>();

            foreach (var company in companies)
            {
                try
                {
                    var requestUserId = company.MainAddress; // for DownloadPriceList only

                    if (requestUserId != null)
                    {
                        PriceListRequest? enPriceListRequest = await _logic.GetPriceList(requestUserId.Value, "en");
                        PriceListRequest? dePriceListRequest = await _logic.GetPriceList(requestUserId.Value, "de");
                        if (enPriceListRequest == null || dePriceListRequest == null) break;

                        var enFile = await _priceListService.DownloadPriceList(requestUserId.Value, "en", enPriceListRequest);
                        var deFile = await _priceListService.DownloadPriceList(requestUserId.Value, "de", dePriceListRequest);

                        var safeCompanyName = SanitizeFileName(company.companyname ?? $"company_{company.id}");
                        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
                        var simpleTimeStamp = DateTime.UtcNow.ToString("yyyy-MMM-dd");

                        var fileNameEn = $"{safeCompanyName}_PriceList_EN_{timestamp}.pdf";
                        var fileNameDe = $"{safeCompanyName}_PriceList_DE_{timestamp}.pdf";

                        var fullPathEn = Path.Combine(folder, fileNameEn);
                        var fullPathDe = Path.Combine(folder, fileNameDe);

                        await System.IO.File.WriteAllBytesAsync(fullPathEn, enFile.Content, ct);
                        await System.IO.File.WriteAllBytesAsync(fullPathDe, deFile.Content, ct);

                        var dbPathEn = Path.Combine("Files", "Downloads", fileNameEn).Replace('/', '\\');
                        var dbPathDe = Path.Combine("Files", "Downloads", fileNameDe).Replace('/', '\\');

                        var doc = new DownloadDocument
                        {
                            FileName = fileNameEn,
                            FilePath = dbPathEn,
                            FileNameEn = fileNameEn,
                            FilePathEn = dbPathEn,
                            FileNameDe = fileNameDe,
                            FilePathDe = dbPathDe,
                            Title = $"Snapshot of Price List - ({simpleTimeStamp})",
                            TitleEn = $"Snapshot of Price List - ({simpleTimeStamp})",
                            TitleDe = $"Momentaufnahme der Preisliste - ({simpleTimeStamp})",
                            UploadedAt = DateTime.UtcNow,
                            UploadedBy = currentUserId,
                            UserId = company.id, // FIX
                            DocumentScope = "user"
                        };

                        _context.DownloadDocuments.Add(doc);
                        created.Add(doc);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error for company {company.id}: {ex.Message}");
                }
            }

            await _context.SaveChangesAsync(ct);

            return Ok(new
            {
                message = "Bulk price list upload completed.",
                count = created.Count
            });
        }

        private string EnsureDownloadsFolder()
        {
            if (!Directory.Exists(_downloadsFolder))
            {
                Directory.CreateDirectory(_downloadsFolder);
            }

            return _downloadsFolder;
        }

        private string ResolveDocumentPathFromDbPath(string dbPath)
        {
            // If FilePath is already in Files\Downloads\... format (like orders), use it directly
            if (!string.IsNullOrWhiteSpace(dbPath))
            {
                if (dbPath.StartsWith("Files", StringComparison.OrdinalIgnoreCase))
                {
                    return dbPath; // Relative path works directly like orders
                }
                // Legacy format: /downloads/... - resolve it
                return ResolvePhysicalPath(dbPath);
            }

            throw new InvalidOperationException("Unable to resolve document file path.");
        }

        private string SanitizeFileName(string fileName)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
            {
                fileName = fileName.Replace(c, '_');
            }

            return fileName.Trim();
        }

        private string ResolvePhysicalPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Invalid file path.", nameof(path));
            }

            // Already absolute path - use as-is
            if (Path.IsPathRooted(path))
            {
                return path;
            }

            // If path is already in Files\Downloads\... format (like orders), use it directly
            if (path.StartsWith("Files", StringComparison.OrdinalIgnoreCase))
            {
                return path.Replace('/', '\\'); // Normalize to Windows path separators
            }

            // Legacy format: /downloads/... - convert to Files\Downloads\...
            var normalizedPath = path.TrimStart('/', '\\').Trim();

            // Remove /downloads/ prefix if it exists
            if (normalizedPath.StartsWith("downloads/", StringComparison.OrdinalIgnoreCase) ||
                normalizedPath.StartsWith("downloads\\", StringComparison.OrdinalIgnoreCase))
            {
                normalizedPath = normalizedPath.Substring("downloads/".Length).TrimStart('/', '\\');
            }

            if (string.IsNullOrWhiteSpace(normalizedPath))
            {
                throw new ArgumentException("Invalid file path.", nameof(path));
            }

            // Extract just the filename
            var fileName = Path.GetFileName(normalizedPath)?.Trim();

            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new ArgumentException("Invalid file path.", nameof(path));
            }

            // Build relative path like orders: Files\Downloads\filename.pdf
            return Path.Combine("Files", "Downloads", fileName).Replace('/', '\\');
        }

        private FileResult BuildFileResult(string path, string? downloadName)
        {
            var memory = new MemoryStream();
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                stream.CopyTo(memory);
            }

            memory.Position = 0;
            var fileName = string.IsNullOrWhiteSpace(downloadName) ? Path.GetFileName(path) : downloadName;
            return File(memory, "application/pdf", fileName);
        }

        private DownloadDocument MapDocumentForResponse(DownloadDocument doc)
        {
            if (doc.DocumentScope == "priceList") return doc;

            // Create a copy to avoid modifying the original
            var response = new DownloadDocument
            {
                Id = doc.Id,
                FileName = doc.FileName,
                FilePath = GetPublicPath(doc.FilePath, doc.FileName) ?? string.Empty,
                FileNameEn = doc.FileNameEn,
                FilePathEn = GetPublicPath(doc.FilePathEn, doc.FileNameEn),
                FileNameDe = doc.FileNameDe,
                FilePathDe = GetPublicPath(doc.FilePathDe, doc.FileNameDe),
                Title = doc.Title,
                TitleEn = doc.TitleEn,
                TitleDe = doc.TitleDe,
                UploadedAt = doc.UploadedAt,
                UploadedBy = doc.UploadedBy,
                DocumentScope = doc.DocumentScope,
                UserId = doc.UserId
            };
            return response;
        }

        // Tries the bound value first, then multiple possible form keys (case-insensitive)
        private string? CoalesceFormValue(string? boundValue, params string[] keys)
        {
            if (!string.IsNullOrWhiteSpace(boundValue))
            {
                return boundValue;
            }

            if (!Request.HasFormContentType)
            {
                return null;
            }

            foreach (var key in keys)
            {
                var val = Request.Form[key].FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(val))
                {
                    return val;
                }
            }

            return null;
        }

        private string? GetPublicPath(string? dbPath, string? fileName)
        {
            if (string.IsNullOrWhiteSpace(dbPath) && string.IsNullOrWhiteSpace(fileName))
            {
                return null;
            }

            // If already in /downloads/ format (legacy), return as-is
            if (!string.IsNullOrWhiteSpace(dbPath) &&
                dbPath.StartsWith("/downloads", StringComparison.OrdinalIgnoreCase))
            {
                return dbPath;
            }

            // Extract filename from dbPath (handles Files\Downloads\... format like orders)
            var finalFileName = fileName;
            if (string.IsNullOrWhiteSpace(finalFileName) && !string.IsNullOrWhiteSpace(dbPath))
            {
                finalFileName = Path.GetFileName(dbPath);
            }

            if (string.IsNullOrWhiteSpace(finalFileName))
            {
                return null;
            }

            // Always return /downloads/... format for frontend (converts Files\Downloads\... to /downloads/...)
            return $"/downloads/{finalFileName}";
        }

        private int GetCurrentUserId()
        {
            // Try JWT claims first
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;

            if (int.TryParse(userIdClaim, out var userId))
            {
                return userId;
            }

            // Fallback to header if JWT claim not found (for compatibility)
            if (Request.Headers.TryGetValue("Userid", out var headerUser) &&
                int.TryParse(headerUser, out var headerId))
            {
                return headerId;
            }

            return 0;
        }
    }
}
