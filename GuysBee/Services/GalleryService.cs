using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services;

/// <summary>Champs « Photos supplémentaires » d'un formulaire d'administration (préfixe « gallery »).</summary>
public class GalleryInput
{
    /// <summary>Faux si le formulaire n'affiche pas les photos : rien n'est alors modifié.</summary>
    public bool Present { get; set; }
    public List<int> Keep { get; set; } = new();
    public List<int> Remove { get; set; } = new();
    public List<int> Add { get; set; } = new();
    public List<IFormFile> Files { get; set; } = new();
}

public record PhotoItem(string BaseName, string Alt);

/// <summary>Photos à afficher sur le site : la première en grand, les autres en vignettes.</summary>
public record PhotoSet(IReadOnlyList<PhotoItem> Photos, string Sizes, string? ImageClass = null, string? FrameClass = null,
    int SrcWidth = 800, int? Width = null, int? Height = null, bool Lazy = true);

public record GallerySaveResult(int? MainMediaId, IReadOnlyList<string> Errors);

public record GallerySaveByNameResult(string? MainBaseName, IReadOnlyList<string> Errors);

public class GalleryService
{
    public const int MaxExtraPhotos = 12;
    public const long MaxRequestBytes = 100 * 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly MediaService _media;

    public GalleryService(AppDbContext db, MediaService media)
    {
        _db = db;
        _media = media;
    }

    public async Task<Dictionary<int, List<MediaAsset>>> LoadAsync(GalleryOwner owner)
    {
        var rows = await _db.GalleryPhotos.AsNoTracking().Include(g => g.Media)
            .Where(g => g.Owner == owner).OrderBy(g => g.SortOrder).ThenBy(g => g.Id).ToListAsync();
        return rows.GroupBy(g => g.OwnerId).ToDictionary(g => g.Key, g => g.Select(r => r.Media!).ToList());
    }

    public async Task<List<MediaAsset>> LoadAsync(GalleryOwner owner, int ownerId) =>
        await _db.GalleryPhotos.AsNoTracking().Where(g => g.Owner == owner && g.OwnerId == ownerId)
            .OrderBy(g => g.SortOrder).ThenBy(g => g.Id).Select(g => g.Media!).ToListAsync();

    public static List<PhotoItem> Compose(MediaAsset? main, IEnumerable<MediaAsset>? extras)
    {
        var list = new List<PhotoItem>();
        if (main is not null) list.Add(new PhotoItem(main.BaseName, MediaUrls.Alt(main)));
        AddExtras(list, extras, null);
        return list;
    }

    /// <summary>Variante pour les marchés et lieux de revente, dont la photo principale est un nom de fichier.</summary>
    public static List<PhotoItem> Compose(string? mainBaseName, IEnumerable<MediaAsset>? extras, string title)
    {
        var list = new List<PhotoItem>();
        if (!string.IsNullOrEmpty(mainBaseName)) list.Add(new PhotoItem(mainBaseName, title));
        AddExtras(list, extras, title);
        return list;
    }

    private static void AddExtras(List<PhotoItem> list, IEnumerable<MediaAsset>? extras, string? title)
    {
        foreach (var m in extras ?? [])
        {
            if (m.Status == MediaStatus.Hidden || m.Kind != MediaKind.Image || list.Any(p => p.BaseName == m.BaseName)) continue;
            var alt = title is not null && string.IsNullOrWhiteSpace(m.AltText) && string.IsNullOrWhiteSpace(m.Caption)
                ? $"{title} ({list.Count + 1})"
                : MediaUrls.Alt(m);
            list.Add(new PhotoItem(m.BaseName, alt));
        }
    }

    /// <summary>Retire les photos supplémentaires d'une fiche supprimée (enregistré par l'appelant).</summary>
    public async Task StageRemovalAsync(GalleryOwner owner, int ownerId) =>
        _db.GalleryPhotos.RemoveRange(await _db.GalleryPhotos.Where(g => g.Owner == owner && g.OwnerId == ownerId).ToListAsync());

    /// <summary>Enregistre les photos supplémentaires et retourne la photo principale à conserver sur la fiche.</summary>
    public Task<GallerySaveResult> SaveAsync(GalleryOwner owner, int ownerId, GalleryInput input, int? previousMain, int? main) =>
        SaveCoreAsync(owner, ownerId, input, previousMain, main, promote: main is null);

    public async Task<GallerySaveByNameResult> SaveAsync(GalleryOwner owner, int ownerId, GalleryInput input, string? previousMain, string? main)
    {
        async Task<int?> IdOf(string? name) => string.IsNullOrEmpty(name)
            ? null
            : await _db.MediaAssets.Where(m => m.BaseName == name).Select(m => (int?)m.Id).FirstOrDefaultAsync();

        var promote = string.IsNullOrEmpty(main);
        var result = await SaveCoreAsync(owner, ownerId, input, await IdOf(previousMain), await IdOf(main), promote);
        if (!promote || result.MainMediaId is not int id) return new(main, result.Errors);
        var promoted = await _db.MediaAssets.Where(m => m.Id == id).Select(m => m.BaseName).FirstAsync();
        return new(promoted, result.Errors);
    }

    private async Task<GallerySaveResult> SaveCoreAsync(GalleryOwner owner, int ownerId, GalleryInput input,
        int? previousMain, int? main, bool promote)
    {
        var errors = new List<string>();
        if (!input.Present) return new(main, errors);

        var rows = await _db.GalleryPhotos.Where(g => g.Owner == owner && g.OwnerId == ownerId)
            .OrderBy(g => g.SortOrder).ThenBy(g => g.Id).ToListAsync();
        var stored = rows.Select(r => r.MediaId).ToList();
        var removed = input.Remove.ToHashSet();
        var order = input.Keep.Where(stored.Contains).Union(stored).Where(id => !removed.Contains(id)).ToList();

        // La nouvelle photo principale sort des vignettes ; l'ancienne prend sa place.
        var promotedExtra = main is int chosen ? order.IndexOf(chosen) : -1;
        if (promotedExtra >= 0)
        {
            if (previousMain is int old && old != main && !order.Contains(old)) order[promotedExtra] = old;
            else order.RemoveAt(promotedExtra);
        }

        var picked = await _db.MediaAssets.Where(m => input.Add.Contains(m.Id) && m.Kind == MediaKind.Image)
            .Select(m => m.Id).ToListAsync();
        var refused = 0;
        void Append(int id)
        {
            if (id == main || order.Contains(id)) return;
            // Une photo de plus est acceptée tant qu'elle doit ensuite devenir la photo principale.
            if (order.Count >= MaxExtraPhotos + (promote ? 1 : 0)) refused++;
            else order.Add(id);
        }

        foreach (var id in input.Add.Where(picked.Contains)) Append(id);

        foreach (var file in input.Files.Where(f => f.Length > 0))
        {
            try
            {
                var baseName = await _media.SavePhotoAsync(file);
                var id = await _db.MediaAssets.Where(m => m.BaseName == baseName).Select(m => (int?)m.Id).FirstOrDefaultAsync();
                if (id is int added) Append(added);
            }
            catch (Exception ex) when (ex is InvalidOperationException or UnreadableImageException)
            {
                errors.Add($"{file.FileName} : {SiteText.Pick(ex.Message, "this photo could not be added (JPG, PNG or WebP up to 15 MB).")}");
            }
        }

        if (promote && order.Count > 0)
        {
            main = order[0];
            order.RemoveAt(0);
        }
        if (order.Count > MaxExtraPhotos)
        {
            refused += order.Count - MaxExtraPhotos;
            order.RemoveRange(MaxExtraPhotos, order.Count - MaxExtraPhotos);
        }
        if (refused > 0)
            errors.Add(SiteText.Pick($"{MaxExtraPhotos} photos supplémentaires au maximum : {refused} photo(s) non ajoutée(s).",
                $"{MaxExtraPhotos} extra photos at most: {refused} not added."));

        _db.GalleryPhotos.RemoveRange(rows.Where(r => !order.Contains(r.MediaId)));
        for (var i = 0; i < order.Count; i++)
        {
            var row = rows.FirstOrDefault(r => r.MediaId == order[i]);
            if (row is null) _db.GalleryPhotos.Add(new GalleryPhoto { Owner = owner, OwnerId = ownerId, MediaId = order[i], SortOrder = i });
            else row.SortOrder = i;
        }
        await _db.SaveChangesAsync();
        return new(main, errors);
    }
}
