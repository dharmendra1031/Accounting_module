-- Upgrade version 2 without replacing any existing financial rows.
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.ACC_SchemaVersion',N'U') IS NULL
        THROW 51003,'Install the accounting foundation first.',1;
    DECLARE @hash binary(32)=HASHBYTES('SHA2_256',N'ACC_FinancialYear.RowVersion|rowversion;ACC_Period.RowVersion|rowversion;ACC_CompanySettings.RowVersion|rowversion');
    DECLARE @version int=(SELECT MAX(Version) FROM dbo.ACC_SchemaVersion);
    IF NOT EXISTS(SELECT 1 FROM dbo.ACC_SchemaVersion WHERE Version=1 AND ScriptName=N'001_AccountingFoundation')
        OR NOT EXISTS(SELECT 1 FROM dbo.ACC_SchemaVersion WHERE Version=2 AND SchemaHash=HASHBYTES('SHA2_256',N'CompanyId|int|0|0,LegalForm|nvarchar(80)|0|0,RegistrationNo|nvarchar(80)|0|0,TaxIdentifier|nvarchar(80)|0|0,ReportingBasis|nvarchar(50)|0|0,ReportingLanguage|nvarchar(20)|0|0'))
        THROW 51003,'Unexpected predecessor schema.',1;
    IF @version >= 3
    BEGIN
        IF NOT EXISTS(SELECT 1 FROM dbo.ACC_SchemaVersion WHERE Version=3 AND SchemaHash=@hash)
            THROW 51003,'Unexpected schema version.',1;
        IF @version=3 AND (SELECT COUNT(*) FROM sys.columns WHERE object_id IN
            (OBJECT_ID(N'dbo.ACC_FinancialYear'),OBJECT_ID(N'dbo.ACC_Period'),OBJECT_ID(N'dbo.ACC_CompanySettings'))
            AND name=N'RowVersion' AND system_type_id=189 AND is_nullable=0)<>3
            THROW 51003,'Concurrency columns are missing.',1;
        COMMIT TRANSACTION;
        RETURN;
    END;
    IF @version<>2 OR COL_LENGTH(N'dbo.ACC_FinancialYear',N'RowVersion') IS NOT NULL
       OR COL_LENGTH(N'dbo.ACC_Period',N'RowVersion') IS NOT NULL
       OR COL_LENGTH(N'dbo.ACC_CompanySettings',N'RowVersion') IS NOT NULL
        THROW 51003,'Unexpected predecessor schema.',1;
    ALTER TABLE dbo.ACC_FinancialYear ADD RowVersion rowversion NOT NULL;
    ALTER TABLE dbo.ACC_Period ADD RowVersion rowversion NOT NULL;
    ALTER TABLE dbo.ACC_CompanySettings ADD RowVersion rowversion NOT NULL;
    INSERT dbo.ACC_SchemaVersion(Version,ScriptName,SchemaHash)
        VALUES(3,N'003_SetupConcurrency',@hash);
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
