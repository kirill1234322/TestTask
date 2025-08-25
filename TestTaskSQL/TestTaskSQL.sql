
--  Создание базы данных

CREATE DATABASE TestDB;
GO

USE TestDB;
GO

-----------------------------------------------------
-- 1. Создание таблиц
-----------------------------------------------------

CREATE TABLE Agents (
    AgentId INT PRIMARY KEY IDENTITY,
    AgentName NVARCHAR(100) NOT NULL
);

CREATE TABLE Goods (
    GoodId INT PRIMARY KEY IDENTITY,
    GoodName NVARCHAR(100) NOT NULL
);

CREATE TABLE Colors (
    ColorId INT PRIMARY KEY IDENTITY,
    ColorName NVARCHAR(50) NOT NULL
);

CREATE TABLE Orders (
    OrderId INT PRIMARY KEY IDENTITY,
    AgentId INT NOT NULL FOREIGN KEY REFERENCES Agents(AgentId),
    CreateDate DATE NOT NULL
);

CREATE TABLE OrderDetails (
    OrderDetailId INT PRIMARY KEY IDENTITY,
    OrderId INT NOT NULL FOREIGN KEY REFERENCES Orders(OrderId),
    GoodId INT NOT NULL FOREIGN KEY REFERENCES Goods(GoodId),
    GoodCount INT NOT NULL
);

CREATE TABLE GoodProperties (
    PropertyId INT PRIMARY KEY IDENTITY,
    GoodId INT NOT NULL FOREIGN KEY REFERENCES Goods(GoodId),
    ColorId INT NOT NULL FOREIGN KEY REFERENCES Colors(ColorId),
    BDate DATE NOT NULL,
    EDate DATE NULL
);

-----------------------------------------------------
-- 2. Генерация данных
-----------------------------------------------------

-- Заполнение агентов
INSERT INTO Agents (AgentName)
SELECT 'Агент' + CAST(number AS NVARCHAR)
FROM master.dbo.spt_values WHERE type='P' AND number BETWEEN 1 AND 15;

-- Заполнение товаров
INSERT INTO Goods (GoodName)
SELECT 'Товар' + CAST(number AS NVARCHAR)
FROM master.dbo.spt_values WHERE type='P' AND number BETWEEN 1 AND 10;

-- Заполнение цветов
INSERT INTO Colors (ColorName)
VALUES ('Цвет1'), ('Цвет2'), ('Цвет3');

-- Пример свойств товаров
INSERT INTO GoodProperties (GoodId, ColorId, BDate, EDate)
VALUES (1, 1, '2020-01-01', '2020-12-31'),
       (1, 2, '2021-01-01', NULL),
       (2, 2, '2020-05-01', '2021-05-01'),
       (2, 3, '2021-06-01', NULL);

-----------------------------------------------------
-- 3. Запросы по условиям
-----------------------------------------------------

-- 1. Список товаров без цвета на заданную дату
DECLARE @CheckDate DATE = '2022-06-01';
SELECT g.GoodId, g.GoodName
FROM Goods g
LEFT JOIN GoodProperties p ON g.GoodId = p.GoodId
    AND @CheckDate BETWEEN p.BDate AND ISNULL(p.EDate, '9999-12-31')
WHERE p.PropertyId IS NULL;

-- 2. Проверка пересечений цветов у товаров
SELECT gp1.GoodId, gp1.ColorId, gp1.BDate, gp1.EDate, gp2.ColorId, gp2.BDate, gp2.EDate
FROM GoodProperties gp1
JOIN GoodProperties gp2 ON gp1.GoodId = gp2.GoodId AND gp1.PropertyId < gp2.PropertyId
WHERE gp1.BDate <= ISNULL(gp2.EDate,'9999-12-31')
  AND gp2.BDate <= ISNULL(gp1.EDate,'9999-12-31');

-- 3. Агенты с более чем 10 заказами в 2022
SELECT a.AgentId, a.AgentName, COUNT(*) AS OrderCount
FROM Orders o
JOIN Agents a ON o.AgentId = a.AgentId
WHERE YEAR(o.CreateDate) = 2022
GROUP BY a.AgentId, a.AgentName
HAVING COUNT(*) > 10;

-- 4. Агенты, у которых в последнем заказе нет Товар1 Цвет2
;WITH LastOrders AS (
    SELECT o.AgentId, MAX(o.CreateDate) AS LastDate
    FROM Orders o
    GROUP BY o.AgentId
)
SELECT a.AgentName, o.OrderId, SUM(od.GoodCount) AS TotalItems
FROM LastOrders lo
JOIN Orders o ON o.AgentId = lo.AgentId AND o.CreateDate = lo.LastDate
JOIN Agents a ON a.AgentId = lo.AgentId
JOIN OrderDetails od ON od.OrderId = o.OrderId
WHERE NOT EXISTS (
    SELECT 1 FROM OrderDetails od2
    JOIN GoodProperties gp ON gp.GoodId = od2.GoodId
    WHERE od2.OrderId = o.OrderId AND gp.ColorId = 2 AND od2.GoodId = 1
)
GROUP BY a.AgentName, o.OrderId;

-- 5. Накопительный итог продаж по месяцам (янв-март 2023)
;WITH MonthlySales AS (
    SELECT g.GoodName,
           EOMONTH(o.CreateDate) AS PeriodEnd,
           SUM(od.GoodCount) AS MonthlyCount
    FROM Orders o
    JOIN OrderDetails od ON o.OrderId = od.OrderId
    JOIN Goods g ON g.GoodId = od.GoodId
    WHERE o.CreateDate BETWEEN '2023-01-01' AND '2023-03-31'
    GROUP BY g.GoodName, EOMONTH(o.CreateDate)
)
SELECT PeriodEnd, GoodName, MonthlyCount,
       SUM(MonthlyCount) OVER (PARTITION BY GoodName ORDER BY PeriodEnd) AS RunningTotal
FROM MonthlySales;


