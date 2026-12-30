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
    IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ACC_Journal') AND name=N'UX_ACC_Journal_Reversal' AND is_unique=1 AND is_disabled=0)
      OR NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ACC_Journal') AND name=N'UX_ACC_Journal_Number' AND is_unique=1 AND is_disabled=0)
        THROW 51002, 'Foundation unique indexes are missing.',1;
    DECLARE @schemaHash binary(32)=HASHBYTES('SHA2_256',(SELECT STRING_AGG(CONVERT(nvarchar(max),CONCAT(TableName,N':',Spec,N':',FKCount)),N';') WITHIN GROUP(ORDER BY TableName) FROM @expected));

    IF OBJECT_ID(N'dbo.ACC_SchemaVersion',N'U') IS NOT NULL
    BEGIN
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
