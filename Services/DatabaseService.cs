using ChocolateFactory.Models;
using ChocolateFactory.Infrastructure;
using ChocolateFactory.Models;
using Microsoft.Data.SqlClient;

namespace ChocolateFactory.Services;

public class DatabaseService
{
    public async Task<UserAccount?> LoginAsync(string email, string password)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        const string sql = """
    SELECT u.Id,
           u.Email,
           u.Full_Name,
           u.Role,
           u.fk_Client,
           u.fk_Employee,
           ISNULL(p.Title, '') AS PositionTitle
    FROM Users u
    LEFT JOIN Employee e ON e.Id = u.fk_Employee
    LEFT JOIN Position p ON p.Id = e.fk_Position
    WHERE u.Email = @Email AND u.Password = @Password;
    """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Email", email.Trim());
        command.Parameters.AddWithValue("@Password", password);

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return null;

        return new UserAccount
        {
            Id = Db.Int(reader, "Id"),
            Email = Db.Str(reader, "Email"),
            FullName = Db.Str(reader, "Full_Name"),
            Role = Db.Str(reader, "Role"),
            ClientId = Db.NullableInt(reader, "fk_Client"),
            EmployeeId = Db.NullableInt(reader, "fk_Employee"),
            PositionTitle = Db.Str(reader, "PositionTitle")
        };
    }

    public async Task RegisterAsync(string fullName, string phone, string email, string address, string password)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new Exception("Введите ФИО.");

        if (string.IsNullOrWhiteSpace(email))
            throw new Exception("Введите email.");

        if (string.IsNullOrWhiteSpace(password))
            throw new Exception("Введите пароль.");

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();
        var sqlTransaction = (SqlTransaction)transaction;

        try
        {
            await using var checkCommand = new SqlCommand(
                "SELECT COUNT(*) FROM Users WHERE Email = @Email;",
                connection,
                sqlTransaction);

            checkCommand.Parameters.AddWithValue("@Email", email.Trim());

            var exists = Convert.ToInt32(await checkCommand.ExecuteScalarAsync()) > 0;

            if (exists)
                throw new Exception("Пользователь с таким email уже существует.");

            await using var clientCommand = new SqlCommand("""
            INSERT INTO Client (Full_Name, Phone, Email, Address)
            OUTPUT INSERTED.Id
            VALUES (@FullName, @Phone, @Email, @Address);
            """, connection, sqlTransaction);

            clientCommand.Parameters.AddWithValue("@FullName", fullName.Trim());
            clientCommand.Parameters.AddWithValue("@Phone", phone.Trim());
            clientCommand.Parameters.AddWithValue("@Email", email.Trim());
            clientCommand.Parameters.AddWithValue("@Address", address.Trim());

            var clientId = Convert.ToInt32(await clientCommand.ExecuteScalarAsync());

            await using var userCommand = new SqlCommand("""
            INSERT INTO Users (Email, Password, Full_Name, Role, fk_Client)
            VALUES (@Email, @Password, @FullName, 'User', @ClientId);
            """, connection, sqlTransaction);

            userCommand.Parameters.AddWithValue("@Email", email.Trim());
            userCommand.Parameters.AddWithValue("@Password", password);
            userCommand.Parameters.AddWithValue("@FullName", fullName.Trim());
            userCommand.Parameters.AddWithValue("@ClientId", clientId);

            await userCommand.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<Product>> GetProductsAsync()
    {
        var result = new List<Product>();

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        const string sql = """
        SELECT ep.Id,
               ep.Product_Name,
               ISNULL(ep.Weight_grams, 0) AS Weight_grams,
               ISNULL(ep.Shelf_Life_days, 0) AS Shelf_Life_days,
               ISNULL(ep.Package_Type, '') AS Package_Type,
               ISNULL(ep.Price, 0) AS Price,
               ep.fk_Batch,
               ep.fk_Variety_Chocolate,
               ep.fk_Additional_Ingredients,
               ep.fk_Type_Product,
               vc.Name AS VarietyName,
               tp.Name AS TypeName,
               ISNULL(SUM(s.Quantity), 0) AS StockQuantity
        FROM End_Product ep
        JOIN Variety_Chocolate vc ON vc.Id = ep.fk_Variety_Chocolate
        JOIN Type_Product tp ON tp.Id = ep.fk_Type_Product
        LEFT JOIN Storage s ON s.fk_End_Product = ep.Id
        GROUP BY ep.Id,
                 ep.Product_Name,
                 ep.Weight_grams,
                 ep.Shelf_Life_days,
                 ep.Package_Type,
                 ep.Price,
                 ep.fk_Batch,
                 ep.fk_Variety_Chocolate,
                 ep.fk_Additional_Ingredients,
                 ep.fk_Type_Product,
                 vc.Name,
                 tp.Name
        ORDER BY ep.Product_Name;
        """;

        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new Product
            {
                Id = Db.Int(reader, "Id"),
                ProductName = Db.Str(reader, "Product_Name"),
                WeightGrams = Db.Int(reader, "Weight_grams"),
                ShelfLifeDays = Db.Int(reader, "Shelf_Life_days"),
                PackageType = Db.Str(reader, "Package_Type"),
                Price = Db.Dec(reader, "Price"),
                StockQuantity = Db.Int(reader, "StockQuantity"),
                BatchId = Db.NullableInt(reader, "fk_Batch"),
                VarietyChocolateId = Db.Int(reader, "fk_Variety_Chocolate"),
                AdditionalIngredientsId = Db.NullableInt(reader, "fk_Additional_Ingredients"),
                TypeProductId = Db.Int(reader, "fk_Type_Product"),
                VarietyName = Db.Str(reader, "VarietyName"),
                TypeName = Db.Str(reader, "TypeName")
            });
        }

        return result;
    }

    public async Task<List<LookupItem>> GetLookupAsync(string table, string nameColumn)
    {
        var result = new List<LookupItem>();

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        var sql = $"SELECT Id, {nameColumn} AS Name FROM {table} ORDER BY {nameColumn};";

        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new LookupItem
            {
                Id = Db.Int(reader, "Id"),
                Name = Db.Str(reader, "Name")
            });
        }

        return result;
    }

    public Task<List<LookupItem>> GetStoresAsync()
    {
        return GetLookupAsync("Store", "Name");
    }

    public Task<List<LookupItem>> GetPositionsAsync()
    {
        return GetLookupAsync("Position", "Title");
    }

    public Task<List<LookupItem>> GetBatchesAsync()
    {
        return GetLookupAsync("Batch", "Batch_Code");
    }

    public Task<List<LookupItem>> GetVarietiesAsync()
    {
        return GetLookupAsync("Variety_Chocolate", "Name");
    }

    public Task<List<LookupItem>> GetIngredientsAsync()
    {
        return GetLookupAsync("Additional_Ingredients", "Name");
    }

    public Task<List<LookupItem>> GetProductTypesAsync()
    {
        return GetLookupAsync("Type_Product", "Name");
    }

    public async Task CreateOrderAsync(int clientId, int storeId, Product product, int quantity)
    {
        if (clientId <= 0)
            throw new Exception("У пользователя не найден клиент.");

        if (storeId <= 0)
            throw new Exception("Выберите магазин.");

        if (product == null || product.Id <= 0)
            throw new Exception("Выберите товар.");

        if (quantity <= 0)
            throw new Exception("Количество должно быть больше 0.");

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();
        var sqlTransaction = (SqlTransaction)transaction;

        try
        {
            await using var stockCommand = new SqlCommand(
                "SELECT ISNULL(SUM(Quantity), 0) FROM Storage WHERE fk_End_Product = @ProductId;",
                connection,
                sqlTransaction);

            stockCommand.Parameters.AddWithValue("@ProductId", product.Id);

            var stock = Convert.ToInt32(await stockCommand.ExecuteScalarAsync());

            if (stock < quantity)
                throw new Exception($"Недостаточно товара на складе. Доступно: {stock}");

            await using var requestCommand = new SqlCommand("""
            INSERT INTO Request (Request_Date, Status, fk_Client, fk_Store)
            OUTPUT INSERTED.Id
            VALUES (GETDATE(), 'Новый', @ClientId, @StoreId);
            """, connection, sqlTransaction);

            requestCommand.Parameters.AddWithValue("@ClientId", clientId);
            requestCommand.Parameters.AddWithValue("@StoreId", storeId);

            var requestId = Convert.ToInt32(await requestCommand.ExecuteScalarAsync());

            await using var itemCommand = new SqlCommand("""
            INSERT INTO Request_Item (fk_Request, fk_End_Product, Quantity, Price_At_Order)
            VALUES (@RequestId, @ProductId, @Quantity, @Price);
            """, connection, sqlTransaction);

            itemCommand.Parameters.AddWithValue("@RequestId", requestId);
            itemCommand.Parameters.AddWithValue("@ProductId", product.Id);
            itemCommand.Parameters.AddWithValue("@Quantity", quantity);
            itemCommand.Parameters.AddWithValue("@Price", product.Price);

            await itemCommand.ExecuteNonQueryAsync();

            await using var storageCommand = new SqlCommand("""
            UPDATE Storage
            SET Quantity = Quantity - @Quantity
            WHERE Id = (
                SELECT TOP 1 Id
                FROM Storage
                WHERE fk_End_Product = @ProductId AND Quantity >= @Quantity
                ORDER BY Stored_Date, Id
            );
            """, connection, sqlTransaction);

            storageCommand.Parameters.AddWithValue("@ProductId", product.Id);
            storageCommand.Parameters.AddWithValue("@Quantity", quantity);

            var updated = await storageCommand.ExecuteNonQueryAsync();

            if (updated == 0)
            {
                await using var simpleStorageCommand = new SqlCommand("""
                UPDATE TOP (1) Storage
                SET Quantity = Quantity - @Quantity
                WHERE fk_End_Product = @ProductId AND Quantity > 0;
                """, connection, sqlTransaction);

                simpleStorageCommand.Parameters.AddWithValue("@ProductId", product.Id);
                simpleStorageCommand.Parameters.AddWithValue("@Quantity", quantity);
                await simpleStorageCommand.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<Order>> GetOrdersAsync(int? clientId = null)
    {
        var rows = new List<(int Id, DateTime Date, string Status, string Client, string Store, string Product, int Quantity, decimal Price)>();

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        var sql = """
        SELECT r.Id,
               r.Request_Date,
               r.Status,
               c.Full_Name AS ClientName,
               st.Name AS StoreName,
               ep.Product_Name,
               ri.Quantity,
               ISNULL(ri.Price_At_Order, ep.Price) AS Price
        FROM Request r
        JOIN Client c ON c.Id = r.fk_Client
        JOIN Store st ON st.Id = r.fk_Store
        JOIN Request_Item ri ON ri.fk_Request = r.Id
        JOIN End_Product ep ON ep.Id = ri.fk_End_Product
        """;

        if (clientId != null)
        {
            sql += " WHERE r.fk_Client = @ClientId ";
        }

        sql += " ORDER BY r.Request_Date DESC;";

        await using var command = new SqlCommand(sql, connection);

        if (clientId != null)
            command.Parameters.AddWithValue("@ClientId", clientId.Value);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            rows.Add((
                Db.Int(reader, "Id"),
                Convert.ToDateTime(reader["Request_Date"]),
                Db.Str(reader, "Status"),
                Db.Str(reader, "ClientName"),
                Db.Str(reader, "StoreName"),
                Db.Str(reader, "Product_Name"),
                Db.Int(reader, "Quantity"),
                Db.Dec(reader, "Price")
            ));
        }

        return rows
            .GroupBy(x => x.Id)
            .Select(g =>
            {
                var first = g.First();

                return new Order
                {
                    Id = first.Id,
                    RequestDate = first.Date,
                    Status = first.Status,
                    ClientName = first.Client,
                    StoreName = first.Store,
                    Items = string.Join(", ", g.Select(x => $"{x.Product} x{x.Quantity}")),
                    Total = g.Sum(x => x.Quantity * x.Price)
                };
            })
            .OrderByDescending(x => x.RequestDate)
            .ToList();
    }

    public async Task ChangeOrderStatusAsync(int orderId, string status)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(
            "UPDATE Request SET Status = @Status WHERE Id = @Id;",
            connection);

        command.Parameters.AddWithValue("@Id", orderId);
        command.Parameters.AddWithValue("@Status", status);

        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteOrderAsync(int orderId)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();
        var sqlTransaction = (SqlTransaction)transaction;

        try
        {
            await using var command1 = new SqlCommand(
                "DELETE FROM Request_Item WHERE fk_Request = @Id;",
                connection,
                sqlTransaction);

            command1.Parameters.AddWithValue("@Id", orderId);
            await command1.ExecuteNonQueryAsync();

            await using var command2 = new SqlCommand(
                "DELETE FROM Request WHERE Id = @Id;",
                connection,
                sqlTransaction);

            command2.Parameters.AddWithValue("@Id", orderId);
            await command2.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<Employee>> GetEmployeesAsync()
    {
        var result = new List<Employee>();

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        const string sql = """
        SELECT e.Id,
               e.Full_Name,
               e.Birth_Date,
               e.Hire_Date,
               ISNULL(e.Phone, '') AS Phone,
               ISNULL(e.Email, '') AS Email,
               e.fk_Position,
               p.Title AS PositionTitle
        FROM Employee e
        JOIN Position p ON p.Id = e.fk_Position
        ORDER BY e.Full_Name;
        """;

        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new Employee
            {
                Id = Db.Int(reader, "Id"),
                FullName = Db.Str(reader, "Full_Name"),
                BirthDate = Db.Date(reader, "Birth_Date"),
                HireDate = Db.Date(reader, "Hire_Date"),
                Phone = Db.Str(reader, "Phone"),
                Email = Db.Str(reader, "Email"),
                PositionId = Db.Int(reader, "fk_Position"),
                PositionTitle = Db.Str(reader, "PositionTitle")
            });
        }

        return result;
    }

    public async Task AddEmployeeAsync(Employee employee)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        const string sql = """
        INSERT INTO Employee (Full_Name, Birth_Date, Hire_Date, Phone, Email, fk_Position)
        VALUES (@FullName, @BirthDate, @HireDate, @Phone, @Email, @PositionId);
        """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@FullName", employee.FullName);
        command.Parameters.AddWithValue("@BirthDate", (object?)employee.BirthDate ?? DBNull.Value);
        command.Parameters.AddWithValue("@HireDate", (object?)employee.HireDate ?? DBNull.Value);
        command.Parameters.AddWithValue("@Phone", employee.Phone);
        command.Parameters.AddWithValue("@Email", employee.Email);
        command.Parameters.AddWithValue("@PositionId", employee.PositionId);

        await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateEmployeeAsync(Employee employee)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        const string sql = """
        UPDATE Employee
        SET Full_Name = @FullName,
            Birth_Date = @BirthDate,
            Hire_Date = @HireDate,
            Phone = @Phone,
            Email = @Email,
            fk_Position = @PositionId
        WHERE Id = @Id;
        """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", employee.Id);
        command.Parameters.AddWithValue("@FullName", employee.FullName);
        command.Parameters.AddWithValue("@BirthDate", (object?)employee.BirthDate ?? DBNull.Value);
        command.Parameters.AddWithValue("@HireDate", (object?)employee.HireDate ?? DBNull.Value);
        command.Parameters.AddWithValue("@Phone", employee.Phone);
        command.Parameters.AddWithValue("@Email", employee.Email);
        command.Parameters.AddWithValue("@PositionId", employee.PositionId);

        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteEmployeeAsync(int employeeId)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();
        var sqlTransaction = (SqlTransaction)transaction;

        try
        {
            await using var command1 = new SqlCommand(
                "DELETE FROM Log_Process WHERE fk_Employee = @Id;",
                connection,
                sqlTransaction);

            command1.Parameters.AddWithValue("@Id", employeeId);
            await command1.ExecuteNonQueryAsync();

            await using var command2 = new SqlCommand(
                "DELETE FROM Employee WHERE Id = @Id;",
                connection,
                sqlTransaction);

            command2.Parameters.AddWithValue("@Id", employeeId);
            await command2.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task AddProductAsync(Product product)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();
        var sqlTransaction = (SqlTransaction)transaction;

        try
        {
            await using var command = new SqlCommand("""
            INSERT INTO End_Product
            (
                Product_Name,
                Weight_grams,
                Shelf_Life_days,
                Package_Type,
                Price,
                fk_Batch,
                fk_Variety_Chocolate,
                fk_Additional_Ingredients,
                fk_Type_Product
            )
            OUTPUT INSERTED.Id
            VALUES
            (
                @ProductName,
                @WeightGrams,
                @ShelfLifeDays,
                @PackageType,
                @Price,
                @BatchId,
                @VarietyId,
                @IngredientId,
                @TypeId
            );
            """, connection, sqlTransaction);

            command.Parameters.AddWithValue("@ProductName", product.ProductName);
            command.Parameters.AddWithValue("@WeightGrams", product.WeightGrams);
            command.Parameters.AddWithValue("@ShelfLifeDays", product.ShelfLifeDays);
            command.Parameters.AddWithValue("@PackageType", product.PackageType);
            command.Parameters.AddWithValue("@Price", product.Price);
            command.Parameters.AddWithValue("@BatchId", (object?)product.BatchId ?? DBNull.Value);
            command.Parameters.AddWithValue("@VarietyId", product.VarietyChocolateId);
            command.Parameters.AddWithValue("@IngredientId", (object?)product.AdditionalIngredientsId ?? DBNull.Value);
            command.Parameters.AddWithValue("@TypeId", product.TypeProductId);

            var productId = Convert.ToInt32(await command.ExecuteScalarAsync());

            await InsertStorageAsync(connection, sqlTransaction, productId, product.StockQuantity);

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateProductAsync(Product product)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();
        var sqlTransaction = (SqlTransaction)transaction;

        try
        {
            await using var command = new SqlCommand("""
            UPDATE End_Product
            SET Product_Name = @ProductName,
                Weight_grams = @WeightGrams,
                Shelf_Life_days = @ShelfLifeDays,
                Package_Type = @PackageType,
                Price = @Price,
                fk_Batch = @BatchId,
                fk_Variety_Chocolate = @VarietyId,
                fk_Additional_Ingredients = @IngredientId,
                fk_Type_Product = @TypeId
            WHERE Id = @Id;
            """, connection, sqlTransaction);

            command.Parameters.AddWithValue("@Id", product.Id);
            command.Parameters.AddWithValue("@ProductName", product.ProductName);
            command.Parameters.AddWithValue("@WeightGrams", product.WeightGrams);
            command.Parameters.AddWithValue("@ShelfLifeDays", product.ShelfLifeDays);
            command.Parameters.AddWithValue("@PackageType", product.PackageType);
            command.Parameters.AddWithValue("@Price", product.Price);
            command.Parameters.AddWithValue("@BatchId", (object?)product.BatchId ?? DBNull.Value);
            command.Parameters.AddWithValue("@VarietyId", product.VarietyChocolateId);
            command.Parameters.AddWithValue("@IngredientId", (object?)product.AdditionalIngredientsId ?? DBNull.Value);
            command.Parameters.AddWithValue("@TypeId", product.TypeProductId);

            await command.ExecuteNonQueryAsync();

            await using var deleteStorageCommand = new SqlCommand(
                "DELETE FROM Storage WHERE fk_End_Product = @Id;",
                connection,
                sqlTransaction);

            deleteStorageCommand.Parameters.AddWithValue("@Id", product.Id);
            await deleteStorageCommand.ExecuteNonQueryAsync();

            await InsertStorageAsync(connection, sqlTransaction, product.Id, product.StockQuantity);

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteProductAsync(int productId)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();
        var sqlTransaction = (SqlTransaction)transaction;

        try
        {
            await using var command1 = new SqlCommand(
                "DELETE FROM Storage WHERE fk_End_Product = @Id;",
                connection,
                sqlTransaction);

            command1.Parameters.AddWithValue("@Id", productId);
            await command1.ExecuteNonQueryAsync();

            await using var command2 = new SqlCommand(
                "DELETE FROM Request_Item WHERE fk_End_Product = @Id;",
                connection,
                sqlTransaction);

            command2.Parameters.AddWithValue("@Id", productId);
            await command2.ExecuteNonQueryAsync();

            await using var command3 = new SqlCommand(
                "DELETE FROM End_Product WHERE Id = @Id;",
                connection,
                sqlTransaction);

            command3.Parameters.AddWithValue("@Id", productId);
            await command3.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static async Task InsertStorageAsync(SqlConnection connection, SqlTransaction transaction, int productId, int quantity)
    {
        if (quantity <= 0)
            return;

        await using var storehouseCommand = new SqlCommand(
            "SELECT TOP 1 Id FROM Storehouse ORDER BY Id;",
            connection,
            transaction);

        var storehouseIdObject = await storehouseCommand.ExecuteScalarAsync();

        if (storehouseIdObject == null)
            return;

        var storehouseId = Convert.ToInt32(storehouseIdObject);

        await using var command = new SqlCommand("""
        INSERT INTO Storage (Quantity, Stored_Date, fk_End_Product, fk_Storehouse)
        VALUES (@Quantity, GETDATE(), @ProductId, @StorehouseId);
        """, connection, transaction);

        command.Parameters.AddWithValue("@Quantity", quantity);
        command.Parameters.AddWithValue("@ProductId", productId);
        command.Parameters.AddWithValue("@StorehouseId", storehouseId);

        await command.ExecuteNonQueryAsync();
    }
    public async Task<List<EmployeeTask>> GetEmployeeTasksAsync(int employeeId)
    {
        var result = new List<EmployeeTask>();

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        const string sql = """
    SELECT t.Id,
           t.Title,
           ISNULL(t.Description, '') AS Description,
           t.Status,
           t.Created_Date,
           t.Deadline,
           t.fk_Employee,
           e.Full_Name AS EmployeeName,
           p.Title AS PositionTitle
    FROM Employee_Task t
    JOIN Employee e ON e.Id = t.fk_Employee
    JOIN Position p ON p.Id = e.fk_Position
    WHERE t.fk_Employee = @EmployeeId
    ORDER BY t.Created_Date DESC;
    """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@EmployeeId", employeeId);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(ReadEmployeeTask(reader));
        }

        return result;
    }

    public async Task<List<EmployeeTask>> GetAllEmployeeTasksAsync()
    {
        var result = new List<EmployeeTask>();

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        const string sql = """
    SELECT t.Id,
           t.Title,
           ISNULL(t.Description, '') AS Description,
           t.Status,
           t.Created_Date,
           t.Deadline,
           t.fk_Employee,
           e.Full_Name AS EmployeeName,
           p.Title AS PositionTitle
    FROM Employee_Task t
    JOIN Employee e ON e.Id = t.fk_Employee
    JOIN Position p ON p.Id = e.fk_Position
    ORDER BY t.Created_Date DESC;
    """;

        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(ReadEmployeeTask(reader));
        }

        return result;
    }

    public async Task AddEmployeeTaskAsync(
        int employeeId,
        string title,
        string description,
        DateTime? deadline)
    {
        if (employeeId <= 0)
            throw new Exception("Выберите сотрудника.");

        if (string.IsNullOrWhiteSpace(title))
            throw new Exception("Введите название задачи.");

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        const string sql = """
    INSERT INTO Employee_Task
    (
        Title,
        Description,
        Status,
        Created_Date,
        Deadline,
        fk_Employee
    )
    VALUES
    (
        @Title,
        @Description,
        N'Назначена',
        GETDATE(),
        @Deadline,
        @EmployeeId
    );
    """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Title", title.Trim());
        command.Parameters.AddWithValue("@Description", description.Trim());
        command.Parameters.AddWithValue("@Deadline", (object?)deadline ?? DBNull.Value);
        command.Parameters.AddWithValue("@EmployeeId", employeeId);

        await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateEmployeeTaskStatusAsync(int taskId, string status)
    {
        if (taskId <= 0)
            throw new Exception("Выберите задачу.");

        if (string.IsNullOrWhiteSpace(status))
            throw new Exception("Выберите статус.");

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        const string sql = """
    UPDATE Employee_Task
    SET Status = @Status
    WHERE Id = @Id;
    """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", taskId);
        command.Parameters.AddWithValue("@Status", status);

        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteEmployeeTaskAsync(int taskId)
    {
        if (taskId <= 0)
            throw new Exception("Выберите задачу.");

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(
            "DELETE FROM Employee_Task WHERE Id = @Id;",
            connection);

        command.Parameters.AddWithValue("@Id", taskId);

        await command.ExecuteNonQueryAsync();
    }

    private static EmployeeTask ReadEmployeeTask(SqlDataReader reader)
    {
        return new EmployeeTask
        {
            Id = Db.Int(reader, "Id"),
            Title = Db.Str(reader, "Title"),
            Description = Db.Str(reader, "Description"),
            Status = Db.Str(reader, "Status"),
            CreatedDate = Convert.ToDateTime(reader["Created_Date"]),
            Deadline = Db.Date(reader, "Deadline"),
            EmployeeId = Db.Int(reader, "fk_Employee"),
            EmployeeName = Db.Str(reader, "EmployeeName"),
            PositionTitle = Db.Str(reader, "PositionTitle")
        };
    }
}