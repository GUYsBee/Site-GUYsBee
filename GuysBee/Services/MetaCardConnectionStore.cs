using System.Security.Cryptography;
using System.Text.Json;
using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services;

public sealed class MetaCardConnectionStore(AppDbContext db, IDataProtectionProvider dataProtection, MetaCardOptions options,
    ILogger<MetaCardConnectionStore> logger)
{
    internal const string SettingKey = "social.cardPublishing";
    private readonly IDataProtector _protector = dataProtection.CreateProtector("GuysBee.MetaCardConnection.v1");

    public async Task<MetaCardConnection?> ReadAsync(CancellationToken ct)
    {
        var value = await db.SiteSettings.AsNoTracking().Where(s => s.Key == SettingKey)
            .Select(s => s.Value).SingleOrDefaultAsync(ct);
        if (value is null) return null;
        try
        {
            var connection = JsonSerializer.Deserialize<MetaCardConnection>(_protector.Unprotect(value));
            return connection?.AppId == options.AppId && connection.Targets.Facebook.Id == options.PageId ? connection : null;
        }
        catch (Exception e) when (e is CryptographicException or JsonException)
        {
            logger.LogWarning("The saved Meta connection could not be read. Reconnect the Meta accounts.");
            return null;
        }
    }

    public async Task SaveAsync(MetaCardConnection connection, CancellationToken ct)
    {
        var value = _protector.Protect(JsonSerializer.Serialize(connection));
        var setting = await db.SiteSettings.SingleOrDefaultAsync(s => s.Key == SettingKey, ct);
        if (setting is null) db.SiteSettings.Add(new SiteSetting { Key = SettingKey, Value = value });
        else setting.Value = value;
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveAsync(CancellationToken ct)
    {
        var setting = await db.SiteSettings.SingleOrDefaultAsync(s => s.Key == SettingKey, ct);
        if (setting is null) return;
        db.SiteSettings.Remove(setting);
        await db.SaveChangesAsync(ct);
    }
}
