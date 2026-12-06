using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WtamuCaptivePortal.Web.Data;
using WtamuCaptivePortal.Web.Models;

namespace WtamuCaptivePortal.Web.Pages.Admin;

public class IndexModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<IndexModel> _logger;

    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly string[] DefaultVenues =
    [
        "Buffalo Stadium",
        "First United Bank Center",
        "Palo Duro Canyon State Park",
        "Panhandle-Plains Historical Museum"
    ];

    public IndexModel(
        AppDbContext dbContext,
        IWebHostEnvironment environment,
        ILogger<IndexModel> logger)
    {
        _dbContext = dbContext;
        _environment = environment;
        _logger = logger;
    }

    [BindProperty]
    public AdUploadInput UploadInput { get; set; } = new();

    [BindProperty]
    public string? SelectedVenue { get; set; }

    public List<Advertisement> Advertisements { get; private set; } = new();
    public int ActiveAdCount { get; private set; }
    public int TotalGuestSessions { get; private set; }
    public int ValidatedGuestSessions { get; private set; }
    public List<VenueSummaryItem> VenueBreakdown { get; private set; } = new();
    public List<string> AvailableVenues { get; private set; } = new();

    [TempData]
    public string? StatusMessage { get; set; }

    public record VenueSummaryItem(string Venue, int TotalCount, int ValidatedCount);

    public class AdUploadInput
    {
        [Required(ErrorMessage = "Advertisement title is required.")]
        [MaxLength(150, ErrorMessage = "Title cannot exceed 150 characters.")]
        [Display(Name = "Advertisement Title")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Target destination URL is required.")]
        [Url(ErrorMessage = "Please enter a valid URL starting with http:// or https://.")]
        [MaxLength(500, ErrorMessage = "URL cannot exceed 500 characters.")]
        [Display(Name = "Target Destination URL")]
        public string TargetUrl { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a .png or .jfif image file to upload.")]
        [Display(Name = "Advertisement Image (.png or .jfif)")]
        public IFormFile? ImageFile { get; set; }
    }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadDashboardDataAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostUploadAsync(CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(UploadInput.TargetUrl, UriKind.Absolute, out var parsedUri) ||
            (parsedUri.Scheme != Uri.UriSchemeHttp && parsedUri.Scheme != Uri.UriSchemeHttps))
        {
            ModelState.AddModelError("UploadInput.TargetUrl", "Target URL must begin with http:// or https://.");
        }

        string? validatedExtension = null;

        if (UploadInput.ImageFile is null || UploadInput.ImageFile.Length == 0)
        {
            ModelState.AddModelError("UploadInput.ImageFile", "Please select a non-empty .png or .jfif image file.");
        }
        else if (UploadInput.ImageFile.Length > MaxFileSizeBytes)
        {
            ModelState.AddModelError("UploadInput.ImageFile", "Image file must be 5 MB or smaller.");
        }
        else
        {
            var validation = await ValidatePngOrJfifAsync(UploadInput.ImageFile, cancellationToken);
            if (!validation.IsValid)
            {
                ModelState.AddModelError("UploadInput.ImageFile", validation.ErrorMessage!);
            }
            else
            {
                validatedExtension = validation.NormalizedExtension;
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadDashboardDataAsync(cancellationToken);
            return Page();
        }

        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "ads");
        Directory.CreateDirectory(uploadsFolder);

        var uniqueFileName = $"{Guid.NewGuid():N}{validatedExtension}";
        var physicalPath = Path.Combine(uploadsFolder, uniqueFileName);

        await using (var fileStream = new FileStream(physicalPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await UploadInput.ImageFile!.CopyToAsync(fileStream, cancellationToken);
        }

        var ad = new Advertisement
        {
            Title = UploadInput.Title.Trim(),
            TargetUrl = UploadInput.TargetUrl.Trim(),
            ImagePath = $"/uploads/ads/{uniqueFileName}",
            IsActive = true,
            ClickCount = 0,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Advertisements.Add(ad);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Admin '{Admin}' uploaded advertisement '{Title}' (ID {Id}) -> {ImagePath}.",
            User.Identity?.Name,
            ad.Title,
            ad.Id,
            ad.ImagePath);

        StatusMessage = $"Advertisement \"{ad.Title}\" uploaded and activated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleStatusAsync(int id, CancellationToken cancellationToken)
    {
        var ad = await _dbContext.Advertisements.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (ad is null)
        {
            StatusMessage = "Advertisement not found.";
            return RedirectToPage();
        }

        ad.IsActive = !ad.IsActive;
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Admin '{Admin}' toggled advertisement '{Title}' (ID {Id}) to IsActive={IsActive}.",
            User.Identity?.Name,
            ad.Title,
            ad.Id,
            ad.IsActive);

        StatusMessage = $"\"{ad.Title}\" is now {(ad.IsActive ? "Active (visible on guest portal)" : "Inactive (hidden from guest portal)")}.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostExportCsvAsync(CancellationToken cancellationToken)
    {
        IQueryable<GuestSession> query = _dbContext.GuestSessions.AsNoTracking();

        var venueFilter = SelectedVenue?.Trim();
        if (!string.IsNullOrWhiteSpace(venueFilter) &&
            !string.Equals(venueFilter, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(s => s.Venue == venueFilter);
        }

        var sessions = await query
            .OrderByDescending(s => s.AcceptedTermsAt)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("Email,Venue,AcceptedTermsTimestamp,ValidationStatus");

        foreach (var session in sessions)
        {
            var timestamp = session.AcceptedTermsAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ");
            var validationStatus = session.IsValidated ? "Validated" : "Unvalidated";

            sb.Append(EscapeCsvField(session.Email)).Append(',')
              .Append(EscapeCsvField(session.Venue)).Append(',')
              .Append(EscapeCsvField(timestamp)).Append(',')
              .Append(EscapeCsvField(validationStatus))
              .AppendLine();
        }

        // Prepend UTF-8 BOM so Microsoft Excel opens columns and characters cleanly
        var preamble = Encoding.UTF8.GetPreamble();
        var bodyBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var csvBytes = new byte[preamble.Length + bodyBytes.Length];
        Buffer.BlockCopy(preamble, 0, csvBytes, 0, preamble.Length);
        Buffer.BlockCopy(bodyBytes, 0, csvBytes, preamble.Length, bodyBytes.Length);

        var dateStamp = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var fileName = $"wtamu-guest-emails-{dateStamp}.csv";

        _logger.LogInformation(
            "Admin '{Admin}' exported {Count} guest email record(s) (VenueFilter='{Venue}') to {FileName}.",
            User.Identity?.Name,
            sessions.Count,
            string.IsNullOrWhiteSpace(venueFilter) ? "ALL" : venueFilter,
            fileName);

        return File(csvBytes, "text/csv", fileName);
    }

    private async Task LoadDashboardDataAsync(CancellationToken cancellationToken)
    {
        Advertisements = await _dbContext.Advertisements
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

        ActiveAdCount = Advertisements.Count(a => a.IsActive);

        var sessions = await _dbContext.GuestSessions
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        TotalGuestSessions = sessions.Count;
        ValidatedGuestSessions = sessions.Count(s => s.IsValidated);

        VenueBreakdown = sessions
            .GroupBy(s => string.IsNullOrWhiteSpace(s.Venue) ? "Buffalo Stadium" : s.Venue)
            .Select(g => new VenueSummaryItem(
                Venue: g.Key,
                TotalCount: g.Count(),
                ValidatedCount: g.Count(x => x.IsValidated)))
            .OrderByDescending(v => v.TotalCount)
            .ThenBy(v => v.Venue)
            .ToList();

        AvailableVenues = DefaultVenues
            .Concat(VenueBreakdown.Select(v => v.Venue))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string EscapeCsvField(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        // Prevent spreadsheet formula injection and properly escape quotes/commas/newlines per RFC 4180
        var sanitized = value;
        if (sanitized.StartsWith('=') || sanitized.StartsWith('+') || sanitized.StartsWith('-') || sanitized.StartsWith('@'))
        {
            sanitized = $"'{sanitized}";
        }

        if (sanitized.Contains(',') || sanitized.Contains('"') || sanitized.Contains('\n') || sanitized.Contains('\r'))
        {
            return $"\"{sanitized.Replace("\"", "\"\"")}\"";
        }

        return sanitized;
    }

    private static async Task<(bool IsValid, string? NormalizedExtension, string? ErrorMessage)> ValidatePngOrJfifAsync(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".png" && ext != ".jfif")
        {
            return (false, null, $"Unsupported file extension '{ext}'. Only .png and .jfif files are allowed.");
        }

        var contentType = (file.ContentType ?? string.Empty).ToLowerInvariant();
        if (ext == ".png" && contentType != "image/png")
        {
            return (false, null, "Invalid MIME type for PNG file. Expected image/png.");
        }

        if (ext == ".jfif" && contentType != "image/jpeg" && contentType != "image/pjpeg" && contentType != "image/jfif")
        {
            return (false, null, "Invalid MIME type for JFIF file. Expected image/jpeg or image/jfif.");
        }

        var header = new byte[16];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);

        if (ext == ".png")
        {
            bool isPngHeader = bytesRead >= 8 &&
                               header[0] == 0x89 &&
                               header[1] == 0x50 &&
                               header[2] == 0x4E &&
                               header[3] == 0x47 &&
                               header[4] == 0x0D &&
                               header[5] == 0x0A &&
                               header[6] == 0x1A &&
                               header[7] == 0x0A;

            return isPngHeader
                ? (true, ".png", null)
                : (false, null, "File header does not match a valid PNG image.");
        }

        bool isJfifHeader = bytesRead >= 11 &&
                            header[0] == 0xFF &&
                            header[1] == 0xD8 &&
                            header[2] == 0xFF &&
                            header[3] == 0xE0 &&
                            header[6] == 0x4A &&
                            header[7] == 0x46 &&
                            header[8] == 0x49 &&
                            header[9] == 0x46 &&
                            header[10] == 0x00;

        return isJfifHeader
            ? (true, ".jfif", null)
            : (false, null, "File header does not match a valid JFIF image (standard JPG/GIF/EXE files are rejected).");
    }
}