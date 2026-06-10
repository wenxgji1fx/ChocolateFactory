namespace ChocolateFactory.Models;

public class UserAccount
{
    public int Id { get; set; }

    public string Email { get; set; } = "";

    public string FullName { get; set; } = "";

    public string Role { get; set; } = "User";

    public int? ClientId { get; set; }

    public int? EmployeeId { get; set; }

    public string PositionTitle { get; set; } = "";

    public bool IsAdmin => Role.Equals("Admin", StringComparison.OrdinalIgnoreCase);

    public bool IsEmployee =>
        Role.Equals("Employee", StringComparison.OrdinalIgnoreCase) || EmployeeId != null;
}

public class LookupItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    public override string ToString()
    {
        return Name;
    }
}

public class Product
{
    public int Id { get; set; }
    public string ProductName { get; set; } = "";
    public int WeightGrams { get; set; }
    public int ShelfLifeDays { get; set; }
    public string PackageType { get; set; } = "";
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }

    public int? BatchId { get; set; }
    public int VarietyChocolateId { get; set; }
    public int? AdditionalIngredientsId { get; set; }
    public int TypeProductId { get; set; }

    public string VarietyName { get; set; } = "";
    public string TypeName { get; set; } = "";

    public string PriceText => $"{Price:0.00} ₽";
}

public class Employee
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public DateTime? BirthDate { get; set; }
    public DateTime? HireDate { get; set; }
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public int PositionId { get; set; }
    public string PositionTitle { get; set; } = "";
}

public class Order
{
    public int Id { get; set; }
    public DateTime RequestDate { get; set; }
    public string Status { get; set; } = "";
    public string ClientName { get; set; } = "";
    public string StoreName { get; set; } = "";
    public string Items { get; set; } = "";
    public decimal Total { get; set; }

    public string TotalText => $"{Total:0.00} ₽";
}

public class EmployeeTask
{
    public int Id { get; set; }

    public string Title { get; set; } = "";

    public string Description { get; set; } = "";

    public string Status { get; set; } = "";

    public DateTime CreatedDate { get; set; }

    public DateTime? Deadline { get; set; }

    public int EmployeeId { get; set; }

    public string EmployeeName { get; set; } = "";

    public string PositionTitle { get; set; } = "";

    public string DeadlineText =>
        Deadline == null ? "Без срока" : Deadline.Value.ToString("dd.MM.yyyy");
}