CREATE DATABASE OrdersDb;
GO
USE OrdersDb;

-- Drop and recreate tables
DROP TABLE IF EXISTS OrderItems;
DROP TABLE IF EXISTS Orders;

CREATE TABLE Orders (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    CustomerName NVARCHAR(100),
    TotalAmount DECIMAL(18,2),
    Status NVARCHAR(50) DEFAULT 'Pending',
    CreatedAt DATETIME2 DEFAULT GETUTCDATE()
);

CREATE TABLE OrderItems (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT,
    ProductName NVARCHAR(100),
    Quantity INT,
    UnitPrice DECIMAL(18,2),
    FOREIGN KEY (OrderId) REFERENCES Orders(Id) ON DELETE CASCADE
);

-- Insert Orders
INSERT INTO Orders (CustomerName, TotalAmount, Status)
VALUES 
  ('Sathya', 500.00, 'Pending'),
  ('Ravi',   300.00, 'Shipped'),
  ('Priya',  150.00, 'Delivered');

-- Insert Items (no hardcoded IDs!)
INSERT INTO OrderItems (OrderId, ProductName, Quantity, UnitPrice)
SELECT Id, 'Pizza',  2, 200.00 FROM Orders WHERE CustomerName = 'Sathya'
UNION ALL
SELECT Id, 'Coke',   1, 100.00 FROM Orders WHERE CustomerName = 'Sathya'
UNION ALL
SELECT Id, 'Burger', 3, 100.00 FROM Orders WHERE CustomerName = 'Ravi'
UNION ALL
SELECT Id, 'Coffee', 1, 150.00 FROM Orders WHERE CustomerName = 'Priya';

SELECT * FROM Orders;
SELECT * FROM OrderItems;