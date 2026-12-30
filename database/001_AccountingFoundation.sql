SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
-- Fresh independent schema only; execute in a reviewed test database.
SET XACT_ABORT ON;
SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @existing int;
    SELECT @existing = COUNT(*) FROM sys.tables
      WHERE schema_id = SCHEMA_ID(N'dbo')
        AND name IN (N'ACC_Company', N'ACC_Branch', N'ACC_FinancialYear', N'ACC_Period',
                     N'ACC_Account', N'ACC_VoucherSequence', N'ACC_Journal', N'ACC_JournalLine', N'ACC_Audit');
    -- Never add foundation tables alongside an unrelated legacy accounting schema.
    IF OBJECT_ID(N'dbo.ACC_SchemaVersion', N'U') IS NULL AND EXISTS
        (SELECT 1 FROM sys.tables WHERE schema_id=SCHEMA_ID(N'dbo') AND name LIKE N'ACC[_]%'
         AND name NOT IN (N'ACC_Company',N'ACC_Branch',N'ACC_FinancialYear',N'ACC_Period',N'ACC_Account',
             N'ACC_VoucherSequence',N'ACC_Journal',N'ACC_JournalLine',N'ACC_Audit'))
        THROW 51001, 'Existing accounting schema requires an explicit migration review.', 1;
    IF OBJECT_ID(N'dbo.ACC_SchemaVersion', N'U') IS NOT NULL AND @existing <> 9
        THROW 51001, 'Existing accounting schema requires an explicit migration review.', 1;
    IF @existing > 0
    BEGIN
        IF @existing <> 9 OR COL_LENGTH('dbo.ACC_Company','ExternalKey') IS NULL
           OR COL_LENGTH('dbo.ACC_Company','Precision') IS NULL
           OR COL_LENGTH('dbo.ACC_Journal','BranchId') IS NULL
           OR COL_LENGTH('dbo.ACC_Journal','ManualReference') IS NULL
            THROW 51001, 'Existing accounting schema requires an explicit migration review.', 1;
        COMMIT TRANSACTION;
        RETURN;
    END;

    CREATE TABLE dbo.ACC_Company (
        Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        ExternalKey nvarchar(100) NOT NULL UNIQUE,
        NameEn nvarchar(150) NOT NULL,
        NameAr nvarchar(150) NOT NULL DEFAULT N'',
        BaseCurrency char(3) NOT NULL,
        [Precision] tinyint NOT NULL CHECK ([Precision] BETWEEN 0 AND 4),
        IsActive bit NOT NULL DEFAULT 1
    );
    CREATE TABLE dbo.ACC_Branch (
        Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CompanyId int NOT NULL REFERENCES dbo.ACC_Company(Id),
        ExternalKey nvarchar(100) NOT NULL,
        NameEn nvarchar(150) NOT NULL,
        NameAr nvarchar(150) NOT NULL DEFAULT N'',
        IsActive bit NOT NULL DEFAULT 1,
        UNIQUE (CompanyId, Id),
        UNIQUE (CompanyId, ExternalKey)
    );
    CREATE TABLE dbo.ACC_FinancialYear (
        Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CompanyId int NOT NULL REFERENCES dbo.ACC_Company(Id),
        NameEn nvarchar(80) NOT NULL,
        NameAr nvarchar(80) NOT NULL DEFAULT N'',
        StartDate date NOT NULL,
        EndDate date NOT NULL,
        UNIQUE (CompanyId, Id),
        UNIQUE (CompanyId, StartDate),
        CHECK (StartDate <= EndDate)
    );
    CREATE TABLE dbo.ACC_Period (
        Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CompanyId int NOT NULL,
        FinancialYearId int NOT NULL,
        Name nvarchar(80) NOT NULL,
        StartDate date NOT NULL,
        EndDate date NOT NULL,
        IsLocked bit NOT NULL DEFAULT 0,
        UNIQUE (CompanyId, Id),
        UNIQUE (CompanyId, StartDate),
        FOREIGN KEY (CompanyId, FinancialYearId) REFERENCES dbo.ACC_FinancialYear(CompanyId, Id),
        CHECK(StartDate <= EndDate)
    );
    CREATE TABLE dbo.ACC_Account (
        Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CompanyId int NOT NULL REFERENCES dbo.ACC_Company(Id),
        Code nvarchar(30) NOT NULL,
        NameEn nvarchar(150) NOT NULL,
        NameAr nvarchar(150) NOT NULL DEFAULT N'',
        AccountType varchar(12) NOT NULL CHECK (AccountType IN ('Asset','Liability','Equity','Revenue','Expense')),
        ParentId int NULL,
        IsGroup bit NOT NULL DEFAULT 0,
        IsActive bit NOT NULL DEFAULT 1,
        NormalBalance varchar(6) NOT NULL CHECK (NormalBalance IN ('Debit','Credit')),
        IsControl bit NOT NULL DEFAULT 0,
        CashBankType varchar(4) NOT NULL DEFAULT 'None' CHECK (CashBankType IN ('None','Cash','Bank')),
        TaxTreatment nvarchar(30) NULL,
        UNIQUE (CompanyId, Id),
        UNIQUE (CompanyId, Code),
        FOREIGN KEY (CompanyId, ParentId) REFERENCES dbo.ACC_Account(CompanyId, Id),
        CHECK (ParentId IS NULL OR ParentId <> Id),
        CHECK (IsGroup = 0 OR (IsControl = 0 AND CashBankType = 'None')),
        CHECK (CashBankType = 'None' OR AccountType = 'Asset')
    );
    CREATE TABLE dbo.ACC_VoucherSequence (
        CompanyId int NOT NULL,
        FinancialYearId int NOT NULL,
        VoucherType varchar(20) NOT NULL,
        LastNumber int NOT NULL DEFAULT 0 CHECK (LastNumber >= 0),
        PRIMARY KEY (CompanyId, FinancialYearId, VoucherType),
        FOREIGN KEY (CompanyId, FinancialYearId) REFERENCES dbo.ACC_FinancialYear(CompanyId, Id)
    );
    CREATE TABLE dbo.ACC_Journal (
        Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CompanyId int NOT NULL,
        BranchId int NULL,
        PeriodId int NOT NULL,
        JournalDate date NOT NULL,
        VoucherType varchar(20) NOT NULL CHECK (VoucherType IN
            ('Journal','Opening','Adjustment','Accrual','Prepayment','Depreciation','Closing',
             'Receipt','Payment','Contra','DebitNote','CreditNote','Reversal',
             'Sales','SalesReturn','Purchase','PurchaseReturn','StockTransfer','Damage','StockAdjustment')),
        VoucherNo nvarchar(50) NULL,
        ManualReference nvarchar(100) NULL,
        Narration nvarchar(500) NOT NULL,
        IsPosted bit NOT NULL DEFAULT 0,
        ReversesId int NULL,
        CreatedBy nvarchar(128) NOT NULL,
        CreatedUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
        PostedBy nvarchar(128) NULL,
        PostedUtc datetime2(0) NULL,
        UNIQUE (CompanyId, Id),
        FOREIGN KEY (CompanyId, PeriodId) REFERENCES dbo.ACC_Period(CompanyId, Id),
        FOREIGN KEY (CompanyId, BranchId) REFERENCES dbo.ACC_Branch(CompanyId, Id),
        FOREIGN KEY (CompanyId, ReversesId) REFERENCES dbo.ACC_Journal(CompanyId, Id),
        CHECK (ReversesId IS NULL OR ReversesId <> Id),
        CHECK ((VoucherType = 'Reversal' AND ReversesId IS NOT NULL)
            OR (VoucherType <> 'Reversal' AND ReversesId IS NULL)),
        CHECK ((IsPosted = 0 AND PostedBy IS NULL AND PostedUtc IS NULL)
            OR (IsPosted = 1 AND PostedBy IS NOT NULL AND PostedUtc IS NOT NULL AND VoucherNo IS NOT NULL))
    );
    CREATE UNIQUE INDEX UX_ACC_Journal_Reversal ON dbo.ACC_Journal(CompanyId, ReversesId)
      WHERE ReversesId IS NOT NULL;
    CREATE UNIQUE INDEX UX_ACC_Journal_Number ON dbo.ACC_Journal(CompanyId, VoucherNo)
      WHERE VoucherNo IS NOT NULL;
    CREATE INDEX IX_ACC_Journal_Report ON dbo.ACC_Journal(CompanyId, IsPosted, JournalDate, Id);
    CREATE TABLE dbo.ACC_JournalLine (
        CompanyId int NOT NULL,
        JournalId int NOT NULL,
        LineNumber smallint NOT NULL CHECK (LineNumber BETWEEN 1 AND 40),
        AccountId int NOT NULL,
        Debit decimal(19,4) NOT NULL,
        Credit decimal(19,4) NOT NULL,
        PRIMARY KEY (CompanyId, JournalId, LineNumber),
        FOREIGN KEY (CompanyId, JournalId) REFERENCES dbo.ACC_Journal(CompanyId, Id),
        FOREIGN KEY (CompanyId, AccountId) REFERENCES dbo.ACC_Account(CompanyId, Id),
        CHECK ((Debit > 0 AND Credit = 0) OR (Credit > 0 AND Debit = 0))
    );
    CREATE TABLE dbo.ACC_Audit (
        Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CompanyId int NOT NULL REFERENCES dbo.ACC_Company(Id),
        Entity varchar(20) NOT NULL,
        EntityId int NOT NULL,
        EventName varchar(20) NOT NULL,
        Actor nvarchar(128) NOT NULL,
        OccurredUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
        Details nvarchar(500) NULL
    );
    CREATE INDEX IX_ACC_Audit_Company ON dbo.ACC_Audit(CompanyId, Id DESC);
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
