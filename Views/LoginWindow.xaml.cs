using System.Windows;
using ChocolateFactory.Services;
using ChocolateFactory.ViewModels;

namespace ChocolateFactory.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel = new();
    private readonly DatabaseService _database = new();

    public LoginWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string email = _viewModel.Email?.Trim() ?? "";
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(email))
            {
                MessageBox.Show("Введите email.", "Ошибка входа");
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите пароль.", "Ошибка входа");
                return;
            }

            var user = await _database.LoginAsync(email, password);

            if (user == null)
            {
                MessageBox.Show("Неверный email или пароль.", "Ошибка входа");
                return;
            }

            try
            {
                Window nextWindow;

                if (user.IsAdmin)
                {
                    nextWindow = new AdminWindow(user);
                }
                else if (user.IsEmployee)
                {
                    nextWindow = new EmployeeMainWindow(user);
                }
                else
                {
                    nextWindow = new UserMainWindow(user);
                }

                nextWindow.Show();
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.ToString(),
                    "Ошибка открытия окна пользователя",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.ToString(),
                "Ошибка входа",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }

    private void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new RegisterWindow
        {
            Owner = this
        };

        window.ShowDialog();
    }
}