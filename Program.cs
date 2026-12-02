using AdoNetDataService.Repositories;
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<ProductRepository>();

var app = builder.Build();

app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    message = "Product data service is running.",
    endpoints = new[]
    {
        "GET /api/products",
        "GET /api/products/{id}",
        "POST /api/products",
        "PUT /api/products/{id}",
        "DELETE /api/products/{id}",
        "POST /api/products/{id}/restock"
    }
}));

app.Run();
