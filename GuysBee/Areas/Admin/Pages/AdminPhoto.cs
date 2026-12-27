using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages;

/// <summary>Choix d'une photo dans un formulaire : un envoi l'emporte sur la photo cochée dans la liste.</summary>
public record PhotoChoice(string Id, int? Current, IReadOnlyList<MediaAsset> Photos);

/// <summary>Photos supplémentaires d'une fiche. <see cref="Input"/> rétablit la saisie quand la page est réaffichée après une erreur.</summary>
public record GalleryEditor(string Id, IReadOnlyList<MediaAsset> Current, IReadOnlyList<MediaAsset> Library, GalleryInput? Input = null);

public static class AdminPhoto
{
    public static async Task<List<MediaAsset>> LibraryAsync(AppDbContext db) =>
        await db.MediaAssets.AsNoTracking().Where(m => m.Kind == MediaKind.Image)
            .OrderByDescending(m => m.Status == MediaStatus.Published).ThenBy(m => m.SortOrder).Take(80).ToListAsync();

    public static async Task<(int? MediaId, string? Error)> ResolveAsync(AppDbContext db, MediaService media, IFormFile? upload, int? chosen)
    {
        if (upload is { Length: > 0 })
        {
            try
            {
                var baseName = await media.SavePhotoAsync(upload);
                return (await db.MediaAssets.Where(m => m.BaseName == baseName).Select(m => (int?)m.Id).FirstOrDefaultAsync(), null);
            }
            catch (Exception ex) when (ex is InvalidOperationException or UnreadableImageException)
            {
                return (null, SiteText.Pick(ex.Message, "Could not upload the photo. Use a JPG, PNG or WebP up to 15 MB."));
            }
        }
        if (chosen is null) return (null, null);
        return await db.MediaAssets.AnyAsync(m => m.Id == chosen)
            ? (chosen, null)
            : (null, SiteText.Pick("La photo choisie n'existe plus.", "The selected photo no longer exists."));
    }
}
