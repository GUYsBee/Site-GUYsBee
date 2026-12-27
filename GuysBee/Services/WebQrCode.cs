using System.Diagnostics.CodeAnalysis;
using System.Text;
using QRCoder;

namespace GuysBee.Services;

public static class WebQrCode
{
    public const int MaxBytes = 2000;

    public static bool IsWebLink([NotNullWhen(true)] string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.IsWellFormedOriginalString()
        && uri.Scheme is "http" or "https"
        && uri.Host.Length != 0 && uri.UserInfo.Length == 0;

    public static bool IsTooLong(string value) => Encoding.UTF8.GetByteCount(value) > MaxBytes;

    public static byte[] Png(string target)
    {
        using var data = QRCodeGenerator.GenerateQrCode(target, QRCodeGenerator.ECCLevel.M);
        using var qr = new PngByteQRCode(data);
        return qr.GetGraphic(12);
    }
}
