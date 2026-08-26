using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Input;
using NoteManager.Models;
using NoteManager.Services;

namespace NoteManager.ViewModels;

/// <summary>主窗口视图模型：目录树、标签页、增删改查与容量管理。</summary>
public class MainViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private readonly NoteService _notes;

    public MainViewModel(AppSettings settings)
    {
        _settings = settings;
        _notes = new NoteService(SettingsService.NotesDir);
        LimitMB = settings.CapacityLimitMB;

        NewNoteCommand = new RelayCommand(p => CreateNoteAt(p as TreeNode ?? SelectedNode));
        NewFolderCommand = new RelayCommand(p => CreateFolderAt(p as TreeNode ?? SelectedNode));
        RenameCommand = new RelayCommand(p => Rename(p as TreeNode ?? SelectedNode), p => CanEdit((p as TreeNode) ?? SelectedNode));
        DeleteCommand = new RelayCommand(p => Delete(p as TreeNode ?? SelectedNode), p => CanEdit((p as TreeNode) ?? SelectedNode));
        SaveCommand = new RelayCommand(_ => Save(ActiveTab));
        CloseTabCommand = new RelayCommand(p => CloseTab(p as NoteTabViewModel));
        OpenSettingsCommand = new RelayCommand(_ => OpenSettingsRequested?.Invoke(this, EventArgs.Empty));
        ChangePasswordCommand = new RelayCommand(_ => ChangePasswordRequested?.Invoke(this, EventArgs.Empty));

        Root = BuildTree();
        RefreshStats();
    }

    /// <summary>请求打开容量设置窗口。</summary>
    public event EventHandler? OpenSettingsRequested;

    /// <summary>请求打开修改密码窗口。</summary>
    public event EventHandler? ChangePasswordRequested;

    public FolderNode Root { get; private set; }
    public ObservableCollection<NoteTabViewModel> Tabs { get; } = new();

    /// <summary>容量限制（MB），0 表示不限制。</summary>
    public double LimitMB { get; private set; }

    public long TotalBytes { get; private set; }
    public int NoteCount { get; private set; }
    public string StatusText { get; private set; } = "";

    private TreeNode? _selectedNode;
    public TreeNode? SelectedNode
    {
        get => _selectedNode;
        set
        {
            if (SetProperty(ref _selectedNode, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    private NoteTabViewModel? _activeTab;
    public NoteTabViewModel? ActiveTab
    {
        get => _activeTab;
        set => SetProperty(ref _activeTab, value);
    }

    public ICommand NewNoteCommand { get; }
    public ICommand NewFolderCommand { get; }
    public ICommand RenameCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CloseTabCommand { get; }
    public ICommand OpenSettingsCommand { get; }
    public ICommand ChangePasswordCommand { get; }

    // ---------- 目录树 ----------

    private FolderNode BuildTree()
    {
        var root = new FolderNode(null, "我的笔记", _notes.NotesRoot, isRoot: true) { IsExpanded = true };
        PopulateFolder(root);
        return root;
    }

    private void PopulateFolder(FolderNode folder)
    {
        foreach (var dir in Directory.EnumerateDirectories(folder.FullPath)
                     .OrderBy(p => p, StringComparer.CurrentCulture))
        {
            var node = new FolderNode(folder, Path.GetFileName(dir), dir);
            PopulateFolder(node);
            folder.Children.Add(node);
        }
        foreach (var file in Directory.EnumerateFiles(folder.FullPath, "*.md")
                     .OrderBy(p => p, StringComparer.CurrentCulture))
        {
            folder.Children.Add(new NoteNode(folder, Path.GetFileNameWithoutExtension(file), file)
            {
                IsEncrypted = NoteCryptoService.IsEncryptedFile(file)
            });
        }
    }

    private void RefreshTree()
    {
        var expanded = new HashSet<string>();
        CollectExpanded(Root, expanded);
        Root = BuildTree();
        RestoreExpanded(Root, expanded);
        OnPropertyChanged(nameof(Root));
    }

    private static void CollectExpanded(FolderNode folder, HashSet<string> set)
    {
        if (folder.IsExpanded) set.Add(folder.FullPath);
        foreach (var child in folder.Children.OfType<FolderNode>())
            CollectExpanded(child, set);
    }

    private static void RestoreExpanded(FolderNode folder, HashSet<string> set)
    {
        folder.IsExpanded = set.Contains(folder.FullPath);
        foreach (var child in folder.Children.OfType<FolderNode>())
            RestoreExpanded(child, set);
    }

    // ---------- 增删改查 ----------

    public void CreateNoteAt(TreeNode? node)
    {
        var parentPath = node switch
        {
            FolderNode f => f.FullPath,
            NoteNode n => Path.GetDirectoryName(n.FullPath)!,
            _ => _notes.NotesRoot
        };

        var title = InputDialog.Show("新建笔记", "笔记标题：", "新建笔记");
        if (string.IsNullOrWhiteSpace(title)) return;

        try
        {
            var path = _notes.CreateNote(parentPath, title);
            RefreshTree();
            var created = FindNoteNode(path);
            if (created != null) OpenNote(created);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"创建笔记失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void CreateFolderAt(TreeNode? node)
    {
        var parentPath = node switch
        {
            FolderNode f => f.FullPath,
            NoteNode n => Path.GetDirectoryName(n.FullPath)!,
            _ => _notes.NotesRoot
        };

        var name = InputDialog.Show("新建文件夹", "文件夹名称：", "新建文件夹");
        if (string.IsNullOrWhiteSpace(name)) return;

        try
        {
            _notes.CreateFolder(parentPath, name);
            RefreshTree();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"创建文件夹失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void Rename(TreeNode? node)
    {
        if (!CanEdit(node)) return;
        var newName = InputDialog.Show("重命名", "新名称：", node!.Name);
        if (string.IsNullOrWhiteSpace(newName) || newName == node.Name) return;

        try
        {
            var oldPath = node.FullPath;
            var newPath = _notes.Rename(oldPath, newName);
            RemapTabPaths(oldPath, newPath);
            RefreshTree();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"重命名失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void Delete(TreeNode? node)
    {
        if (!CanEdit(node)) return;
        var prompt = node!.IsFolder
            ? $"确定删除文件夹「{node.Name}」吗？\n文件夹内的所有笔记将被一并删除。"
            : $"确定删除笔记「{node.Name}」吗？";
        if (MessageBox.Show(prompt, "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        var affected = Tabs.Where(t =>
                string.Equals(t.FilePath, node.FullPath, StringComparison.OrdinalIgnoreCase) ||
                t.FilePath.StartsWith(node.FullPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            .ToList();
        foreach (var tab in affected)
            Tabs.Remove(tab);

        try
        {
            _notes.Delete(node.FullPath);
            RefreshTree();
            RefreshStats();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"删除失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>打开笔记（已打开则切换到对应标签页）；加密笔记先验证密码。</summary>
    public void OpenNote(NoteNode? node)
    {
        if (node == null) return;
        var existing = Tabs.FirstOrDefault(t => string.Equals(t.FilePath, node.FullPath, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            ActiveTab = existing;
            return;
        }

        var raw = _notes.ReadContent(node.FullPath);
        if (node.IsEncrypted)
        {
            string? password;
            string? plain;
            while (true)
            {
                password = PasswordDialog.Show("打开加密笔记", $"笔记「{node.Name}」已加密，请输入密码：");
                if (password == null) return; // 用户取消
                plain = NoteCryptoService.Decrypt(raw, password);
                if (plain != null) break;
                MessageBox.Show("密码错误，请重试。", "密码错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            Tabs.Add(new NoteTabViewModel(node.FullPath, plain, true, password));
        }
        else
        {
            Tabs.Add(new NoteTabViewModel(node.FullPath, raw, false, null));
        }
        ActiveTab = Tabs.Last();
    }

    /// <summary>保存标签页内容（加密笔记先加密）；超过容量限制时拒绝保存。返回是否成功。</summary>
    public bool Save(NoteTabViewModel? tab)
    {
        if (tab == null) return false;
        try
        {
            var finalContent = tab.IsEncrypted
                ? NoteCryptoService.Encrypt(tab.Content, tab.Password ?? "")
                : tab.Content;
            var newBytes = Encoding.UTF8.GetByteCount(finalContent);
            var oldLen = File.Exists(tab.FilePath) ? new FileInfo(tab.FilePath).Length : 0;
            var projected = TotalBytes - oldLen + newBytes;

            if (LimitMB > 0 && projected > LimitMB * 1024 * 1024)
            {
                MessageBox.Show(
                    $"保存失败：笔记总容量将超出限制（{LimitMB:0.##} MB）。\n请删除部分内容、删除旧笔记或调大容量限制。",
                    "容量超出限制", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            _notes.WriteContent(tab.FilePath, finalContent);
            tab.MarkSaved();
            RefreshStats();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"保存失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    /// <summary>关闭标签页；有未保存修改时先询问。</summary>
    public void CloseTab(NoteTabViewModel? tab)
    {
        if (tab == null) return;
        if (tab.IsDirty)
        {
            var result = MessageBox.Show($"笔记「{tab.Title}」有未保存的修改，是否保存？",
                "关闭前确认", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (result == MessageBoxResult.Cancel) return;
            if (result == MessageBoxResult.Yes && !Save(tab)) return;
        }
        Tabs.Remove(tab);
        if (ActiveTab == tab)
            ActiveTab = Tabs.LastOrDefault();
    }

    // ---------- 单笔记密码保护 ----------

    /// <summary>为未加密笔记设置密码（内容加密存储）。</summary>
    public void SetNotePassword(NoteNode node)
    {
        if (node.IsEncrypted) return;
        var password = PromptNewPassword("设置笔记密码");
        if (password == null) return;

        try
        {
            var tab = GetOpenTab(node.FullPath);
            var content = tab?.Content ?? _notes.ReadContent(node.FullPath);
            _notes.WriteContent(node.FullPath, NoteCryptoService.Encrypt(content, password));
            tab?.MarkEncrypted(password);
            RefreshTree();
            RefreshStats();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"设置密码失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>修改加密笔记的密码。</summary>
    public void ChangeNotePassword(NoteNode node)
    {
        if (!node.IsEncrypted) return;
        var current = PasswordDialog.Show("验证当前密码", $"请输入笔记「{node.Name}」的当前密码：");
        if (current == null) return;

        try
        {
            var tab = GetOpenTab(node.FullPath);
            string content;
            if (tab != null)
            {
                if (tab.Password != current)
                {
                    MessageBox.Show("密码错误。", "密码错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                content = tab.Content;
            }
            else
            {
                var plain = NoteCryptoService.Decrypt(_notes.ReadContent(node.FullPath), current);
                if (plain == null)
                {
                    MessageBox.Show("密码错误。", "密码错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                content = plain;
            }

            var password = PromptNewPassword("修改笔记密码");
            if (password == null) return;
            _notes.WriteContent(node.FullPath, NoteCryptoService.Encrypt(content, password));
            tab?.MarkEncrypted(password);
            RefreshTree();
            RefreshStats();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"修改密码失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>取消加密笔记的密码保护（内容恢复为明文存储）。</summary>
    public void RemoveNotePassword(NoteNode node)
    {
        if (!node.IsEncrypted) return;
        var current = PasswordDialog.Show("验证当前密码", $"请输入笔记「{node.Name}」的当前密码：");
        if (current == null) return;

        try
        {
            var tab = GetOpenTab(node.FullPath);
            string content;
            if (tab != null)
            {
                if (tab.Password != current)
                {
                    MessageBox.Show("密码错误。", "密码错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                content = tab.Content;
            }
            else
            {
                var plain = NoteCryptoService.Decrypt(_notes.ReadContent(node.FullPath), current);
                if (plain == null)
                {
                    MessageBox.Show("密码错误。", "密码错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                content = plain;
            }

            _notes.WriteContent(node.FullPath, content);
            tab?.MarkDecrypted();
            RefreshTree();
            RefreshStats();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"取消密码保护失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private NoteTabViewModel? GetOpenTab(string filePath) =>
        Tabs.FirstOrDefault(t => string.Equals(t.FilePath, filePath, StringComparison.OrdinalIgnoreCase));

    /// <summary>弹出两次输入框校验新密码，返回新密码；取消返回 null。</summary>
    private static string? PromptNewPassword(string title)
    {
        while (true)
        {
            var password = PasswordDialog.Show(title, "新密码（至少 4 位）：");
            if (password == null) return null;
            if (password.Length < 4)
            {
                MessageBox.Show("密码长度至少 4 位。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                continue;
            }
            var confirm = PasswordDialog.Show(title, "请再次输入新密码：");
            if (confirm == null) return null;
            if (password != confirm)
            {
                MessageBox.Show("两次输入的密码不一致，请重试。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                continue;
            }
            return password;
        }
    }

    /// <summary>设置容量限制（MB，0 表示不限制）并持久化。</summary>
    public void SetLimit(double mb)
    {
        LimitMB = mb;
        _settings.CapacityLimitMB = mb;
        SettingsService.Save(_settings);
        RefreshStats();
    }

    public void RefreshStats()
    {
        TotalBytes = _notes.GetTotalBytes();
        NoteCount = _notes.GetNoteCount();
        Root.RefreshSizes();

        var used = FolderNode.FormatSize(TotalBytes);
        var limitText = LimitMB > 0 ? $"{used} / {LimitMB:0.##} MB" : $"{used}（未限制）";
        StatusText = $"笔记 {NoteCount} 篇　已用 {limitText}";
        OnPropertyChanged(nameof(StatusText));
    }

    private static bool CanEdit(TreeNode? node) => node is { } n && !n.IsRoot;

    private void RemapTabPaths(string oldPath, string newPath)
    {
        foreach (var tab in Tabs)
        {
            if (string.Equals(tab.FilePath, oldPath, StringComparison.OrdinalIgnoreCase))
                tab.UpdatePath(newPath);
            else if (tab.FilePath.StartsWith(oldPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                tab.UpdatePath(newPath + tab.FilePath.Substring(oldPath.Length));
        }
    }

    private NoteNode? FindNoteNode(string path) => FindNoteNode(Root, path);

    private static NoteNode? FindNoteNode(FolderNode folder, string path)
    {
        foreach (var child in folder.Children)
        {
            if (child is NoteNode n && string.Equals(n.FullPath, path, StringComparison.OrdinalIgnoreCase))
                return n;
            if (child is FolderNode f)
            {
                var found = FindNoteNode(f, path);
                if (found != null) return found;
            }
        }
        return null;
    }
}
