namespace AdoNetDataService.Models;

public class UpdateProductRequest
{
    public string ProductName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
}
