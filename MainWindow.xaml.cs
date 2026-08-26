using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NoteManager.Models;
using NoteManager.Services;
using NoteManager.ViewModels;

namespace NoteManager;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    public MainWindow(AppSettings settings)
    {
        InitializeComponent();
        _vm = new MainViewModel(settings);
        DataContext = _vm;
        _vm.OpenSettingsRequested += (_, _) => OpenSettings();
        _vm.ChangePasswordRequested += (_, _) => OpenChangePassword();
    }

    private void OpenSettings() =>
        new SettingsWindow(_vm) { Owner = this }.ShowDialog();

    private void OpenChangePassword() =>
        new PasswordWindow() { Owner = this }.ShowDialog();

    private bool _rightClicking;

    private void NoteTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        _vm.SelectedNode = e.NewValue as TreeNode;
        // 右键选择节点仅用于弹出上下文菜单，不自动打开笔记
        if (_rightClicking)
        {
            _rightClicking = false;
            return;
        }
        if (e.NewValue is NoteNode note)
            _vm.OpenNote(note);
    }

    private void NoteTree_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e) =>
        _rightClicking = true;

    private void NoteTree_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) =>
        _rightClicking = false;

    private void NoteTree_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (NoteTree.SelectedItem is NoteNode note)
            _vm.OpenNote(note);
    }

    private void Editor_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox { DataContext: NoteTabViewModel tab } box)
        {
            if (box.Text != tab.SavedContent)
                tab.IsDirty = true;
            else if (tab.IsDirty)
                tab.IsDirty = false;
        }
    }

    // ---------- 右键菜单 ----------

    private static TreeNode? MenuNode(object sender) =>
        (sender as FrameworkElement)?.DataContext as TreeNode;

    private void Menu_Open_Click(object sender, RoutedEventArgs e)
    {
        if (MenuNode(sender) is NoteNode note)
            _vm.OpenNote(note);
    }

    private void Menu_NewNote_Click(object sender, RoutedEventArgs e) =>
        _vm.CreateNoteAt(MenuNode(sender));

    private void Menu_NewFolder_Click(object sender, RoutedEventArgs e) =>
        _vm.CreateFolderAt(MenuNode(sender));

    private void Menu_Rename_Click(object sender, RoutedEventArgs e) =>
        _vm.Rename(MenuNode(sender));

    private void Menu_Delete_Click(object sender, RoutedEventArgs e) =>
        _vm.Delete(MenuNode(sender));

    // ---------- 单笔记密码保护（右键菜单） ----------

    private void NoteTree_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        var node = (e.OriginalSource as FrameworkElement)?.DataContext as TreeNode;
        var isNote = node is NoteNode;
        var isEncrypted = node is NoteNode note && note.IsEncrypted;

        if (e.OriginalSource is FrameworkElement { ContextMenu: ContextMenu menu })
        {
            foreach (var item in menu.Items.OfType<MenuItem>())
            {
                switch (item.Tag as string)
                {
                    case "SetPassword":
                        item.Visibility = isNote && !isEncrypted ? Visibility.Visible : Visibility.Collapsed;
                        break;
                    case "ChangePassword":
                        item.Visibility = isNote && isEncrypted ? Visibility.Visible : Visibility.Collapsed;
                        break;
                    case "RemovePassword":
                        item.Visibility = isNote && isEncrypted ? Visibility.Visible : Visibility.Collapsed;
                        break;
                }
            }
        }
    }

    private void Menu_SetPassword_Click(object sender, RoutedEventArgs e)
    {
        if (MenuNode(sender) is NoteNode note)
            _vm.SetNotePassword(note);
    }

    private void Menu_ChangePassword_Click(object sender, RoutedEventArgs e)
    {
        if (MenuNode(sender) is NoteNode note)
            _vm.ChangeNotePassword(note);
    }

    private void Menu_RemovePassword_Click(object sender, RoutedEventArgs e)
    {
        if (MenuNode(sender) is NoteNode note)
            _vm.RemoveNotePassword(note);
    }

    // ---------- 菜单 ----------

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    private void About_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show(this,
            "学习笔记管理系统\n\n" +
            "功能：笔记增删改查、目录浏览、标签页编辑、容量统计与限制、密码保护。\n\n" +
            $"数据目录：{SettingsService.DataDir}",
            "关于", MessageBoxButton.OK, MessageBoxImage.Information);

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        var dirty = _vm.Tabs.Where(t => t.IsDirty).ToList();
        if (dirty.Count == 0) return;

        var result = MessageBox.Show(this,
            $"有 {dirty.Count} 个笔记尚未保存。\n\n是否保存全部？\n（选择“否”将丢弃未保存的修改）",
            "未保存的更改", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (result == MessageBoxResult.Cancel)
        {
            e.Cancel = true;
            return;
        }
        if (result == MessageBoxResult.Yes)
        {
            foreach (var tab in dirty)
                _vm.Save(tab);
        }
    }
}
