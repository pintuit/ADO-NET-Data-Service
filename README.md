# Custom ADO.NET Data Service

A small product-management API built with ASP.NET Core Web API, ADO.NET and SQL Server. The example is intentionally kept straightforward so each part is easy to follow and explain.

## What is included

- Connected ADO.NET operations using `SqlConnection`, `SqlCommand` and `SqlDataReader`.
- Parameterized SQL for all values supplied by a request.
- Disconnected retrieval using `SqlDataAdapter` and `DataSet`.
- A transaction that updates product stock and writes a stock-movement record together.
- In-memory caching for the product list. The expiry is configurable in `appsettings.json`.
- REST endpoints that return JSON.

## Requirements

- .NET 8 SDK
- SQL Server or SQL Server LocalDB
- Visual Studio 2022 or the `dotnet` command-line tools

## 1. Create the database

Open SQL Server Management Studio (or another SQL query tool), then run `Database/ProductServiceDb.sql`.

The default connection string uses LocalDB:

```text
Server=(localdb)\MSSQLLocalDB;Database=ProductServiceDb;Trusted_Connection=True;TrustServerCertificate=True;
```

If your SQL Server uses a different instance or login, update `ConnectionStrings:DefaultConnection` in `appsettings.json`.

## 2. Run the API

Open a terminal in this project folder and run:

```bash
dotnet restore
dotnet run
```

The console will show the local address where the API is listening. Open that address with `/` to see a short endpoint list.

## 3. Endpoints

| Method | URL | Purpose |
|---|---|---|
| GET | `/api/products` | List products (cached) |
| GET | `/api/products/1` | Get one product |
| POST | `/api/products` | Add a product |
| PUT | `/api/products/1` | Update a product |
| DELETE | `/api/products/1` | Delete a product |
| GET | `/api/products/dataset` | Return product rows retrieved through DataAdapter/DataSet |
| POST | `/api/products/1/restock?quantity=5` | Update stock and add a stock movement in one transaction |

### Example POST body

```json
{
  "productName": "Laptop Stand",
  "price": 799.00,
  "stockQuantity": 12
}
```

### Example PUT body

```json
{
  "productName": "Laptop Stand - Adjustable",
  "price": 999.00,
  "stockQuantity": 10
}
```

## 4. Cache setting

In `appsettings.json`:

```json
"CacheSettings": {
  "ProductsExpirationMinutes": 5
}
```

The product list is cached for this number of minutes. When a product is created, updated, deleted or restocked, the list cache is removed so the next request reads fresh data.

## How the assignment requirements are met

1. **Repository and CRUD:** `Repositories/ProductRepository.cs` contains create, read, update and delete methods. SQL values are passed as parameters.
2. **Disconnected retrieval:** `GetProductsDataSet()` uses `SqlDataAdapter.Fill()` to load a DataSet.
3. **Transactions:** `RestockProductAsync()` updates `Products` and inserts into `StockMovements` inside one SQL transaction. An error causes rollback.
4. **Web API:** `Controllers/ProductsController.cs` exposes more than three REST endpoints.
5. **Caching:** `IMemoryCache` stores the list endpoint result with configurable expiration.

## Notes for submission

- Change the connection string to match the SQL Server installed on your computer.
- Run the SQL script before starting the API.
- Test the endpoints with Swagger if you add the Swashbuckle package, or use Postman.
- Be ready to explain why DataReader is connected/forward-only, why DataSet is disconnected, and why the transaction rolls back if either stock operation fails.

This is a learning project. For a production system, add authentication/authorization, structured exception handling, logging, pagination, and stronger concurrency controls.
