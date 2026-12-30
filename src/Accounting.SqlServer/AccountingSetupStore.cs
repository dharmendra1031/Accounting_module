using System;
using System.Data;
using System.Data.Common;
using System.Globalization;

namespace Accounting.SqlServer;

public sealed class AccountingSetupStore
{
    private readonly Func<DbConnection> connect;
    public AccountingSetupStore(Func<DbConnection> connect) => this.connect = connect ?? throw new ArgumentNullException(nameof(connect));

    // Trusted installer/host bootstrap; not a public MVC endpoint.
    public int RegisterCompany(string externalKey, string nameEn, string nameAr, string baseCurrency, int precision, string actor = "Installer")
    {
        actor = Required(actor, 128, "Actor");
        externalKey = Required(externalKey, 100, "Company key");
        nameEn = Required(nameEn, 150, "Company name");
        nameAr = Optional(nameAr, 150);
        baseCurrency = Required(baseCurrency, 3, "Base currency").ToUpperInvariant();
        if (baseCurrency.Length != 3 || precision < 0 || precision > 4 ||
            baseCurrency[0] < 'A' || baseCurrency[0] > 'Z' || baseCurrency[1] < 'A' || baseCurrency[1] > 'Z' || baseCurrency[2] < 'A' || baseCurrency[2] > 'Z')
            throw new AccountingSetupException("Enter a three-letter currency and precision from 0 to 4.");
        using var db = Open();
        VerifySchema(db);
        using var tx = db.BeginTransaction(IsolationLevel.Serializable);
        using (var find = Command(db, tx, "SELECT Id,BaseCurrency,[Precision],IsActive,NameEn,NameAr FROM dbo.ACC_Company WITH(UPDLOCK,HOLDLOCK) WHERE ExternalKey=@key", ("@key", externalKey)))
        using (var row = find.ExecuteReader())
        {
            if (row.Read())
            {
                var id = row.GetInt32(0);
                if (!row.GetBoolean(3)) throw new AccountingSetupException("Accounting company is inactive.");
                if (row.GetString(1) != baseCurrency || row.GetByte(2) != precision)
                    throw new AccountingSetupException("Existing company currency or precision differs.");
                var oldEn = row.GetString(4);
                var oldAr = row.GetString(5);
                row.Close();
                if (oldEn != nameEn || oldAr != nameAr)
                {
                    Execute(db, tx, "UPDATE dbo.ACC_Company SET NameEn=@en,NameAr=@ar WHERE Id=@id",
                        ("@en", nameEn), ("@ar", nameAr), ("@id", id));
                    var scope = new AccountingSetupScope(id, actor, true);
                    if (oldEn != nameEn) Audit(db, tx, scope, "Company", id, "Updated", "NameEn: " + oldEn + " -> " + nameEn);
                    if (oldAr != nameAr) Audit(db, tx, scope, "Company", id, "Updated", "NameAr: " + oldAr + " -> " + nameAr);
                }
                tx.Commit();
                return id;
            }
        }
        using var insert = Command(db, tx, "INSERT dbo.ACC_Company(ExternalKey,NameEn,NameAr,BaseCurrency,[Precision]) OUTPUT inserted.Id VALUES(@key,@en,@ar,@currency,@precision)",
            ("@key", externalKey), ("@en", nameEn), ("@ar", nameAr), ("@currency", baseCurrency), ("@precision", precision));
        var result = (int)insert.ExecuteScalar()!;
        Audit(db, tx, new AccountingSetupScope(result, actor, true), "Company", result, "Created");
        tx.Commit();
        return result;
    }

    // Trusted host provisioning. Branch is a location, never a second legal company.
    public int RegisterBranch(AccountingSetupScope scope,string externalKey,string nameEn,string nameAr)
    {
        externalKey=Required(externalKey,100,"Branch key"); nameEn=Required(nameEn,150,"Branch name"); nameAr=Optional(nameAr,150);
        var id=0;
        Write(scope, AccountingSetupPermission.Administrator, (db, tx) =>
        {
            using (var find = Command(db, tx, "SELECT Id,NameEn,NameAr,IsActive FROM dbo.ACC_Branch WHERE CompanyId=@company AND ExternalKey=@key",
                ("@company", scope.CompanyId), ("@key", externalKey)))
            using (var rows = find.ExecuteReader())
            {
                if (rows.Read())
                {
                    id = rows.GetInt32(0);
                    var oldEn = rows.GetString(1);
                    var oldAr = rows.GetString(2);
                    if (!rows.GetBoolean(3)) throw new AccountingSetupException("Accounting branch is inactive.");
                    rows.Close();
                    if (oldEn != nameEn || oldAr != nameAr)
                    {
                        Execute(db, tx, "UPDATE dbo.ACC_Branch SET NameEn=@en,NameAr=@ar WHERE CompanyId=@company AND Id=@id",
                            ("@en", nameEn), ("@ar", nameAr), ("@company", scope.CompanyId), ("@id", id));
                        if (oldEn != nameEn) Audit(db, tx, scope, "Branch", id, "Updated", "NameEn: " + oldEn + " -> " + nameEn);
                        if (oldAr != nameAr) Audit(db, tx, scope, "Branch", id, "Updated", "NameAr: " + oldAr + " -> " + nameAr);
                    }
                    return;
                }
            }
            using var insert=Command(db,tx,"INSERT dbo.ACC_Branch(CompanyId,ExternalKey,NameEn,NameAr) OUTPUT inserted.Id VALUES(@company,@key,@en,@ar)",("@company",scope.CompanyId),("@key",externalKey),("@en",nameEn),("@ar",nameAr));
            id=(int)insert.ExecuteScalar()!;
            Audit(db,tx,scope,"Branch",id,"Created");
        });
        return id;
    }

    public AccountingSetupPage Read(AccountingSetupScope scope)
    {
        if (!scope.CanSetup(AccountingSetupPermission.View)) throw new UnauthorizedAccessException("Accounting setup permission required.");
        using var db = Open();
        VerifySchema(db);
        var result = new AccountingSetupPage
        {
            Profile = scope.Profile,
            BusinessDate = scope.BusinessDate,
            CanAddYear = scope.CanSetup(AccountingSetupPermission.AddYear),
            CanEditYear = scope.CanSetup(AccountingSetupPermission.EditYear),
            CanAddPeriod = scope.CanSetup(AccountingSetupPermission.AddPeriod),
            CanGeneratePeriods = scope.CanSetup(AccountingSetupPermission.GeneratePeriods),
            CanLockPeriods = scope.CanSetup(AccountingSetupPermission.LockPeriod),
            CanViewSettings = scope.IsAdministrator
        };
        using (var cmd = Command(db, null, "SELECT Id,NameEn,NameAr,BaseCurrency,[Precision] FROM dbo.ACC_Company WHERE Id=@company AND IsActive=1", ("@company", scope.CompanyId)))
        using (var rows = cmd.ExecuteReader())
        {
            if (!rows.Read()) throw new AccountingSetupException("Accounting company not found.");
            result.Company = new AccountingCompany { Id=rows.GetInt32(0), NameEn=rows.GetString(1), NameAr=rows.GetString(2), BaseCurrency=rows.GetString(3), Precision=rows.GetByte(4) };
        }
        if (scope.IsAdministrator)
        {
            result.Settings = ReadSettings(db, null, scope.CompanyId);
            using var posted = Command(db, null, "SELECT TOP(1) 1 FROM dbo.ACC_Journal WHERE CompanyId=@company AND IsPosted=1", ("@company", scope.CompanyId));
            result.ReportingBasisLocked = posted.ExecuteScalar() != null;
        }
        using (var cmd = Command(db, null, "SELECT Id,NameEn,NameAr,StartDate,EndDate,CONVERT(varchar(18),RowVersion,1) FROM dbo.ACC_FinancialYear WHERE CompanyId=@company ORDER BY StartDate DESC", ("@company", scope.CompanyId)))
        using (var rows = cmd.ExecuteReader())
            while (rows.Read()) result.Years.Add(new AccountingFinancialYear { Id=rows.GetInt32(0), NameEn=rows.GetString(1), NameAr=rows.GetString(2), StartDate=rows.GetDateTime(3), EndDate=rows.GetDateTime(4), Version=rows.GetString(5) });
        using (var cmd = Command(db, null, "SELECT p.Id,p.FinancialYearId,p.Name,p.StartDate,p.EndDate,p.IsLocked,CONVERT(varchar(18),p.RowVersion,1),CAST(CASE WHEN p.IsLocked=0 AND NOT EXISTS(SELECT 1 FROM dbo.ACC_Journal j JOIN dbo.ACC_Period jp ON jp.CompanyId=j.CompanyId AND jp.Id=j.PeriodId WHERE jp.CompanyId=p.CompanyId AND jp.FinancialYearId=p.FinancialYearId) AND NOT EXISTS(SELECT 1 FROM dbo.ACC_VoucherSequence v WHERE v.CompanyId=p.CompanyId AND v.FinancialYearId=p.FinancialYearId AND v.LastNumber>0) AND NOT EXISTS(SELECT 1 FROM dbo.ACC_Period lp WHERE lp.CompanyId=p.CompanyId AND lp.FinancialYearId=p.FinancialYearId AND lp.IsLocked=1) THEN 1 ELSE 0 END AS bit) FROM dbo.ACC_Period p WHERE p.CompanyId=@company ORDER BY p.StartDate DESC", ("@company", scope.CompanyId)))
        using (var rows = cmd.ExecuteReader())
            while (rows.Read()) result.Periods.Add(new AccountingPeriod { Id=rows.GetInt32(0), FinancialYearId=rows.GetInt32(1), Name=rows.GetString(2), StartDate=rows.GetDateTime(3), EndDate=rows.GetDateTime(4), IsLocked=rows.GetBoolean(5), Version=rows.GetString(6), CanCorrect=scope.IsAdministrator && rows.GetBoolean(7) });
        return result;
    }

    public void SaveFinancialYear(AccountingSetupScope scope, int? financialYearId, string nameEn, string nameAr, DateTime startDate, DateTime endDate, string? expectedVersion = null)
    {
        nameEn = Required(nameEn, 80, "Financial year name");
        nameAr = Optional(nameAr, 80);
        startDate = startDate.Date; endDate = endDate.Date;
        if (startDate > endDate) throw new AccountingSetupException("Enter a valid financial year date range.");
        Write(scope, financialYearId.HasValue ? AccountingSetupPermission.EditYear : AccountingSetupPermission.AddYear, (db, tx) =>
        {
            string? details = null;
            if (financialYearId.HasValue)
            {
                DateTime oldStart, oldEnd;
                string oldEn, oldAr;
                using (var cmd = Command(db, tx, "SELECT StartDate,EndDate,NameEn,NameAr,CONVERT(varchar(18),RowVersion,1) FROM dbo.ACC_FinancialYear WHERE CompanyId=@company AND Id=@id", ("@company",scope.CompanyId),("@id",financialYearId.Value)))
                using (var rows = cmd.ExecuteReader())
                {
                    if (!rows.Read()) throw new AccountingSetupException("Financial year not found.");
                    oldStart = rows.GetDateTime(0); oldEnd = rows.GetDateTime(1);
                    oldEn = rows.GetString(2); oldAr = rows.GetString(3);
                    CheckVersion(expectedVersion, rows.GetString(4));
                }
                if ((oldStart != startDate || oldEnd != endDate) &&
                    Exists(db, tx, "SELECT 1 FROM dbo.ACC_Period WHERE CompanyId=@company AND (FinancialYearId=@id OR (StartDate<=@end AND EndDate>=@start))", ("@company",scope.CompanyId),("@id",financialYearId.Value),("@start",startDate),("@end",endDate)))
                    throw new AccountingSetupException("Year dates cannot change when accounting periods exist.");
                var changes = new System.Collections.Generic.List<string>();
                if (oldEn != nameEn) changes.Add("NameEn: " + oldEn + " -> " + nameEn);
                if (oldAr != nameAr) changes.Add("NameAr: " + oldAr + " -> " + nameAr);
                if (oldStart != startDate || oldEnd != endDate)
                    changes.Add($"Dates: {oldStart:yyyy-MM-dd}/{oldEnd:yyyy-MM-dd} -> {startDate:yyyy-MM-dd}/{endDate:yyyy-MM-dd}");
                if (changes.Count == 0) return;
                details = string.Join("; ", changes);
            }
            if (Exists(db, tx, "SELECT 1 FROM dbo.ACC_FinancialYear WHERE CompanyId=@company AND Id<>@id AND StartDate<=@end AND EndDate>=@start", ("@company",scope.CompanyId),("@id",financialYearId ?? 0),("@start",startDate),("@end",endDate)))
                throw new AccountingSetupException("Financial years cannot overlap.");
            var args = new (string, object)[] { ("@company",scope.CompanyId),("@id",financialYearId ?? 0),("@en",nameEn),("@ar",nameAr),("@start",startDate),("@end",endDate) };
            var id = financialYearId ?? 0;
            if (financialYearId.HasValue)
                Execute(db, tx, "UPDATE dbo.ACC_FinancialYear SET NameEn=@en,NameAr=@ar,StartDate=@start,EndDate=@end WHERE CompanyId=@company AND Id=@id",args);
            else
            {
                using var insert = Command(db,tx,"INSERT dbo.ACC_FinancialYear(CompanyId,NameEn,NameAr,StartDate,EndDate) OUTPUT inserted.Id VALUES(@company,@en,@ar,@start,@end)",args);
                id=(int)insert.ExecuteScalar()!;
            }
            Audit(db, tx, scope, "FinancialYear", id, financialYearId.HasValue ? "Updated" : "Created", details ?? $"{startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}");
        });
    }

    public void CreatePeriod(AccountingSetupScope scope, int financialYearId, string name, DateTime startDate, DateTime endDate)
    {
        name = Required(name,80,"Period name"); startDate=startDate.Date; endDate=endDate.Date;
        if(startDate>endDate) throw new AccountingSetupException("Enter a valid period range.");
        Write(scope, AccountingSetupPermission.AddPeriod, (db, tx) =>
        {
            if(!Exists(db,tx,"SELECT 1 FROM dbo.ACC_FinancialYear WHERE CompanyId=@company AND Id=@year AND StartDate<=@start AND EndDate>=@end",("@company",scope.CompanyId),("@year",financialYearId),("@start",startDate),("@end",endDate)))
                throw new AccountingSetupException("Select a financial year containing the entire period.");
            CheckPeriodOverlap(db,tx,scope,startDate,endDate);
            InsertPeriod(db,tx,scope,financialYearId,name,startDate,endDate);
        });
    }

    public void GenerateMonthlyPeriods(AccountingSetupScope scope,int financialYearId)
    {
        Write(scope, AccountingSetupPermission.GeneratePeriods, (db, tx) =>
        {
            DateTime start,end;
            using(var cmd=Command(db,tx,"SELECT StartDate,EndDate FROM dbo.ACC_FinancialYear WHERE CompanyId=@company AND Id=@id",("@company",scope.CompanyId),("@id",financialYearId)))
            using(var rows=cmd.ExecuteReader())
            {
                if(!rows.Read()) throw new AccountingSetupException("Financial year not found.");
                start=rows.GetDateTime(0); end=rows.GetDateTime(1);
            }
            CheckPeriodOverlap(db,tx,scope,start,end);
            if((end.Year-start.Year)*12+end.Month-start.Month+1>24) throw new AccountingSetupException("Use manual periods for years spanning more than 24 months.");
            while(true)
            {
                var last=new DateTime(start.Year,start.Month,DateTime.DaysInMonth(start.Year,start.Month));
                if(last>end) last=end;
                InsertPeriod(db,tx,scope,financialYearId,start.ToString("yyyy-MM",CultureInfo.InvariantCulture),start,last);
                if(last==end) break;
                start=last.AddDays(1);
            }
        });
    }

    public void SetPeriodLock(AccountingSetupScope scope,int periodId,bool locked,string? reason=null,string? expectedVersion=null)
    {
        reason=locked?Optional(reason,500):Required(reason??"",500,"Reopen reason");
        Write(scope, AccountingSetupPermission.LockPeriod, (db, tx) =>
        {
            using (var command = Command(db,tx,"SELECT CONVERT(varchar(18),RowVersion,1) FROM dbo.ACC_Period WHERE CompanyId=@company AND Id=@id",("@company",scope.CompanyId),("@id",periodId)))
            {
                var current = command.ExecuteScalar() as string;
                if (current is null) throw new AccountingSetupException("Accounting period not found.");
                CheckVersion(expectedVersion, current);
            }
            if(Execute(db,tx,"UPDATE dbo.ACC_Period SET IsLocked=@locked WHERE CompanyId=@company AND Id=@id AND IsLocked<>@locked",("@company",scope.CompanyId),("@id",periodId),("@locked",locked))==1)
                Audit(db,tx,scope,"Period",periodId,locked?"Locked":"Reopened",reason);
        });
    }

    public void SaveSettings(AccountingSetupScope scope,AccountingSettings settings)
    {
        var legal=Optional(settings.LegalForm,80); var reg=Optional(settings.RegistrationNo,80);
        var tax=Optional(settings.TaxIdentifier,80); var basis=Required(settings.ReportingBasis,50,"Reporting basis");
        var language=Required(settings.ReportingLanguage,20,"Reporting language");
        if(basis!="Unspecified" && basis!="Accrual" && basis!="Cash") throw new AccountingSetupException("Select a reporting basis.");
        if(language!="EN" && language!="AR" && language!="Both") throw new AccountingSetupException("Select a reporting language.");
        Write(scope, AccountingSetupPermission.Administrator, (db, tx) =>
        {
            var old = ReadSettings(db, tx, scope.CompanyId);
            CheckVersion(settings.Version, old.Version);
            if (old.ReportingBasis != basis && Exists(db, tx,
                "SELECT 1 FROM dbo.ACC_Journal WHERE CompanyId=@company AND IsPosted=1", ("@company", scope.CompanyId)))
                throw new AccountingSetupException("Reporting basis cannot change after posting.");
            var changes = new System.Collections.Generic.List<string>();
            if (old.LegalForm != legal) changes.Add("LegalForm: " + old.LegalForm + " -> " + legal);
            if (old.RegistrationNo != reg) changes.Add("RegistrationNo changed");
            if (old.TaxIdentifier != tax) changes.Add("TaxIdentifier changed");
            if (old.ReportingBasis != basis) changes.Add("ReportingBasis: " + old.ReportingBasis + " -> " + basis);
            if (old.ReportingLanguage != language) changes.Add("ReportingLanguage: " + old.ReportingLanguage + " -> " + language);
            if (changes.Count == 0) return;
            var args=new (string,object)[]{("@company",scope.CompanyId),("@legal",legal),("@reg",reg),("@tax",tax),("@basis",basis),("@language",language)};
            if(Execute(db,tx,"UPDATE dbo.ACC_CompanySettings SET LegalForm=@legal,RegistrationNo=@reg,TaxIdentifier=@tax,ReportingBasis=@basis,ReportingLanguage=@language WHERE CompanyId=@company",args)==0)
                Execute(db,tx,"INSERT dbo.ACC_CompanySettings(CompanyId,LegalForm,RegistrationNo,TaxIdentifier,ReportingBasis,ReportingLanguage) VALUES(@company,@legal,@reg,@tax,@basis,@language)",args);
            Audit(db, tx, scope, "CompanySettings", scope.CompanyId, "Updated", string.Join("; ", changes));
        });
    }

    // Correct only an unused, unlocked fiscal calendar. Never modify posted history.
    public void EditPeriod(AccountingSetupScope scope, int periodId, string name, DateTime start, DateTime end, string expectedVersion)
    {
        name = Required(name, 80, "Period name");
        start = start.Date;
        end = end.Date;
        if (start > end) throw new AccountingSetupException("Enter a valid period range.");
        Write(scope, AccountingSetupPermission.Administrator, (db, tx) =>
        {
            var previous = ReadCorrectablePeriod(db, tx, scope, periodId, expectedVersion);
            if (!Exists(db, tx, "SELECT 1 FROM dbo.ACC_FinancialYear WHERE CompanyId=@company AND Id=@year AND StartDate<=@start AND EndDate>=@end",
                ("@company",scope.CompanyId),("@year",previous.FinancialYearId),("@start",start),("@end",end)))
                throw new AccountingSetupException("Select a financial year containing the entire period.");
            if (Exists(db, tx, "SELECT 1 FROM dbo.ACC_Period WHERE CompanyId=@company AND Id<>@id AND StartDate<=@end AND EndDate>=@start",
                ("@company",scope.CompanyId),("@id",periodId),("@start",start),("@end",end)))
                throw new AccountingSetupException("Accounting periods cannot overlap.");
            if (previous.Name == name && previous.StartDate == start && previous.EndDate == end) return;
            Execute(db,tx,"UPDATE dbo.ACC_Period SET Name=@name,StartDate=@start,EndDate=@end WHERE CompanyId=@company AND Id=@id",
                ("@company",scope.CompanyId),("@id",periodId),("@name",name),("@start",start),("@end",end));
            Audit(db,tx,scope,"Period",periodId,"Updated",$"{previous.Name}: {previous.StartDate:yyyy-MM-dd} to {previous.EndDate:yyyy-MM-dd} -> {name}: {start:yyyy-MM-dd} to {end:yyyy-MM-dd}");
        });
    }

    public void RemovePeriod(AccountingSetupScope scope, int periodId, string expectedVersion)
    {
        Write(scope, AccountingSetupPermission.Administrator, (db, tx) =>
        {
            var previous = ReadCorrectablePeriod(db,tx,scope,periodId,expectedVersion);
            Execute(db,tx,"DELETE dbo.ACC_Period WHERE CompanyId=@company AND Id=@id",("@company",scope.CompanyId),("@id",periodId));
            Audit(db,tx,scope,"Period",periodId,"Removed",$"{previous.Name}: {previous.StartDate:yyyy-MM-dd} to {previous.EndDate:yyyy-MM-dd}");
        });
    }

    private static AccountingPeriod ReadCorrectablePeriod(DbConnection db, DbTransaction tx, AccountingSetupScope scope, int periodId, string expectedVersion)
    {
        AccountingPeriod period;
        using (var cmd = Command(db,tx,"SELECT Id,FinancialYearId,Name,StartDate,EndDate,IsLocked,CONVERT(varchar(18),RowVersion,1) FROM dbo.ACC_Period WHERE CompanyId=@company AND Id=@id",
            ("@company",scope.CompanyId),("@id",periodId)))
        using (var row = cmd.ExecuteReader())
        {
            if (!row.Read()) throw new AccountingSetupException("Accounting period not found.");
            period = new AccountingPeriod { Id=row.GetInt32(0), FinancialYearId=row.GetInt32(1), Name=row.GetString(2),
                StartDate=row.GetDateTime(3), EndDate=row.GetDateTime(4), IsLocked=row.GetBoolean(5), Version=row.GetString(6) };
        }
        CheckVersion(expectedVersion, period.Version);
        if (period.IsLocked || Exists(db,tx,@"SELECT 1 FROM dbo.ACC_Period p WHERE p.CompanyId=@company AND p.FinancialYearId=@year AND
                (p.IsLocked=1 OR EXISTS(SELECT 1 FROM dbo.ACC_Journal j WHERE j.CompanyId=p.CompanyId AND j.PeriodId=p.Id))
            UNION ALL SELECT 1 FROM dbo.ACC_VoucherSequence WHERE CompanyId=@company AND FinancialYearId=@year AND LastNumber>0",
            ("@company",scope.CompanyId),("@year",period.FinancialYearId)))
            throw new AccountingSetupException("Only unused and unlocked fiscal calendars can be corrected.");
        return period;
    }

    private static void CheckVersion(string? expected, string current)
    {
        if (string.IsNullOrEmpty(expected) || !string.Equals(expected, current, StringComparison.Ordinal))
            throw new AccountingSetupConflictException();
    }

    private static void CheckPeriodOverlap(DbConnection db,DbTransaction tx,AccountingSetupScope scope,DateTime start,DateTime end)
    {
        if(Exists(db,tx,"SELECT 1 FROM dbo.ACC_Period WHERE CompanyId=@company AND StartDate<=@end AND EndDate>=@start",("@company",scope.CompanyId),("@start",start),("@end",end)))
            throw new AccountingSetupException("Accounting periods cannot overlap.");
    }

    private static void InsertPeriod(DbConnection db,DbTransaction tx,AccountingSetupScope scope,int year,string name,DateTime start,DateTime end)
    {
        using var cmd=Command(db,tx,"INSERT dbo.ACC_Period(CompanyId,FinancialYearId,Name,StartDate,EndDate) OUTPUT inserted.Id VALUES(@company,@year,@name,@start,@end)",("@company",scope.CompanyId),("@year",year),("@name",name),("@start",start),("@end",end));
        var id=(int)cmd.ExecuteScalar()!;
        Audit(db,tx,scope,"Period",id,"Created",$"{name}: {start:yyyy-MM-dd} to {end:yyyy-MM-dd}");
    }

    private void Write(AccountingSetupScope scope, string permission, Action<DbConnection,DbTransaction> action)
    {
        if (!scope.CanSetup(permission)) throw new UnauthorizedAccessException("Accounting setup permission required.");
        using var db=Open();
        VerifySchema(db);
        using var tx=db.BeginTransaction(IsolationLevel.Serializable);
        if(!Exists(db,tx,"SELECT 1 FROM dbo.ACC_Company WITH(UPDLOCK,HOLDLOCK) WHERE Id=@company AND IsActive=1",("@company",scope.CompanyId)))
            throw new AccountingSetupException("Accounting company not found.");
        action(db,tx);
        tx.Commit();
    }

    private static AccountingSettings ReadSettings(DbConnection db, DbTransaction? tx, int companyId)
    {
        using var cmd = Command(db, tx, "SELECT LegalForm,RegistrationNo,TaxIdentifier,ReportingBasis,ReportingLanguage,CONVERT(varchar(18),RowVersion,1) FROM dbo.ACC_CompanySettings WHERE CompanyId=@company", ("@company", companyId));
        using var rows = cmd.ExecuteReader();
        return rows.Read() ? new AccountingSettings
        {
            LegalForm = rows.GetString(0), RegistrationNo = rows.GetString(1), TaxIdentifier = rows.GetString(2),
            ReportingBasis = rows.GetString(3), ReportingLanguage = rows.GetString(4), Version = rows.GetString(5)
        } : new AccountingSettings();
    }

    private static void VerifySchema(DbConnection db)
    {
        using (var exists = Command(db, null, "SELECT OBJECT_ID(N'dbo.ACC_SchemaVersion', N'U')"))
            if (exists.ExecuteScalar() is null or DBNull)
                throw new AccountingSetupException("Install the approved accounting schema before setup.");
        using var version = Command(db, null,
            "SELECT COUNT(*) FROM dbo.ACC_SchemaVersion WHERE Version=3 AND SchemaHash=HASHBYTES('SHA2_256', N'ACC_FinancialYear.RowVersion|rowversion;ACC_Period.RowVersion|rowversion;ACC_CompanySettings.RowVersion|rowversion') AND (SELECT MAX(Version) FROM dbo.ACC_SchemaVersion)=3 AND EXISTS(SELECT 1 FROM dbo.ACC_SchemaVersion WHERE Version=2 AND SchemaHash=HASHBYTES('SHA2_256', N'CompanyId|int|0|0,LegalForm|nvarchar(80)|0|0,RegistrationNo|nvarchar(80)|0|0,TaxIdentifier|nvarchar(80)|0|0,ReportingBasis|nvarchar(50)|0|0,ReportingLanguage|nvarchar(20)|0|0')) AND EXISTS(SELECT 1 FROM dbo.ACC_SchemaVersion WHERE Version=1 AND ScriptName=N'001_AccountingFoundation') AND (SELECT COUNT(*) FROM sys.columns WHERE object_id IN (OBJECT_ID(N'dbo.ACC_FinancialYear'),OBJECT_ID(N'dbo.ACC_Period'),OBJECT_ID(N'dbo.ACC_CompanySettings')) AND name=N'RowVersion' AND system_type_id=189 AND is_nullable=0)=3");
        if ((int)version.ExecuteScalar()! != 1)
            throw new AccountingSetupException("Accounting schema version does not match this module.");
    }

    private DbConnection Open()
    {
        var db=connect();
        try { db.Open(); return db; }
        catch { db.Dispose(); throw; }
    }

    private static DbCommand Command(DbConnection db,DbTransaction? tx,string sql,params (string Key,object Value)[] args)
    {
        var cmd=db.CreateCommand(); cmd.Transaction=tx; cmd.CommandText=sql;
        foreach(var arg in args)
        {
            var p=cmd.CreateParameter(); p.ParameterName=arg.Key; p.Value=arg.Value;
            if(arg.Value is DateTime) p.DbType=DbType.Date;
            cmd.Parameters.Add(p);
        }
        return cmd;
    }

    private static bool Exists(DbConnection db,DbTransaction tx,string sql,params (string,object)[] args)
    { using var cmd=Command(db,tx,sql,args); return cmd.ExecuteScalar()!=null; }

    private static int Execute(DbConnection db,DbTransaction tx,string sql,params (string,object)[] args)
    { using var cmd=Command(db,tx,sql,args); return cmd.ExecuteNonQuery(); }

    private static void Audit(DbConnection db,DbTransaction tx,AccountingSetupScope scope,string entity,int id,string eventName,string? details=null)
    {
        Execute(db,tx,"INSERT dbo.ACC_Audit(CompanyId,Entity,EntityId,EventName,Actor,Details) VALUES(@company,@entity,@id,@event,@actor,@details)",("@company",scope.CompanyId),("@entity",entity),("@id",id),("@event",eventName),("@actor",scope.Actor),("@details",(object?)details??DBNull.Value));
    }

    private static string Required(string value,int max,string label)
    {
        var text=Optional(value,max);
        if(text.Length==0) throw new AccountingSetupException(label+" is required.");
        return text;
    }

    private static string Optional(string? value,int max)
    {
        var text=(value??"").Trim();
        if(text.Length>max) throw new AccountingSetupException("Input is too long.");
        return text;
    }
}
