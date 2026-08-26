using System.IO;

namespace NoteManager.ViewModels;

/// <summary>一个已打开的笔记标签页。</summary>
public class NoteTabViewModel : ObservableObject
{
    public NoteTabViewModel(string filePath, string content, bool isEncrypted, string? password)
    {
        FilePath = filePath;
        Title = Path.GetFileNameWithoutExtension(filePath);
        _content = content;
        SavedContent = content;
        IsEncrypted = isEncrypted;
        Password = password;
    }

    /// <summary>笔记文件完整路径。</summary>
    public string FilePath { get; private set; }

    public string Title { get; private set; }

    /// <summary>笔记是否加密存储。</summary>
    public bool IsEncrypted { get; private set; }

    /// <summary>当前笔记密码（仅保存在内存中，用于保存时重新加密）。</summary>
    public string? Password { get; private set; }

    /// <summary>上次保存时的内容快照（明文），用于判断是否修改。</summary>
    public string SavedContent { get; private set; }

    private string _content;
    public string Content
    {
        get => _content;
        set => SetProperty(ref _content, value);
    }

    private bool _isDirty;
    public bool IsDirty
    {
        get => _isDirty;
        set
        {
            if (SetProperty(ref _isDirty, value))
                OnPropertyChanged(nameof(HeaderText));
        }
    }

    public string HeaderText => IsDirty ? $"● {Title}" : Title;
    public string Tooltip => FilePath;

    /// <summary>保存完成后调用，更新内容快照。</summary>
    public void MarkSaved()
    {
        SavedContent = Content;
        IsDirty = false;
    }

    /// <summary>重命名后同步路径与标题。</summary>
    public void UpdatePath(string newPath)
    {
        FilePath = newPath;
        Title = Path.GetFileNameWithoutExtension(newPath);
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(HeaderText));
        OnPropertyChanged(nameof(Tooltip));
    }

    /// <summary>设置密码后启用加密状态。</summary>
    public void MarkEncrypted(string password)
    {
        IsEncrypted = true;
        Password = password;
    }

    /// <summary>取消密码保护后恢复明文状态。</summary>
    public void MarkDecrypted()
    {
        IsEncrypted = false;
        Password = null;
    }
}
