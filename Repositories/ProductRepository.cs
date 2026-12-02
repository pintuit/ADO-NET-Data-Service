using System.Data;
using AdoNetDataService.Models;
using Microsoft.Data.SqlClient;

namespace AdoNetDataService.Repositories;

public class ProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("The DefaultConnection setting is missing.");
    }

    // Connected model: the connection stays open while the command runs.
    public async Task<List<Product>> GetAllAsync()
    {
        var products = new List<Product>();

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(
            "SELECT ProductId, ProductName, Price, StockQuantity FROM dbo.Products ORDER BY ProductId;",
            connection);

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            products.Add(ReadProduct(reader));
        }

        return products;
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(
            @"SELECT ProductId, ProductName, Price, StockQuantity
              FROM dbo.Products WHERE ProductId = @ProductId;", connection);

        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        return await reader.ReadAsync() ? ReadProduct(reader) : null;
    }

    public async Task<int> AddAsync(Product product)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(
            @"INSERT INTO dbo.Products (ProductName, Price, StockQuantity)
              OUTPUT INSERTED.ProductId
              VALUES (@ProductName, @Price, @StockQuantity);", connection);

        AddProductParameters(command, product);

        await connection.OpenAsync();
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    public async Task<bool> UpdateAsync(Product product)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(
            @"UPDATE dbo.Products
              SET ProductName = @ProductName, Price = @Price, StockQuantity = @StockQuantity
              WHERE ProductId = @ProductId;", connection);

        AddProductParameters(command, product);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = product.ProductId;

        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(
            "DELETE FROM dbo.Products WHERE ProductId = @ProductId;", connection);

        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync() > 0;
    }

    // Disconnected model: DataAdapter opens/fills/closes the connection as needed.
    public DataSet GetProductsDataSet()
    {
        var dataSet = new DataSet("ProductData");
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(
            @"SELECT ProductId, ProductName, Price, StockQuantity
              FROM dbo.Products ORDER BY ProductName;", connection);
        using var adapter = new SqlDataAdapter(command);

        adapter.Fill(dataSet, "Products");
        return dataSet;
    }

    // Both tables are changed in one transaction. Either both changes commit or neither does.
    public async Task<bool> RestockProductAsync(int productId, int quantity)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            await using var updateCommand = new SqlCommand(
                @"UPDATE dbo.Products
                  SET StockQuantity = StockQuantity + @Quantity
                  WHERE ProductId = @ProductId;",
                connection, transaction);

            updateCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = quantity;
            updateCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

            var changedRows = await updateCommand.ExecuteNonQueryAsync();
            if (changedRows == 0)
            {
                await transaction.RollbackAsync();
                return false;
            }

            await using var logCommand = new SqlCommand(
                @"INSERT INTO dbo.StockMovements (ProductId, QuantityAdded, CreatedAt)
                  VALUES (@ProductId, @Quantity, SYSUTCDATETIME());",
                connection, transaction);

            logCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
            logCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = quantity;
            await logCommand.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static Product ReadProduct(SqlDataReader reader) => new()
    {
        ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
        ProductName = reader.GetString(reader.GetOrdinal("ProductName")),
        Price = reader.GetDecimal(reader.GetOrdinal("Price")),
        StockQuantity = reader.GetInt32(reader.GetOrdinal("StockQuantity"))
    };

    private static void AddProductParameters(SqlCommand command, Product product)
    {
        command.Parameters.Add("@ProductName", SqlDbType.NVarChar, 120).Value = product.ProductName;
        command.Parameters.Add("@Price", SqlDbType.Decimal).Value = product.Price;
        command.Parameters["@Price"].Precision = 10;
        command.Parameters["@Price"].Scale = 2;
        command.Parameters.Add("@StockQuantity", SqlDbType.Int).Value = product.StockQuantity;
    }
}
