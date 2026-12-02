CREATE DATABASE ProductServiceDb;
GO

USE ProductServiceDb;
GO

CREATE TABLE dbo.Products
(
    ProductId INT IDENTITY(1,1) PRIMARY KEY,
    ProductName NVARCHAR(120) NOT NULL,
    Price DECIMAL(10,2) NOT NULL CHECK (Price >= 0),
    StockQuantity INT NOT NULL CHECK (StockQuantity >= 0)
);
GO

CREATE TABLE dbo.StockMovements
(
    StockMovementId INT IDENTITY(1,1) PRIMARY KEY,
    ProductId INT NOT NULL,
    QuantityAdded INT NOT NULL CHECK (QuantityAdded > 0),
    CreatedAt DATETIME2 NOT NULL,
    CONSTRAINT FK_StockMovements_Products
        FOREIGN KEY (ProductId) REFERENCES dbo.Products(ProductId)
);
GO

INSERT INTO dbo.Products (ProductName, Price, StockQuantity)
VALUES
('Wireless Mouse', 599.00, 25),
('Keyboard', 899.00, 18),
('USB-C Cable', 249.00, 40);
GO
