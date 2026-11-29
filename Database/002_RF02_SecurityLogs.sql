/* RF02: ejecutar sobre la misma base del sistema. Es seguro volver a ejecutarlo. */
SET NOCOUNT ON;
GO
IF OBJECT_ID(N'dbo.SecurityLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityLogs
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SecurityLogs PRIMARY KEY,
        SaleId UNIQUEIDENTIFIER NOT NULL,
        ElectronicDocumentId UNIQUEIDENTIFIER NOT NULL,
        EventType NVARCHAR(50) NOT NULL,
        Actor NVARCHAR(200) NOT NULL,
        IpAddress NVARCHAR(45) NULL,
        TraceId NVARCHAR(100) NOT NULL,
        CreatedAtUtc DATETIMEOFFSET NOT NULL,
        CONSTRAINT UQ_SecurityLogs_SaleId UNIQUE (SaleId),
        CONSTRAINT FK_SecurityLogs_Sales FOREIGN KEY (SaleId) REFERENCES dbo.Sales(Id),
        CONSTRAINT FK_SecurityLogs_ElectronicDocuments FOREIGN KEY (ElectronicDocumentId)
            REFERENCES dbo.ElectronicDocuments(Id)
    );
    CREATE INDEX IX_SecurityLogs_CreatedAtUtc ON dbo.SecurityLogs(CreatedAtUtc);
END;
GO
