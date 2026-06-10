using System.Collections.ObjectModel;
using System.Windows;
using ChocolateFactory.Models;
using ChocolateFactory.Services;
using ChocolateFactory.ViewModels;

namespace ChocolateFactory.Views;

public partial class AdminWindow : Window
{
    private readonly UserAccount _user;
    private readonly AdminViewModel _viewModel = new();
    private readonly DatabaseService _database = new();

    public AdminWindow(UserAccount user)
    {
        InitializeComponent();

        _user = user;

        DataContext = _viewModel;

        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        Replace(_viewModel.Orders, await _database.GetOrdersAsync());
        Replace(_viewModel.Products, await _database.GetProductsAsync());
        Replace(_viewModel.Employees, await _database.GetEmployeesAsync());

        Replace(_viewModel.Positions, await _database.GetPositionsAsync());
        Replace(_viewModel.Batches, await _database.GetBatchesAsync());
        Replace(_viewModel.Varieties, await _database.GetVarietiesAsync());
        Replace(_viewModel.Ingredients, await _database.GetIngredientsAsync());
        Replace(_viewModel.ProductTypes, await _database.GetProductTypesAsync());

        if (_viewModel.SelectedProduct == null)
        {
            _viewModel.SelectedProduct = CreateEmptyProduct();
            ResetBinding();
        }

        if (_viewModel.SelectedEmployee == null)
        {
            _viewModel.SelectedEmployee = CreateEmptyEmployee();
            ResetBinding();
        }
    }

    private Product CreateEmptyProduct()
    {
        return new Product
        {
            ProductName = "",
            WeightGrams = 100,
            ShelfLifeDays = 180,
            PackageType = "Фольга и коробка",
            Price = 100,
            StockQuantity = 50,
            BatchId = _viewModel.Batches.FirstOrDefault()?.Id,
            VarietyChocolateId = _viewModel.Varieties.FirstOrDefault()?.Id ?? 0,
            AdditionalIngredientsId = _viewModel.Ingredients.FirstOrDefault()?.Id,
            TypeProductId = _viewModel.ProductTypes.FirstOrDefault()?.Id ?? 0
        };
    }

    private Employee CreateEmptyEmployee()
    {
        return new Employee
        {
            FullName = "",
            Phone = "",
            Email = "",
            BirthDate = DateTime.Today.AddYears(-25),
            HireDate = DateTime.Today,
            PositionId = _viewModel.Positions.FirstOrDefault()?.Id ?? 0
        };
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

    private async void ChangeStatusButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_viewModel.SelectedOrder == null)
            {
                MessageBox.Show("Выберите заказ.");
                return;
            }

            await _database.ChangeOrderStatusAsync(
                _viewModel.SelectedOrder.Id,
                _viewModel.SelectedStatus);

            MessageBox.Show("Статус заказа изменен.");

            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка изменения статуса");
        }
    }

    private async void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_viewModel.SelectedOrder == null)
            {
                MessageBox.Show("Выберите заказ.");
                return;
            }

            var result = MessageBox.Show(
                "Удалить выбранный заказ?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            await _database.DeleteOrderAsync(_viewModel.SelectedOrder.Id);

            MessageBox.Show("Заказ удален.");

            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка удаления заказа");
        }
    }

    private void NewProductButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.SelectedProduct = CreateEmptyProduct();
        ResetBinding();
    }

    private async void AddProductButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_viewModel.SelectedProduct == null)
            {
                MessageBox.Show("Заполните карточку товара.");
                return;
            }

            await _database.AddProductAsync(_viewModel.SelectedProduct);

            MessageBox.Show("Товар добавлен.");

            _viewModel.SelectedProduct = CreateEmptyProduct();
            await LoadDataAsync();
            ResetBinding();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка добавления товара");
        }
    }

    private async void UpdateProductButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_viewModel.SelectedProduct == null || _viewModel.SelectedProduct.Id <= 0)
            {
                MessageBox.Show("Выберите товар из таблицы.");
                return;
            }

            await _database.UpdateProductAsync(_viewModel.SelectedProduct);

            MessageBox.Show("Товар изменен.");

            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка изменения товара");
        }
    }

    private async void DeleteProductButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_viewModel.SelectedProduct == null || _viewModel.SelectedProduct.Id <= 0)
            {
                MessageBox.Show("Выберите товар из таблицы.");
                return;
            }

            var result = MessageBox.Show(
                "Удалить выбранный товар?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            await _database.DeleteProductAsync(_viewModel.SelectedProduct.Id);

            MessageBox.Show("Товар удален.");

            _viewModel.SelectedProduct = CreateEmptyProduct();
            await LoadDataAsync();
            ResetBinding();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка удаления товара");
        }
    }

    private void NewEmployeeButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.SelectedEmployee = CreateEmptyEmployee();
        ResetBinding();
    }

    private async void AddEmployeeButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_viewModel.SelectedEmployee == null)
            {
                MessageBox.Show("Заполните карточку сотрудника.");
                return;
            }

            await _database.AddEmployeeAsync(_viewModel.SelectedEmployee);

            MessageBox.Show("Сотрудник добавлен.");

            _viewModel.SelectedEmployee = CreateEmptyEmployee();
            await LoadDataAsync();
            ResetBinding();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка добавления сотрудника");
        }
    }

    private async void UpdateEmployeeButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_viewModel.SelectedEmployee == null || _viewModel.SelectedEmployee.Id <= 0)
            {
                MessageBox.Show("Выберите сотрудника из таблицы.");
                return;
            }

            await _database.UpdateEmployeeAsync(_viewModel.SelectedEmployee);

            MessageBox.Show("Сотрудник изменен.");

            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка изменения сотрудника");
        }
    }

    private async void DeleteEmployeeButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_viewModel.SelectedEmployee == null || _viewModel.SelectedEmployee.Id <= 0)
            {
                MessageBox.Show("Выберите сотрудника из таблицы.");
                return;
            }

            var result = MessageBox.Show(
                "Удалить выбранного сотрудника?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            await _database.DeleteEmployeeAsync(_viewModel.SelectedEmployee.Id);

            MessageBox.Show("Сотрудник удален.");

            _viewModel.SelectedEmployee = CreateEmptyEmployee();
            await LoadDataAsync();
            ResetBinding();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка удаления сотрудника");
        }
    }

    private void TasksButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new TaskAssignmentWindow
        {
            Owner = this
        };

        window.ShowDialog();
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        new LoginWindow().Show();
        Close();
    }

    private void ResetBinding()
    {
        DataContext = null;
        DataContext = _viewModel;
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