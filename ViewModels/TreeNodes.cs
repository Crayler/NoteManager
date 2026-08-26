using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace NoteManager.ViewModels;

/// <summary>目录树节点基类。</summary>
public abstract class TreeNode : ObservableObject
{
    protected TreeNode(FolderNode? parent, string name, string fullPath)
    {
        Parent = parent;
        Name = name;
        FullPath = fullPath;
    }

    public FolderNode? Parent { get; }
    public string Name { get; set; }
    public string FullPath { get; }
    public virtual bool IsRoot => false;
    public bool IsFolder => this is FolderNode;

    private bool _isExpanded;
    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }
}

/// <summary>文件夹节点。</summary>
public class FolderNode : TreeNode
{
    private readonly bool _isRoot;

    public FolderNode(FolderNode? parent, string name, string fullPath, bool isRoot = false)
        : base(parent, name, fullPath) => _isRoot = isRoot;

    public override bool IsRoot => _isRoot;

    public ObservableCollection<TreeNode> Children { get; } = new();

    public long Size { get; private set; }
    public int NoteCount { get; private set; }

    public string SizeText => FormatSize(Size);
    public string Tooltip => $"{Name}（{NoteCount} 篇，{SizeText}）";

    public static string FormatSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.##} KB";
        return $"{bytes / (1024.0 * 1024.0):0.##} MB";
    }

    /// <summary>递归刷新本文件夹及子文件夹的容量与笔记数。</summary>
    public void RefreshSizes()
    {
        long size = 0;
        int count = 0;

        foreach (var file in new DirectoryInfo(FullPath).EnumerateFiles("*.md", SearchOption.TopDirectoryOnly))
        {
            size += file.Length;
            count++;
        }

        foreach (var child in Children.OfType<FolderNode>())
        {
            child.RefreshSizes();
            size += child.Size;
            count += child.NoteCount;
        }

        Size = size;
        NoteCount = count;
        OnPropertyChanged(nameof(SizeText));
        OnPropertyChanged(nameof(Tooltip));
    }
}

/// <summary>笔记节点。</summary>
public class NoteNode : TreeNode
{
    public NoteNode(FolderNode? parent, string name, string fullPath)
        : base(parent, name, fullPath) { }

    /// <summary>笔记是否为加密存储（文件内容以加密魔数头开头）。</summary>
    public bool IsEncrypted { get; set; }

    public long Size => new FileInfo(FullPath).Length;
    public string SizeText => FolderNode.FormatSize(Size);
}
