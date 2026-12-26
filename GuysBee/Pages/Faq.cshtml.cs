using System.Text.Json;
using System.Text.RegularExpressions;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

public class FaqModel : PageModel
{
    private readonly AppDbContext _db;
    public FaqModel(AppDbContext db) => _db = db;

    public List<FaqItem> Items { get; private set; } = new();

    public async Task OnGetAsync() => Items = await _db.FaqItems.AsNoTracking()
        .Where(f => f.IsVisible).OrderBy(f => f.SortOrder).ThenBy(f => f.Id).ToListAsync();

    /// <summary>Données structurées pour que les réponses puissent apparaître dans les moteurs de recherche.</summary>
    public string JsonLd()
    {
        var data = new Dictionary<string, object>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "FAQPage",
            ["mainEntity"] = Items.Select(f => new Dictionary<string, object>
            {
                ["@type"] = "Question",
                ["name"] = SiteText.Pick(f.Question, f.QuestionEn),
                ["acceptedAnswer"] = new Dictionary<string, object>
                {
                    ["@type"] = "Answer",
                    ["text"] = System.Net.WebUtility.HtmlDecode(Regex.Replace(SiteText.Pick(f.AnswerHtml, f.AnswerHtmlEn), "<[^>]+>", " ")).Trim()
                }
            })
        };
        // L'encodeur par défaut échappe « < » et « > » : le contenu ne peut pas fermer la balise script.
        return JsonSerializer.Serialize(data);
    }
}
