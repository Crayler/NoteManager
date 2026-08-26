using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using NoteManager.Services;
using NoteManager.ViewModels;

namespace NoteManager;

public partial class SettingsWindow : Window
{
    private readonly MainViewModel _vm;

    public SettingsWindow(MainViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        Loaded += (_, _) => Populate();
    }

    private void Populate()
    {
        UsageText.Text = $"笔记总容量：{FolderNode.FormatSize(_vm.TotalBytes)}（{_vm.TotalBytes:N0} 字节）";
        CountText.Text = $"笔记总数：{_vm.NoteCount} 篇";

        var lines = new List<string>();
        foreach (var folder in _vm.Root.Children.OfType<FolderNode>())
            lines.Add($"{folder.Name}　{folder.NoteCount} 篇 / {folder.SizeText}");
        if (lines.Count == 0) lines.Add("（暂无目录）");
        BreakdownList.ItemsSource = lines;

        DataDirText.Text = SettingsService.DataDir;

        if (_vm.LimitMB > 0)
        {
            UnlimitedCheck.IsChecked = false;
            LimitBox.Text = _vm.LimitMB.ToString("0.##");
        }
        else
        {
            UnlimitedCheck.IsChecked = true;
            LimitBox.IsEnabled = false;
        }
    }

    private void Unlimited_Changed(object sender, RoutedEventArgs e) =>
        LimitBox.IsEnabled = UnlimitedCheck.IsChecked != true;

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        double mb;
        if (UnlimitedCheck.IsChecked == true)
        {
            mb = 0;
        }
        else if (!double.TryParse(LimitBox.Text.Trim(), out mb) || mb <= 0)
        {
            MessageBox.Show(this, "请输入大于 0 的容量上限（单位 MB）。", "输入无效",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _vm.SetLimit(mb);
        Populate();
        MessageBox.Show(this, "容量设置已保存。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OpenDataDir_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start("explorer.exe", SettingsService.DataDir);
        }
        catch
        {
            // 打开失败时忽略
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
