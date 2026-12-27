using GuysBee.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GuysBee.Pages;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CardPublicationImageModel(CardPublicationImages images) : PageModel
{
    public Task<IActionResult> OnHeadAsync(string? key, CancellationToken ct) => OnGetAsync(key, ct);

    public async Task<IActionResult> OnGetAsync(string? key, CancellationToken ct)
    {
        Response.Headers["X-Robots-Tag"] = "noindex";
        return await images.ReadAsync(key, ct) is { } jpeg ? File(jpeg, "image/jpeg") : NotFound();
    }
}
