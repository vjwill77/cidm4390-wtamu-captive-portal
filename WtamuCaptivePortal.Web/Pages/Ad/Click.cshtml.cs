using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WtamuCaptivePortal.Web.Data;

namespace WtamuCaptivePortal.Web.Pages.Ad;

public class ClickModel : PageModel
{
    private readonly AppDbContext _db;

    public ClickModel(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var ad = await _db.Advertisements.FindAsync(id);

        if (ad is null || !ad.IsActive || string.IsNullOrWhiteSpace(ad.TargetUrl))
        {
            return RedirectToPage("/Index");
        }

        ad.ClickCount += 1;
        await _db.SaveChangesAsync();

        return Redirect(ad.TargetUrl);
    }
}