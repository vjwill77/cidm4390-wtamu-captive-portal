using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WtamuCaptivePortal.Web.Data;

namespace WtamuCaptivePortal.Web.Pages.Admin;

public class IndexModel : PageModel
{
    private readonly AppDbContext _dbContext;

    public IndexModel(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public int ActiveAdCount { get; set; }
    public int TotalGuestSessions { get; set; }

    public async Task OnGetAsync()
    {
        ActiveAdCount = await _dbContext.Advertisements.CountAsync(a => a.IsActive);
        TotalGuestSessions = await _dbContext.GuestSessions.CountAsync();
    }
}