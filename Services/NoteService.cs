using System;
using System.IO;
using System.Text;

namespace NoteManager.Services;

/// <summary>
/// 笔记文件系统操作：笔记以 <c>Notes</c> 目录下的目录树 + <c>.md</c> 文件存储，
/// 支持新建、重命名、删除、读写，以及总容量统计。
/// </summary>
public class NoteService
{
    public NoteService(string notesRoot)
    {
        NotesRoot = notesRoot;
        Directory.CreateDirectory(notesRoot);
    }

    /// <summary>笔记根目录。</summary>
    public string NotesRoot { get; }

    /// <summary>将名称清洗为合法的文件名（去掉非法字符与首尾空白）。</summary>
    public static string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        name = name.Trim().TrimEnd('.');
        return string.IsNullOrWhiteSpace(name) ? "未命名" : name;
    }

    /// <summary>统计所有笔记（.md 文件）的总字节数。</summary>
    public long GetTotalBytes()
    {
        long total = 0;
        foreach (var file in Directory.EnumerateFiles(NotesRoot, "*.md", SearchOption.AllDirectories))
            total += new FileInfo(file).Length;
        return total;
    }

    /// <summary>统计笔记总数。</summary>
    public int GetNoteCount() =>
        Directory.EnumerateFiles(NotesRoot, "*.md", SearchOption.AllDirectories).Count();

    /// <summary>在指定目录下创建笔记，返回文件路径（重名时自动追加序号）。</summary>
    public string CreateNote(string? parentDir, string title)
    {
        var dir = parentDir ?? NotesRoot;
        Directory.CreateDirectory(dir);
        var path = GetUniquePath(dir, SanitizeFileName(title) + ".md", isDir: false);
        File.WriteAllText(path, string.Empty, new UTF8Encoding(false));
        return path;
    }

    /// <summary>在指定目录下创建文件夹，返回文件夹路径。</summary>
    public string CreateFolder(string? parentDir, string name)
    {
        var dir = parentDir ?? NotesRoot;
        var path = Path.Combine(dir, SanitizeFileName(name));
        Directory.CreateDirectory(path);
        return path;
    }

    public string ReadContent(string filePath) =>
        File.Exists(filePath) ? File.ReadAllText(filePath) : string.Empty;

    public void WriteContent(string filePath, string content) =>
        File.WriteAllText(filePath, content, new UTF8Encoding(false));

    /// <summary>重命名文件或文件夹，返回新的路径。</summary>
    public string Rename(string path, string newName)
    {
        var name = SanitizeFileName(newName);
        var isDir = Directory.Exists(path);
        var parent = Path.GetDirectoryName(path)!;
        var newPath = Path.Combine(parent, isDir ? name : name + ".md");
        if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(newPath), StringComparison.OrdinalIgnoreCase))
            return path;
        var target = GetUniquePath(parent, Path.GetFileName(newPath), isDir);
        if (isDir) Directory.Move(path, target);
        else File.Move(path, target);
        return target;
    }

    /// <summary>递归删除文件或文件夹。</summary>
    public void Delete(string path)
    {
        if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        else if (File.Exists(path)) File.Delete(path);
    }

    private static string GetUniquePath(string dir, string fileName, bool isDir)
    {
        var candidate = Path.Combine(dir, fileName);
        if (isDir ? !Directory.Exists(candidate) : !File.Exists(candidate))
            return candidate;
        var name = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);
        for (var i = 1; ; i++)
        {
            candidate = Path.Combine(dir, $"{name}({i}){ext}");
            if (isDir ? !Directory.Exists(candidate) : !File.Exists(candidate))
                return candidate;
        }
    }
}
