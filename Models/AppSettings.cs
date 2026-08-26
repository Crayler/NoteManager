using System.Text.Json.Serialization;

namespace NoteManager.Models;

/// <summary>应用设置（容量限制、密码）。</summary>
public class AppSettings
{
    /// <summary>容量限制（MB），0 或负数表示不限制。</summary>
    public double CapacityLimitMB { get; set; }

    /// <summary>密码哈希（Base64），为空表示未设置密码。</summary>
    public string? PasswordHash { get; set; }

    /// <summary>密码盐（Base64）。</summary>
    public string? PasswordSalt { get; set; }

    [JsonIgnore]
    public bool HasPassword => !string.IsNullOrEmpty(PasswordHash);
}
