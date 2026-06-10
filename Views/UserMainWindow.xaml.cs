using System.Collections.ObjectModel;
using System.Windows;
using ChocolateFactory.Models;
using ChocolateFactory.Services;
using ChocolateFactory.ViewModels;

namespace ChocolateFactory.Views;

public partial class UserMainWindow : Window
{
    private readonly UserAccount _user;
    private readonly UserMainViewModel _viewModel = new();
    private readonly DatabaseService _database = new();

    public UserMainWindow(UserAccount user)
    {
        InitializeComponent();

        _user = user;

        _viewModel.WelcomeText = $"Добро пожаловать, {_user.FullName}!";

        DataContext = _viewModel;

        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        Replace(_viewModel.Products, await _database.GetProductsAsync());
        Replace(_viewModel.Stores, await _database.GetStoresAsync());
        Replace(_viewModel.MyOrders, await _database.GetOrdersAsync(_user.ClientId));

        if (_viewModel.SelectedStore == null)
            _viewModel.SelectedStore = _viewModel.Stores.FirstOrDefault();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка обновления");
        }
    }

    private async void CreateOrderButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_viewModel.SelectedProduct == null)
            {
                MessageBox.Show("Выберите товар.");
                return;
            }

            if (_viewModel.SelectedStore == null)
            {
                MessageBox.Show("Выберите магазин.");
                return;
            }

            await _database.CreateOrderAsync(
                _user.ClientId ?? 0,
                _viewModel.SelectedStore.Id,
                _viewModel.SelectedProduct,
                _viewModel.Quantity);

            MessageBox.Show("Заказ успешно оформлен.");

            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка оформления заказа");
        }
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        new LoginWindow().Show();
        Close();
    }

    private static void Replace<T>(ObservableCollection<T> collection, IEnumerable<T> values)
    {
        collection.Clear();

        foreach (var value in values)
        {
            collection.Add(value);
        }
    }
}