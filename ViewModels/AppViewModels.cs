using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ChocolateFactory.Models;

namespace ChocolateFactory.ViewModels;

public class BaseViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public class LoginViewModel : BaseViewModel
{
    private string _email = "";

    public string Email
    {
        get => _email;
        set
        {
            _email = value;
            OnPropertyChanged();
        }
    }
}

public class RegisterViewModel : BaseViewModel
{
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
}

public class UserMainViewModel : BaseViewModel
{
    private Product? _selectedProduct;
    private LookupItem? _selectedStore;
    private int _quantity = 1;
    private string _welcomeText = "";

    public ObservableCollection<Product> Products { get; } = new();
    public ObservableCollection<Order> MyOrders { get; } = new();
    public ObservableCollection<LookupItem> Stores { get; } = new();

    public Product? SelectedProduct
    {
        get => _selectedProduct;
        set
        {
            _selectedProduct = value;
            OnPropertyChanged();
        }
    }

    public LookupItem? SelectedStore
    {
        get => _selectedStore;
        set
        {
            _selectedStore = value;
            OnPropertyChanged();
        }
    }

    public int Quantity
    {
        get => _quantity;
        set
        {
            _quantity = value;
            OnPropertyChanged();
        }
    }

    public string WelcomeText
    {
        get => _welcomeText;
        set
        {
            _welcomeText = value;
            OnPropertyChanged();
        }
    }
}

public class AdminViewModel : BaseViewModel
{
    public ObservableCollection<Order> Orders { get; } = new();
    public ObservableCollection<Product> Products { get; } = new();
    public ObservableCollection<Employee> Employees { get; } = new();

    public ObservableCollection<LookupItem> Positions { get; } = new();
    public ObservableCollection<LookupItem> Batches { get; } = new();
    public ObservableCollection<LookupItem> Varieties { get; } = new();
    public ObservableCollection<LookupItem> Ingredients { get; } = new();
    public ObservableCollection<LookupItem> ProductTypes { get; } = new();

    public ObservableCollection<string> Statuses { get; } = new()
    {
        "Новый",
        "Обрабатывается",
        "Ожидает оплаты",
        "В пути",
        "Выполнен",
        "Отменен"
    };

    public Order? SelectedOrder { get; set; }
    public string SelectedStatus { get; set; } = "Новый";

    public Product? SelectedProduct { get; set; }
    public Employee? SelectedEmployee { get; set; }
}