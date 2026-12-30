-- Upgrade a verified Phase 1 schema only. No host tables changed.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @expected table (TableName sysname PRIMARY KEY, Spec nvarchar(max), FKCount int);
    INSERT @expected VALUES
        (N'ACC_Company',N'Id|int|0|1,ExternalKey|nvarchar(100)|0|0,NameEn|nvarchar(150)|0|0,NameAr|nvarchar(150)|0|0,BaseCurrency|char(3)|0|0,Precision|tinyint|0|0,IsActive|bit|0|0',0),
        (N'ACC_Branch',N'Id|int|0|1,CompanyId|int|0|0,ExternalKey|nvarchar(100)|0|0,NameEn|nvarchar(150)|0|0,NameAr|nvarchar(150)|0|0,IsActive|bit|0|0',1),
        (N'ACC_FinancialYear',N'Id|int|0|1,CompanyId|int|0|0,NameEn|nvarchar(80)|0|0,NameAr|nvarchar(80)|0|0,StartDate|date|0|0,EndDate|date|0|0',1),
        (N'ACC_Period',N'Id|int|0|1,CompanyId|int|0|0,FinancialYearId|int|0|0,Name|nvarchar(80)|0|0,StartDate|date|0|0,EndDate|date|0|0,IsLocked|bit|0|0',1),
        (N'ACC_Account',N'Id|int|0|1,CompanyId|int|0|0,Code|nvarchar(30)|0|0,NameEn|nvarchar(150)|0|0,NameAr|nvarchar(150)|0|0,AccountType|varchar(12)|0|0,ParentId|int|1|0,IsGroup|bit|0|0,IsActive|bit|0|0,NormalBalance|varchar(6)|0|0,IsControl|bit|0|0,CashBankType|varchar(4)|0|0,TaxTreatment|nvarchar(30)|1|0',2),
        (N'ACC_VoucherSequence',N'CompanyId|int|0|0,FinancialYearId|int|0|0,VoucherType|varchar(20)|0|0,LastNumber|int|0|0',1),
        (N'ACC_Journal',N'Id|int|0|1,CompanyId|int|0|0,BranchId|int|1|0,PeriodId|int|0|0,JournalDate|date|0|0,VoucherType|varchar(20)|0|0,VoucherNo|nvarchar(50)|1|0,ManualReference|nvarchar(100)|1|0,Narration|nvarchar(500)|0|0,IsPosted|bit|0|0,ReversesId|int|1|0,CreatedBy|nvarchar(128)|0|0,CreatedUtc|datetime2(0)|0|0,PostedBy|nvarchar(128)|1|0,PostedUtc|datetime2(0)|1|0',3),
        (N'ACC_JournalLine',N'CompanyId|int|0|0,JournalId|int|0|0,LineNumber|smallint|0|0,AccountId|int|0|0,Debit|decimal(19,4)|0|0,Credit|decimal(19,4)|0|0',2),
        (N'ACC_Audit',N'Id|bigint|0|1,CompanyId|int|0|0,Entity|varchar(20)|0|0,EntityId|int|0|0,EventName|varchar(20)|0|0,Actor|nvarchar(128)|0|0,OccurredUtc|datetime2(0)|0|0,Details|nvarchar(500)|1|0',1);
    DECLARE @schemaHash binary(32)=HASHBYTES('SHA2_256',(SELECT STRING_AGG(CONVERT(nvarchar(max),CONCAT(TableName,N':',Spec,N':',FKCount)),N';') WITHIN GROUP(ORDER BY TableName) FROM @expected));
    DECLARE @settingsHash binary(32)=HASHBYTES('SHA2_256',N'CompanyId|int|0|0,LegalForm|nvarchar(80)|0|0,RegistrationNo|nvarchar(80)|0|0,TaxIdentifier|nvarchar(80)|0|0,ReportingBasis|nvarchar(50)|0|0,ReportingLanguage|nvarchar(20)|0|0');
    -- A later migration owns the current schema; never try to reapply the old shape.
    IF OBJECT_ID(N'dbo.ACC_SchemaVersion',N'U') IS NOT NULL
    BEGIN
        IF (SELECT MAX(Version) FROM dbo.ACC_SchemaVersion)>2
        BEGIN
            IF NOT EXISTS(SELECT 1 FROM dbo.ACC_SchemaVersion WHERE Version=1 AND SchemaHash=@schemaHash)
               OR NOT EXISTS(SELECT 1 FROM dbo.ACC_SchemaVersion WHERE Version=2 AND SchemaHash=@settingsHash)
                THROW 51003,'Unexpected module schema version; review migration.',1;
            COMMIT TRANSACTION;
            RETURN;
        END;
    END;

    DECLARE @actual table (TableName sysname PRIMARY KEY, Spec nvarchar(max), FKCount int);
    INSERT @actual
    SELECT t.name,
        STRING_AGG(CONVERT(nvarchar(max),CONCAT(c.name,N'|',TYPE_NAME(c.user_type_id),
            CASE
              WHEN TYPE_NAME(c.user_type_id) IN (N'nvarchar',N'nchar') THEN CONCAT(N'(',c.max_length/2,N')')
              WHEN TYPE_NAME(c.user_type_id) IN (N'varchar',N'char',N'varbinary',N'binary') THEN CONCAT(N'(',c.max_length,N')')
              WHEN TYPE_NAME(c.user_type_id) IN (N'decimal',N'numeric') THEN CONCAT(N'(',c.precision,N',',c.scale,N')')
              WHEN TYPE_NAME(c.user_type_id)=N'datetime2' THEN CONCAT(N'(',c.scale,N')')
              ELSE N'' END,N'|',CONVERT(int,c.is_nullable),N'|',CONVERT(int,c.is_identity))),N',')
          WITHIN GROUP (ORDER BY c.column_id),
        (SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id=t.object_id AND is_disabled=0 AND is_not_trusted=0)
    FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id
    WHERE t.schema_id=SCHEMA_ID(N'dbo') AND t.name LIKE N'ACC[_]%'
    GROUP BY t.name,t.object_id;

    IF EXISTS(SELECT 1 FROM @expected e LEFT JOIN @actual a ON a.TableName=e.TableName
              WHERE a.TableName IS NULL OR a.Spec<>e.Spec OR a.FKCount<>e.FKCount)
        THROW 51001, 'Unknown or incomplete foundation schema; review migration before continuing.',1;

    -- Verify the real unique key columns, filter and referenced FK columns, not just names/counts.
    DECLARE @unique table (TableName sysname, KeyColumns nvarchar(500), FilterSpec nvarchar(500));
    INSERT @unique VALUES
        (N'ACC_Company',N'Id',N''),
        (N'ACC_Company',N'ExternalKey',N''),
        (N'ACC_Branch',N'Id',N''),
        (N'ACC_Branch',N'CompanyId,Id',N''),
        (N'ACC_Branch',N'CompanyId,ExternalKey',N''),
        (N'ACC_FinancialYear',N'Id',N''),
        (N'ACC_FinancialYear',N'CompanyId,Id',N''),
        (N'ACC_FinancialYear',N'CompanyId,StartDate',N''),
        (N'ACC_Period',N'Id',N''),
        (N'ACC_Period',N'CompanyId,Id',N''),
        (N'ACC_Period',N'CompanyId,StartDate',N''),
        (N'ACC_Account',N'Id',N''),
        (N'ACC_Account',N'CompanyId,Id',N''),
        (N'ACC_Account',N'CompanyId,Code',N''),
        (N'ACC_VoucherSequence',N'CompanyId,FinancialYearId,VoucherType',N''),
        (N'ACC_Journal',N'Id',N''),
        (N'ACC_Journal',N'CompanyId,Id',N''),
        (N'ACC_Journal',N'CompanyId,ReversesId',N'reversesidisnotnull'),
        (N'ACC_Journal',N'CompanyId,VoucherNo',N'vouchernoisnotnull'),
        (N'ACC_JournalLine',N'CompanyId,JournalId,LineNumber',N''),
        (N'ACC_Audit',N'Id',N'');
    DECLARE @actualUnique table (TableName sysname, KeyColumns nvarchar(500), FilterSpec nvarchar(500));
    INSERT @actualUnique
    SELECT t.name, STRING_AGG(CONVERT(nvarchar(500),c.name),N',') WITHIN GROUP(ORDER BY ic.key_ordinal),
        LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(COALESCE(i.filter_definition,N''),N'[',N''),N']',N''),N'(',N''),N')',N''),N' ',N''))
    FROM sys.tables t JOIN sys.indexes i ON i.object_id=t.object_id
    JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.key_ordinal>0
    JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=ic.column_id
    WHERE t.schema_id=SCHEMA_ID(N'dbo') AND t.name IN(SELECT TableName FROM @expected)
      AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
    GROUP BY t.name,i.index_id,i.filter_definition;
    IF EXISTS(SELECT * FROM @unique EXCEPT SELECT * FROM @actualUnique)
        THROW 51002,'Foundation unique key definition differs.',1;

    DECLARE @foreign table (TableName sysname, ReferencedTable sysname, KeyColumns nvarchar(500));
    INSERT @foreign VALUES
        (N'ACC_Branch',N'ACC_Company',N'CompanyId:Id'),
        (N'ACC_FinancialYear',N'ACC_Company',N'CompanyId:Id'),
        (N'ACC_Period',N'ACC_FinancialYear',N'CompanyId:CompanyId,FinancialYearId:Id'),
        (N'ACC_Account',N'ACC_Company',N'CompanyId:Id'),
        (N'ACC_Account',N'ACC_Account',N'CompanyId:CompanyId,ParentId:Id'),
        (N'ACC_VoucherSequence',N'ACC_FinancialYear',N'CompanyId:CompanyId,FinancialYearId:Id'),
        (N'ACC_Journal',N'ACC_Period',N'CompanyId:CompanyId,PeriodId:Id'),
        (N'ACC_Journal',N'ACC_Branch',N'CompanyId:CompanyId,BranchId:Id'),
        (N'ACC_Journal',N'ACC_Journal',N'CompanyId:CompanyId,ReversesId:Id'),
        (N'ACC_JournalLine',N'ACC_Journal',N'CompanyId:CompanyId,JournalId:Id'),
        (N'ACC_JournalLine',N'ACC_Account',N'CompanyId:CompanyId,AccountId:Id'),
        (N'ACC_Audit',N'ACC_Company',N'CompanyId:Id');
    DECLARE @actualForeign table (TableName sysname, ReferencedTable sysname, KeyColumns nvarchar(500));
    INSERT @actualForeign
    SELECT t.name,r.name,STRING_AGG(CONVERT(nvarchar(500),CONCAT(c.name,N':',rc.name)),N',') WITHIN GROUP(ORDER BY fc.constraint_column_id)
    FROM sys.foreign_keys k JOIN sys.tables t ON t.object_id=k.parent_object_id
    JOIN sys.tables r ON r.object_id=k.referenced_object_id
    JOIN sys.foreign_key_columns fc ON fc.constraint_object_id=k.object_id
    JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=fc.parent_column_id
    JOIN sys.columns rc ON rc.object_id=r.object_id AND rc.column_id=fc.referenced_column_id
    WHERE t.schema_id=SCHEMA_ID(N'dbo') AND r.schema_id=SCHEMA_ID(N'dbo') AND t.name IN(SELECT TableName FROM @expected)
      AND k.is_disabled=0 AND k.is_not_trusted=0 AND k.delete_referential_action=0 AND k.update_referential_action=0
    GROUP BY k.object_id,t.name,r.name;
    IF EXISTS(SELECT * FROM @foreign EXCEPT SELECT * FROM @actualForeign)
        THROW 51002,'Foundation foreign key definition differs.',1;

    -- Compile the expected check expressions in temporary tables so SQL Server normalizes
    -- them identically to the real constraints (including IN/BETWEEN rewriting).
    CREATE TABLE #CompanyChecks ([Precision] tinyint CHECK ([Precision] BETWEEN 0 AND 4));
    CREATE TABLE #DateChecks (StartDate date, EndDate date, CHECK (StartDate <= EndDate));
    CREATE TABLE #AccountChecks (
        Id int, AccountType varchar(12) CHECK (AccountType IN ('Asset','Liability','Equity','Revenue','Expense')),
        ParentId int, IsGroup bit, NormalBalance varchar(6) CHECK (NormalBalance IN ('Debit','Credit')),
        IsControl bit, CashBankType varchar(4) CHECK (CashBankType IN ('None','Cash','Bank')),
        CHECK (ParentId IS NULL OR ParentId <> Id),
        CHECK (IsGroup = 0 OR (IsControl = 0 AND CashBankType = 'None')),
        CHECK (CashBankType = 'None' OR AccountType = 'Asset'));
    CREATE TABLE #SequenceChecks (LastNumber int CHECK (LastNumber >= 0));
    CREATE TABLE #JournalChecks (
        Id int, VoucherType varchar(20) CHECK (VoucherType IN
            ('Journal','Opening','Adjustment','Accrual','Prepayment','Depreciation','Closing',
             'Receipt','Payment','Contra','DebitNote','CreditNote','Reversal',
             'Sales','SalesReturn','Purchase','PurchaseReturn','StockTransfer','Damage','StockAdjustment')),
        ReversesId int, IsPosted bit, PostedBy nvarchar(128), PostedUtc datetime2(0), VoucherNo nvarchar(50),
        CHECK (ReversesId IS NULL OR ReversesId <> Id),
        CHECK ((VoucherType = 'Reversal' AND ReversesId IS NOT NULL)
            OR (VoucherType <> 'Reversal' AND ReversesId IS NULL)),
        CHECK ((IsPosted = 0 AND PostedBy IS NULL AND PostedUtc IS NULL)
            OR (IsPosted = 1 AND PostedBy IS NOT NULL AND PostedUtc IS NOT NULL AND VoucherNo IS NOT NULL)));
    CREATE TABLE #LineChecks (
        LineNumber smallint CHECK (LineNumber BETWEEN 1 AND 40), Debit decimal(19,4), Credit decimal(19,4),
        CHECK ((Debit > 0 AND Credit = 0) OR (Credit > 0 AND Debit = 0)));
    DECLARE @checkTable table (TableName sysname, TempId int);
    INSERT @checkTable VALUES
        (N'ACC_Company',OBJECT_ID(N'tempdb..#CompanyChecks')),
        (N'ACC_FinancialYear',OBJECT_ID(N'tempdb..#DateChecks')),
        (N'ACC_Period',OBJECT_ID(N'tempdb..#DateChecks')),
        (N'ACC_Account',OBJECT_ID(N'tempdb..#AccountChecks')),
        (N'ACC_VoucherSequence',OBJECT_ID(N'tempdb..#SequenceChecks')),
        (N'ACC_Journal',OBJECT_ID(N'tempdb..#JournalChecks')),
        (N'ACC_JournalLine',OBJECT_ID(N'tempdb..#LineChecks'));
    IF EXISTS(
        SELECT m.TableName,c.definition COLLATE DATABASE_DEFAULT FROM @checkTable m
            JOIN tempdb.sys.check_constraints c ON c.parent_object_id=m.TempId
        EXCEPT
        SELECT t.name,c.definition FROM sys.tables t JOIN sys.check_constraints c ON c.parent_object_id=t.object_id
            WHERE t.schema_id=SCHEMA_ID(N'dbo') AND c.is_disabled=0 AND c.is_not_trusted=0)
        THROW 51002,'Foundation check constraint definition differs.',1;

    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ACC_Journal') AND name=N'UX_ACC_Journal_Reversal' AND is_unique=1 AND is_disabled=0)
      OR NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ACC_Journal') AND name=N'UX_ACC_Journal_Number' AND is_unique=1 AND is_disabled=0)
        THROW 51002, 'Foundation unique indexes are missing.',1;


    IF OBJECT_ID(N'dbo.ACC_SchemaVersion',N'U') IS NOT NULL
    BEGIN
        CREATE TABLE #SettingsChecks (
            ReportingBasis nvarchar(50) CHECK(ReportingBasis IN(N'Unspecified',N'Accrual',N'Cash')),
            ReportingLanguage nvarchar(20) CHECK(ReportingLanguage IN(N'EN',N'AR',N'Both')));
        IF EXISTS(SELECT definition COLLATE DATABASE_DEFAULT FROM tempdb.sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'tempdb..#SettingsChecks')
            EXCEPT SELECT definition FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.ACC_CompanySettings') AND is_disabled=0 AND is_not_trusted=0)
            OR NOT EXISTS(SELECT 1 FROM sys.foreign_keys k JOIN sys.foreign_key_columns fc ON fc.constraint_object_id=k.object_id
                WHERE k.parent_object_id=OBJECT_ID(N'dbo.ACC_CompanySettings') AND k.referenced_object_id=OBJECT_ID(N'dbo.ACC_Company')
                  AND COL_NAME(fc.parent_object_id,fc.parent_column_id)=N'CompanyId' AND COL_NAME(fc.referenced_object_id,fc.referenced_column_id)=N'Id'
                  AND k.is_disabled=0 AND k.is_not_trusted=0 AND k.delete_referential_action=0 AND k.update_referential_action=0)
            OR NOT EXISTS(SELECT 1 FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
                WHERE i.object_id=OBJECT_ID(N'dbo.ACC_CompanySettings') AND i.is_primary_key=1 AND i.is_disabled=0
                 AND COL_NAME(ic.object_id,ic.column_id)=N'CompanyId' AND ic.key_ordinal=1)
            THROW 51002,'Accounting settings constraint definition differs.',1;
        IF NOT EXISTS(SELECT 1 FROM dbo.ACC_SchemaVersion WHERE Version=1 AND SchemaHash=@schemaHash)
           OR NOT EXISTS(SELECT 1 FROM dbo.ACC_SchemaVersion WHERE Version=2 AND SchemaHash=HASHBYTES('SHA2_256',N'CompanyId|int|0|0,LegalForm|nvarchar(80)|0|0,RegistrationNo|nvarchar(80)|0|0,TaxIdentifier|nvarchar(80)|0|0,ReportingBasis|nvarchar(50)|0|0,ReportingLanguage|nvarchar(20)|0|0'))
           OR (SELECT MAX(Version) FROM dbo.ACC_SchemaVersion)<>2
           OR NOT EXISTS(SELECT 1 FROM @actual WHERE TableName=N'ACC_CompanySettings' AND Spec=N'CompanyId|int|0|0,LegalForm|nvarchar(80)|0|0,RegistrationNo|nvarchar(80)|0|0,TaxIdentifier|nvarchar(80)|0|0,ReportingBasis|nvarchar(50)|0|0,ReportingLanguage|nvarchar(20)|0|0' AND FKCount=1)
           OR (SELECT COUNT(*) FROM @actual)<>11
            THROW 51003,'Unexpected module schema version; review migration.',1;
        COMMIT TRANSACTION;
        RETURN;
    END;
    IF (SELECT COUNT(*) FROM @actual)<>9
        THROW 51004,'Unexpected existing ACC_ tables; do not install over a legacy module.',1;

    CREATE TABLE dbo.ACC_SchemaVersion (
        Version int NOT NULL PRIMARY KEY,
        ScriptName nvarchar(128) NOT NULL,
        SchemaHash binary(32) NOT NULL,
        AppliedUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME()
    );
    INSERT dbo.ACC_SchemaVersion(Version,ScriptName,SchemaHash)
        VALUES(1,N'001_AccountingFoundation',@schemaHash);

    CREATE TABLE dbo.ACC_CompanySettings (
        CompanyId int NOT NULL PRIMARY KEY REFERENCES dbo.ACC_Company(Id),
        LegalForm nvarchar(80) NOT NULL DEFAULT N'',
        RegistrationNo nvarchar(80) NOT NULL DEFAULT N'',
        TaxIdentifier nvarchar(80) NOT NULL DEFAULT N'',
        ReportingBasis nvarchar(50) NOT NULL DEFAULT N'Unspecified' CHECK(ReportingBasis IN(N'Unspecified',N'Accrual',N'Cash')),
        ReportingLanguage nvarchar(20) NOT NULL DEFAULT N'Both' CHECK(ReportingLanguage IN(N'EN',N'AR',N'Both'))
    );
    INSERT dbo.ACC_SchemaVersion(Version,ScriptName,SchemaHash)
        VALUES(2,N'002_AccountingSetup',HASHBYTES('SHA2_256',N'CompanyId|int|0|0,LegalForm|nvarchar(80)|0|0,RegistrationNo|nvarchar(80)|0|0,TaxIdentifier|nvarchar(80)|0|0,ReportingBasis|nvarchar(50)|0|0,ReportingLanguage|nvarchar(20)|0|0'));
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
