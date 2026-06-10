using System.Windows;
using ChocolateFactory.Services;
using ChocolateFactory.ViewModels;

namespace ChocolateFactory.Views;

public partial class RegisterWindow : Window
{
    private readonly RegisterViewModel _viewModel = new();
    private readonly DatabaseService _database = new();

    public RegisterWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    private async void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await _database.RegisterAsync(
                _viewModel.FullName,
                _viewModel.Phone,
                _viewModel.Email,
                _viewModel.Address,
                PasswordBox.Password);

            MessageBox.Show("Регистрация выполнена. Теперь можно войти.");
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка регистрации");
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}