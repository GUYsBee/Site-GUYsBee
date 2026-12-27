using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Distributed;
using SkiaSharp;

namespace GuysBee.Services;

public sealed class CardPublicationImages(IDistributedCache cache)
{
    public const int MaxBytes = 4_000_000;
    private const string Prefix = "meta-card:";

    public static async Task<byte[]?> ReadJpegAsync(IFormFile? image, CancellationToken ct)
    {
        if (image is not { Length: > 0 and <= MaxBytes, ContentType: "image/jpeg" }) return null;
        using var stream = new MemoryStream((int)image.Length);
        await image.CopyToAsync(stream, ct);
        var bytes = stream.ToArray();
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        if (codec is not { EncodedFormat: SKEncodedImageFormat.Jpeg, EncodedOrigin: SKEncodedOrigin.TopLeft }
            || codec.Info.Width != 1080 || codec.Info.Height is not (1080 or 1350)) return null;

        using var bitmap = new SKBitmap(codec.Info);
        return codec.GetPixels(bitmap.Info, bitmap.GetPixels()) == SKCodecResult.Success ? bytes : null;
    }

    public async Task<string> StageAsync(byte[] jpeg, CancellationToken ct)
    {
        var key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        await cache.SetAsync(Prefix + key, jpeg, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        }, ct);
        return key;
    }

    public Task<byte[]?> ReadAsync(string? key, CancellationToken ct) =>
        key is { Length: 64 } && key.All(Uri.IsHexDigit)
            ? cache.GetAsync(Prefix + key, ct) : Task.FromResult<byte[]?>(null);

    public Task RemoveAsync(string key) => cache.RemoveAsync(Prefix + key);
}
