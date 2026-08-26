using System.Windows;
using NoteManager.Models;
using NoteManager.Services;

namespace NoteManager;

public partial class PasswordWindow : Window
{
    private readonly AppSettings _settings;

    public PasswordWindow()
    {
        InitializeComponent();
        _settings = SettingsService.Load();
        if (!_settings.HasPassword)
        {
            OldBox.IsEnabled = false;
            OldLabel.Text = "尚未设置密码，直接输入新密码即可：";
        }
        Loaded += (_, _) => (OldBox.IsEnabled ? OldBox : NewBox).Focus();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (_settings.HasPassword &&
            !PasswordService.Verify(OldBox.Password, _settings.PasswordHash!, _settings.PasswordSalt!))
        {
            HintText.Text = "原密码错误。";
            OldBox.Focus();
            return;
        }
        if (NewBox.Password.Length < 4)
        {
            HintText.Text = "新密码长度至少 4 位。";
            NewBox.Focus();
            return;
        }
        if (NewBox.Password != ConfirmBox.Password)
        {
            HintText.Text = "两次输入的新密码不一致。";
            ConfirmBox.Focus();
            return;
        }

        var (hash, salt) = PasswordService.HashPassword(NewBox.Password);
        _settings.PasswordHash = hash;
        _settings.PasswordSalt = salt;
        SettingsService.Save(_settings);
        MessageBox.Show(this, "密码已更新，下次启动时需要输入新密码。", "提示",
            MessageBoxButton.OK, MessageBoxImage.Information);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
