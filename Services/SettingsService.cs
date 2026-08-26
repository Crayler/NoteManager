using System;
using System.IO;
using System.Text.Json;
using NoteManager.Models;

namespace NoteManager.Services;

/// <summary>应用数据目录与设置文件的读写。</summary>
public static class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>应用数据根目录（%AppData%\NoteManager）。</summary>
    public static string DataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NoteManager");

    /// <summary>笔记文件存放目录。</summary>
    public static string NotesDir { get; } = Path.Combine(DataDir, "Notes");

    /// <summary>设置文件路径。</summary>
    public static string SettingsPath { get; } = Path.Combine(DataDir, "settings.json");

    public static AppSettings Load()
    {
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(NotesDir);
        if (!File.Exists(SettingsPath))
            return new AppSettings();
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(DataDir);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, JsonOptions));
    }
}
