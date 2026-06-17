CREATE DATABASE GIA
GO

USE GIA
GO

CREATE TABLE Roles
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE
)
GO

CREATE TABLE Users
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Surname NVARCHAR(100) NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    Patronymic NVARCHAR(100),
    Login NVARCHAR(50) NOT NULL UNIQUE,
    Password NVARCHAR(50) NOT NULL,
    RoleId INT NOT NULL,
    FOREIGN KEY (RoleId) REFERENCES Roles(Id)
)
GO

CREATE TABLE Categories
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE
)
GO

CREATE TABLE Manufacturers
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(150) NOT NULL UNIQUE
)
GO

CREATE TABLE Suppliers
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(150) NOT NULL UNIQUE
)
GO

CREATE TABLE Units
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE
)
GO

CREATE TABLE Products
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Article NVARCHAR(50) NOT NULL UNIQUE,
    Name NVARCHAR(200) NOT NULL,
    CategoryId INT NOT NULL,
    Description NVARCHAR(500),
    ManufacturerId INT NOT NULL,
    SupplierId INT NOT NULL,
    Price DECIMAL(10,2) NOT NULL,
    UnitId INT NOT NULL,
    Quantity INT NOT NULL DEFAULT 0,
    Discount INT NOT NULL DEFAULT 0,
    ImagePath NVARCHAR(300),

    FOREIGN KEY (CategoryId) REFERENCES Categories(Id),
    FOREIGN KEY (ManufacturerId) REFERENCES Manufacturers(Id),
    FOREIGN KEY (SupplierId) REFERENCES Suppliers(Id),
    FOREIGN KEY (UnitId) REFERENCES Units(Id),
    CHECK (Price >= 0),
    CHECK (Quantity >= 0),
    CHECK (Discount >= 0 AND Discount <= 100)
)
GO

CREATE TABLE PickupPoints
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Address NVARCHAR(300) NOT NULL
)
GO

CREATE TABLE Orders
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT,
    PickupPointId INT,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
    Status NVARCHAR(50) NOT NULL DEFAULT N'Новый',

    FOREIGN KEY (UserId) REFERENCES Users(Id),
    FOREIGN KEY (PickupPointId) REFERENCES PickupPoints(Id)
)
GO

CREATE TABLE OrderItems
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL DEFAULT 1,

    FOREIGN KEY (OrderId) REFERENCES Orders(Id) ON DELETE CASCADE,
    FOREIGN KEY (ProductId) REFERENCES Products(Id),
    CHECK (Quantity > 0)
)
GO

CREATE VIEW ProductView AS
SELECT
    Id,
    Article,
    Name,
    CategoryId,
    (SELECT Name FROM Categories WHERE Id = CategoryId) AS Category,
    Description,
    ManufacturerId,
    (SELECT Name FROM Manufacturers WHERE Id = ManufacturerId) AS Manufacturer,
    SupplierId,
    (SELECT Name FROM Suppliers WHERE Id = SupplierId) AS Supplier,
    Price,
    UnitId,
    (SELECT Name FROM Units WHERE Id = UnitId) AS Unit,
    Quantity,
    Discount,
    ImagePath,
    CAST(Price * (100 - Discount) / 100 AS DECIMAL(10,2)) AS FinalPrice
FROM Products
GO

INSERT INTO Roles (Name) VALUES
(N'Клиент'),
(N'Менеджер'),
(N'Администратор')
GO

INSERT INTO Users (Surname, Name, Patronymic, Login, Password, RoleId) VALUES
(N'Иванов', N'Иван', N'Иванович', N'client', N'client', 1),
(N'Петров', N'Петр', N'Петрович', N'manager', N'manager', 2),
(N'Сидоров', N'Сидор', N'Сидорович', N'admin', N'admin', 3)
GO

INSERT INTO Categories (Name) VALUES
(N'Кроссовки'),
(N'Ботинки'),
(N'Туфли'),
(N'Сандалии')
GO

INSERT INTO Manufacturers (Name) VALUES
(N'ООО Производитель 1'),
(N'ООО Производитель 2'),
(N'ИП Производитель 3')
GO

INSERT INTO Suppliers (Name) VALUES
(N'ООО Поставщик Север'),
(N'ООО Поставщик Юг'),
(N'ИП Обувной склад')
GO

INSERT INTO Units (Name) VALUES
(N'пара'),
(N'шт')
GO

INSERT INTO Products
(Article, Name, CategoryId, Description, ManufacturerId, SupplierId, Price, UnitId, Quantity, Discount, ImagePath)
VALUES
(N'T001', N'Кроссовки базовые', 1, N'Повседневная модель', 1, 1, 3500, 1, 15, 0, N'Resources\picture.png'),
(N'T002', N'Ботинки зимние', 2, N'Теплая модель для зимы', 2, 2, 7200, 1, 4, 20, N'Resources\picture.png'),
(N'T003', N'Туфли классические', 3, N'Классическая модель', 3, 1, 5100, 1, 0, 10, N'Resources\picture.png'),
(N'T004', N'Сандалии летние', 4, N'Легкая летняя обувь', 1, 3, 2400, 1, 9, 16, N'Resources\picture.png')
GO

INSERT INTO PickupPoints (Name, Address) VALUES
(N'Пункт выдачи 1', N'г. Москва, ул. Примерная, д. 1')
GO

INSERT INTO Orders (UserId, PickupPointId, Status) VALUES
(1, 1, N'Новый')
GO

INSERT INTO OrderItems (OrderId, ProductId, Quantity) VALUES
(1, 1, 1)
GO

SELECT * FROM Roles
SELECT * FROM Users
SELECT * FROM ProductView
GO

USE master
GO

drop database GIA