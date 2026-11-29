/*
    Comercial360 - esquema SQL Server
    Ejecute este archivo conectado a la base de datos destino (por ejemplo, Comercial360).
    El script crea las tablas que falten y agrega datos de demostracion sin borrar datos existentes.
    Las tasas y precios de los productos de ejemplo son ilustrativos, no reglas tributarias.
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Customers
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,
        DocumentType NVARCHAR(20) NOT NULL,
        DocumentNumber NVARCHAR(20) NOT NULL,
        Name NVARCHAR(200) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Customers_IsActive DEFAULT (1),
        CONSTRAINT UQ_Customers_Document UNIQUE (DocumentType, DocumentNumber)
    );
END;
GO

IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
        Code NVARCHAR(40) NOT NULL,
        Description NVARCHAR(200) NOT NULL,
        UnitNetPrice DECIMAL(18,2) NOT NULL,
        TaxRate DECIMAL(8,4) NOT NULL,
        Stock DECIMAL(18,3) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Products_IsActive DEFAULT (1),
        CONSTRAINT UQ_Products_Code UNIQUE (Code),
        CONSTRAINT CK_Products_UnitNetPrice CHECK (UnitNetPrice >= 0),
        CONSTRAINT CK_Products_TaxRate CHECK (TaxRate >= 0),
        CONSTRAINT CK_Products_Stock CHECK (Stock >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.Sales', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Sales
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Sales PRIMARY KEY,
        CustomerId UNIQUEIDENTIFIER NOT NULL,
        DocumentType NVARCHAR(30) NOT NULL,
        IdempotencyKey NVARCHAR(100) NOT NULL,
        RequestFingerprint NVARCHAR(64) NOT NULL,
        Status NVARCHAR(30) NOT NULL,
        Subtotal DECIMAL(18,2) NOT NULL,
        TaxTotal DECIMAL(18,2) NOT NULL,
        Total DECIMAL(18,2) NOT NULL,
        CreatedAtUtc DATETIMEOFFSET NOT NULL,
        CONSTRAINT UQ_Sales_IdempotencyKey UNIQUE (IdempotencyKey),
        CONSTRAINT FK_Sales_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
        CONSTRAINT CK_Sales_Totals CHECK (Subtotal >= 0 AND TaxTotal >= 0 AND Total >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.SaleLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SaleLines
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SaleLines PRIMARY KEY,
        SaleId UNIQUEIDENTIFIER NOT NULL,
        ProductId UNIQUEIDENTIFIER NOT NULL,
        DescriptionSnapshot NVARCHAR(200) NOT NULL,
        Quantity DECIMAL(18,3) NOT NULL,
        UnitNetPrice DECIMAL(18,2) NOT NULL,
        TaxRateSnapshot DECIMAL(8,4) NOT NULL,
        NetAmount DECIMAL(18,2) NOT NULL,
        TaxAmount DECIMAL(18,2) NOT NULL,
        Total DECIMAL(18,2) NOT NULL,
        CONSTRAINT FK_SaleLines_Sales FOREIGN KEY (SaleId) REFERENCES dbo.Sales(Id) ON DELETE CASCADE,
        CONSTRAINT FK_SaleLines_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id),
        CONSTRAINT CK_SaleLines_Quantity CHECK (Quantity > 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.StockMovements', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StockMovements
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_StockMovements PRIMARY KEY,
        ProductId UNIQUEIDENTIFIER NOT NULL,
        SaleId UNIQUEIDENTIFIER NOT NULL,
        Quantity DECIMAL(18,3) NOT NULL,
        CreatedAtUtc DATETIMEOFFSET NOT NULL,
        CONSTRAINT FK_StockMovements_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id),
        CONSTRAINT FK_StockMovements_Sales FOREIGN KEY (SaleId) REFERENCES dbo.Sales(Id)
    );
END;
GO

IF OBJECT_ID(N'dbo.ElectronicDocuments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ElectronicDocuments
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ElectronicDocuments PRIMARY KEY,
        SaleId UNIQUEIDENTIFIER NOT NULL,
        DocumentType NVARCHAR(30) NOT NULL,
        Status NVARCHAR(40) NOT NULL,
        ExternalReference NVARCHAR(200) NULL,
        CreatedAtUtc DATETIMEOFFSET NOT NULL,
        CONSTRAINT UQ_ElectronicDocuments_SaleId UNIQUE (SaleId),
        CONSTRAINT FK_ElectronicDocuments_Sales FOREIGN KEY (SaleId) REFERENCES dbo.Sales(Id)
    );
END;
GO

IF OBJECT_ID(N'dbo.OutboxMessages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OutboxMessages
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_OutboxMessages PRIMARY KEY,
        ElectronicDocumentId UNIQUEIDENTIFIER NOT NULL,
        EventType NVARCHAR(100) NOT NULL,
        Status NVARCHAR(30) NOT NULL,
        Attempts INT NOT NULL CONSTRAINT DF_OutboxMessages_Attempts DEFAULT (0),
        CreatedAtUtc DATETIMEOFFSET NOT NULL,
        CONSTRAINT FK_OutboxMessages_ElectronicDocuments
            FOREIGN KEY (ElectronicDocumentId) REFERENCES dbo.ElectronicDocuments(Id),
        CONSTRAINT CK_OutboxMessages_Attempts CHECK (Attempts >= 0)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE DocumentType = N'DNI' AND DocumentNumber = N'00000000')
BEGIN
    INSERT INTO dbo.Customers (Id, DocumentType, DocumentNumber, Name, IsActive)
    VALUES ('10000000-0000-0000-0000-000000000001', N'DNI', N'00000000', N'Cliente demostracion', 1);
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Code = N'DEMO-001')
BEGIN
    INSERT INTO dbo.Products (Id, Code, Description, UnitNetPrice, TaxRate, Stock, IsActive)
    VALUES ('20000000-0000-0000-0000-000000000001', N'DEMO-001', N'Producto de demostracion A', 100.00, 0.1800, 50.000, 1);
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Code = N'DEMO-002')
BEGIN
    INSERT INTO dbo.Products (Id, Code, Description, UnitNetPrice, TaxRate, Stock, IsActive)
    VALUES ('20000000-0000-0000-0000-000000000002', N'DEMO-002', N'Producto de demostracion B', 25.50, 0.1800, 100.000, 1);
END;
GO
