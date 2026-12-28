using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GuysBee.Pages;

public class ContenuLegacyModel : PageModel
{
    public IActionResult OnGet(string slug) =>
        LocalRedirectPermanent(Services.SiteLinks.NormalizePublicUrl($"/p/{slug}") + Request.QueryString);
}
