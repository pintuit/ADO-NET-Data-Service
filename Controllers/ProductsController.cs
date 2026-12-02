using AdoNetDataService.Models;
using AdoNetDataService.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace AdoNetDataService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private const string ProductsCacheKey = "products:list";
    private readonly ProductRepository _repository;
    private readonly IMemoryCache _cache;
    private readonly int _cacheMinutes;

    public ProductsController(
        ProductRepository repository,
        IMemoryCache cache,
        IConfiguration configuration)
    {
        _repository = repository;
        _cache = cache;
        _cacheMinutes = Math.Clamp(
            configuration.GetValue<int?>("CacheSettings:ProductsExpirationMinutes") ?? 5,
            1, 60);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (!_cache.TryGetValue(ProductsCacheKey, out List<Product>? products))
        {
            products = await _repository.GetAllAsync();
            _cache.Set(ProductsCacheKey, products,
                TimeSpan.FromMinutes(_cacheMinutes));
        }

        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (id <= 0) return BadRequest(new { message = "Enter a valid product ID." });

        var product = await _repository.GetByIdAsync(id);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateProductRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ProductName) ||
            request.Price < 0 || request.StockQuantity < 0)
        {
            return BadRequest(new { message = "Enter a name, a non-negative price and a non-negative stock quantity." });
        }

        var product = new Product
        {
            ProductName = request.ProductName.Trim(),
            Price = request.Price,
            StockQuantity = request.StockQuantity
        };

        product.ProductId = await _repository.AddAsync(product);
        _cache.Remove(ProductsCacheKey);

        return CreatedAtAction(nameof(GetById), new { id = product.ProductId }, product);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateProductRequest request)
    {
        if (id <= 0 || string.IsNullOrWhiteSpace(request.ProductName) ||
            request.Price < 0 || request.StockQuantity < 0)
        {
            return BadRequest(new { message = "Check the product ID and supplied values." });
        }

        var product = new Product
        {
            ProductId = id,
            ProductName = request.ProductName.Trim(),
            Price = request.Price,
            StockQuantity = request.StockQuantity
        };

        if (!await _repository.UpdateAsync(product)) return NotFound();

        _cache.Remove(ProductsCacheKey);
        return Ok(new { message = "Product updated." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0) return BadRequest(new { message = "Enter a valid product ID." });
        if (!await _repository.DeleteAsync(id)) return NotFound();

        _cache.Remove(ProductsCacheKey);
        return Ok(new { message = "Product deleted." });
    }

    [HttpGet("dataset")]
    public IActionResult GetAsDataSet()
    {
        var data = _repository.GetProductsDataSet();
        return Ok(data.Tables["Products"]);
    }

    [HttpPost("{id:int}/restock")]
    public async Task<IActionResult> Restock(int id, [FromQuery] int quantity)
    {
        if (id <= 0 || quantity <= 0)
            return BadRequest(new { message = "Product ID and quantity must be greater than zero." });

        if (!await _repository.RestockProductAsync(id, quantity)) return NotFound();

        _cache.Remove(ProductsCacheKey);
        return Ok(new { message = "Stock updated and movement recorded." });
    }
}
