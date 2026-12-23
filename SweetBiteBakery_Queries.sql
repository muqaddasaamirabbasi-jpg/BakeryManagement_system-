USE SweetBiteBakeryDB;

-- 1. Display all products
SELECT * FROM Products;

-- 2. Search products by name
SELECT * FROM Products
WHERE ProductName LIKE '%Chocolate%';

-- 3. Display all customers
SELECT * FROM Customers;

-- 4. Display all suppliers
SELECT * FROM Suppliers;

-- 5. Display all categories
SELECT * FROM Categories;

-- 6. Display all orders
SELECT * FROM Orders;

-- 7. Display orders with customer names
SELECT Orders.OrderID, Customers.CustomerName,
       Orders.OrderDate, Orders.TotalAmount,
       Orders.OrderStatus
FROM Orders
INNER JOIN Customers
ON Orders.CustomerID = Customers.CustomerID;

-- 8. Display products with low stock
SELECT ProductName, AvailableQuantity, MinimumStockLevel
FROM Products
WHERE AvailableQuantity <= MinimumStockLevel;