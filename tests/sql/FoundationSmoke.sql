SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
-- Only run against a disposable, newly installed test database.
SET NOCOUNT ON;
IF (SELECT COUNT(*) FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name LIKE 'ACC[_]%') <> 9
    THROW 51000, 'Expected nine foundation tables.', 1;

BEGIN TRAN;
INSERT dbo.ACC_Company(ExternalKey,NameEn,BaseCurrency,[Precision]) VALUES (N'test-A',N'Test A','KWD',3),(N'test-B',N'Test B','INR',2);
DECLARE @a int=(SELECT Id FROM dbo.ACC_Company WHERE ExternalKey=N'test-A');
DECLARE @b int=(SELECT Id FROM dbo.ACC_Company WHERE ExternalKey=N'test-B');
INSERT dbo.ACC_Account(CompanyId,Code,NameEn,AccountType,NormalBalance) VALUES (@a,N'100',N'Cash','Asset','Debit'),(@b,N'100',N'Cash','Asset','Debit');
DECLARE @foreign int=(SELECT Id FROM dbo.ACC_Account WHERE CompanyId=@b AND Code=N'100');
BEGIN TRY
    INSERT dbo.ACC_Account(CompanyId,Code,NameEn,AccountType,NormalBalance,ParentId)
        VALUES(@a,N'200',N'Invalid parent','Asset','Debit',@foreign);
    THROW 51002, 'Cross-company parent should be rejected.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() <> 547 THROW;
END CATCH;
ROLLBACK TRAN;
PRINT 'Foundation SQL smoke passed.';
