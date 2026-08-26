using System.Windows;
using System.Windows.Input;
using NoteManager.Models;
using NoteManager.Services;

namespace NoteManager;

public partial class LoginWindow : Window
{
    private readonly AppSettings _settings;

    public LoginWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        Loaded += (_, _) => PasswordBox.Focus();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (_settings.HasPassword &&
            PasswordService.Verify(PasswordBox.Password, _settings.PasswordHash!, _settings.PasswordSalt!))
        {
            DialogResult = true;
            return;
        }
        HintText.Text = "密码错误，请重试。";
        PasswordBox.Password = "";
        PasswordBox.Focus();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) =>
        DialogResult = false;

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            Ok_Click(sender, e);
    }
}
