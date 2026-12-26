using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Faq;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IHtmlCleaner _cleaner;
    public IndexModel(AppDbContext db, IHtmlCleaner cleaner) { _db = db; _cleaner = cleaner; }

    public List<FaqItem> Items { get; private set; } = new();

    public async Task OnGetAsync() =>
        Items = await _db.FaqItems.AsNoTracking().OrderBy(f => f.SortOrder).ThenBy(f => f.Id).ToListAsync();

    public async Task<IActionResult> OnPostAddAsync()
    {
        var order = (await _db.FaqItems.MaxAsync(f => (int?)f.SortOrder) ?? 0) + 1;
        _db.FaqItems.Add(new FaqItem { Question = "Nouvelle question", IsVisible = false, SortOrder = order });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Question ajoutée en bas de liste, encore masquée.", "Question added at the bottom of the list, still hidden.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id, string? question, string? questionEn, string? answer, string? answerEn, bool isVisible)
    {
        var item = await _db.FaqItems.FindAsync(id);
        if (item is null) return NotFound();
        if (string.IsNullOrWhiteSpace(question))
        {
            TempData["Error"] = SiteText.Pick("Écrivez la question.", "Enter the question.");
            return RedirectToPage();
        }
        item.Question = question.Trim();
        item.QuestionEn = string.IsNullOrWhiteSpace(questionEn) ? null : questionEn.Trim();
        item.AnswerHtml = _cleaner.Clean(answer);
        item.AnswerHtmlEn = string.IsNullOrWhiteSpace(answerEn) ? null : _cleaner.Clean(answerEn);
        item.IsVisible = isVisible;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Question enregistrée.", "Question saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMoveAsync(int id, int direction)
    {
        var all = await _db.FaqItems.OrderBy(f => f.SortOrder).ThenBy(f => f.Id).ToListAsync();
        var i = all.FindIndex(f => f.Id == id);
        var j = i + Math.Sign(direction);
        if (i >= 0 && j >= 0 && j < all.Count) (all[i], all[j]) = (all[j], all[i]);
        for (var k = 0; k < all.Count; k++) all[k].SortOrder = k + 1;
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var item = await _db.FaqItems.FindAsync(id);
        if (item is not null)
        {
            _db.FaqItems.Remove(item);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick("Question supprimée.", "Question deleted.");
        }
        return RedirectToPage();
    }
}
