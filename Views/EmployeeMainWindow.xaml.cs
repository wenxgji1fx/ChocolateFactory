using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ChocolateFactory.Models;
using ChocolateFactory.Services;

namespace ChocolateFactory.Views;

public partial class EmployeeMainWindow : Window
{
    private readonly UserAccount _user;

    private readonly DatabaseService _database = new();

    public EmployeeMainWindow(UserAccount user)
    {
        InitializeComponent();

        _user = user;

        EmployeeInfoText.Text =
            $"Сотрудник: {_user.FullName}. Должность: {_user.PositionTitle}.";

        Loaded += async (_, _) =>
        {
            ConfigureTabsByPosition();
            await LoadDataAsync();
        };
    }

    private async Task LoadDataAsync()
    {
        if (_user.EmployeeId != null)
        {
            TasksGrid.ItemsSource =
                await _database.GetEmployeeTasksAsync(_user.EmployeeId.Value);
        }

        OrdersGrid.ItemsSource = await _database.GetOrdersAsync();

        StockGrid.ItemsSource = await _database.GetProductsAsync();

        ProductionGrid.ItemsSource = await _database.GetProductsAsync();
    }

    private void ConfigureTabsByPosition()
    {
        var position = (_user.PositionTitle ?? "").ToLower();

        var isDirector =
            position.Contains("директор") ||
            _user.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase);

        var isOrdersWorker =
            position.Contains("менедж") ||
            position.Contains("заказ") ||
            position.Contains("продав");

        var isStockWorker =
            position.Contains("кладовщик") ||
            position.Contains("склад");

        var isProductionWorker =
            position.Contains("технолог") ||
            position.Contains("оператор") ||
            position.Contains("обжар") ||
            position.Contains("формовщик") ||
            position.Contains("лаборант") ||
            position.Contains("производ") ||
            position.Contains("цех");

        if (!isDirector && !isOrdersWorker)
            MainTabs.Items.Remove(OrdersTab);

        if (!isDirector && !isStockWorker)
            MainTabs.Items.Remove(StockTab);

        if (!isDirector && !isProductionWorker)
            MainTabs.Items.Remove(ProductionTab);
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

    private async void SaveTaskStatusButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (TasksGrid.SelectedItem is not EmployeeTask task)
            {
                MessageBox.Show("Выберите задачу.");
                return;
            }

            if (TaskStatusBox.SelectedItem is not ComboBoxItem item)
            {
                MessageBox.Show("Выберите статус.");
                return;
            }

            var status = item.Content?.ToString() ?? "Назначена";

            await _database.UpdateEmployeeTaskStatusAsync(task.Id, status);

            MessageBox.Show("Статус задачи обновлен.");

            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка изменения задачи");
        }
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        new LoginWindow().Show();
        Close();
    }
}