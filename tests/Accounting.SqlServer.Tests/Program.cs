using Accounting.SqlServer;
using Microsoft.Data.SqlClient;

var connectionString = Environment.GetEnvironmentVariable("ACCOUNTING_TEST_SQL")
    ?? throw new Exception("ACCOUNTING_TEST_SQL is required.");
var connection = new SqlConnectionStringBuilder(connectionString);
if (connection.InitialCatalog != "AccountingSmoke")
    throw new Exception("Tests require a disposable AccountingSmoke database.");
var store = new AccountingSetupStore(() => new SqlConnection(connection.ConnectionString));

void Assert(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
bool Reject(Action action)
{
    try { action(); }
    catch (AccountingSetupException) { return true; }
    catch (UnauthorizedAccessException) { return true; }
    return false;
}

int a = store.RegisterCompany("setup-A", "Test A", "", "KWD", 3);
int b = store.RegisterCompany("setup-B", "Test B", "", "INR", 2);
Assert(store.RegisterCompany("setup-A", "Test A", "", "KWD", 3) == a, "Company registration is idempotent");
Assert(store.RegisterCompany("setup-A", "Test A Updated", "شركة أ", "KWD", 3) == a, "Host company rename preserves ID");
Assert(Reject(() => store.RegisterCompany("setup-A", "Test A", "", "INR", 2)), "Currency cannot silently change");
var scope = new AccountingSetupScope(a, "Setup tests", true, businessDate: new DateTime(2028, 2, 1));
var other = new AccountingSetupScope(b, "Other company", true);
Assert(store.Read(scope).Company.NameEn == "Test A Updated", "Host company display names synchronize");
var viewer = new AccountingSetupScope(a, "Read only", false, new[] { AccountingSetupPermission.View });
var yearCreator = new AccountingSetupScope(a, "Year creator", false, new[] { AccountingSetupPermission.View, AccountingSetupPermission.AddYear });
int branch = store.RegisterBranch(scope, "store-1", "Main Branch", "");
Assert(store.RegisterBranch(scope, "store-1", "Main Branch", "") == branch, "Branch mapping is idempotent");
Assert(store.RegisterBranch(scope, "store-1", "Main Branch Updated", "") == branch, "Host branch rename preserves ID");
Assert(store.RegisterBranch(other, "store-1", "Other Branch", "") != branch, "Branch mappings remain company-scoped");
var start = new DateTime(2028, 1, 15);
var end = new DateTime(2028, 12, 18);
store.SaveFinancialYear(scope, null, "FY 2028", "", start, end);
int yearId = store.Read(scope).Years.Single().Id;
string YearVersion() => store.Read(scope).Years.Single(y=>y.Id==yearId).Version;
string PeriodVersion(int id) => store.Read(scope).Periods.Single(p=>p.Id==id).Version;
Assert(store.Read(scope).BusinessDate == new DateTime(2028, 2, 1), "Host business date preserved");
var chartUser = new AccountingSetupScope(a, "Chart user", false, new[] { "COA_VIEW" });
Assert(chartUser.Can("COA_VIEW") && !chartUser.CanSetup(AccountingSetupPermission.View), "Independent chart authorization without setup grant");
Assert(Reject(() => store.SaveFinancialYear(scope, null, "Overlap", "", new DateTime(2028, 12, 1), new DateTime(2029, 1, 1))), "Overlapping year rejected");
Assert(Reject(() => store.SaveFinancialYear(scope, null, "Invalid", "", end, start)), "Invalid dates rejected");
Assert(Reject(() => store.SaveFinancialYear(viewer, null, "No rights", "", new DateTime(2030, 1, 1), new DateTime(2030, 12, 31))), "Read-only user cannot write");
Assert(store.Read(viewer).Years.Count == 1 && !store.Read(viewer).CanAddYear && store.Read(viewer).Settings is null, "Read-only scope can read but cannot see admin settings");
Assert(store.Read(yearCreator).CanAddYear && !store.Read(yearCreator).CanEditYear && !store.Read(yearCreator).CanLockPeriods, "Granular reference permissions");
Assert(Reject(() => store.SaveFinancialYear(yearCreator, yearId, "Denied edit", "", start, end)), "Create permission cannot edit");
Assert(Reject(() => store.GenerateMonthlyPeriods(yearCreator, yearId)), "Create permission cannot generate periods");
Assert(Reject(() => store.SaveSettings(yearCreator, new AccountingSettings())), "Settings are admin only");
Assert(Reject(() => store.Read(new AccountingSetupScope(a, "No grant", false))), "No setup view permission denied");
Assert(Reject(() => store.GenerateMonthlyPeriods(other, yearId)), "Other company cannot access year");
store.GenerateMonthlyPeriods(scope, yearId);
var periods = store.Read(scope).Periods.OrderBy(x => x.StartDate).ToArray();
Assert(periods.Length == 12 && periods.First().StartDate == start && periods.Last().EndDate == end, "Monthly generation clips partial months");
Assert(periods[1].EndDate == new DateTime(2028, 2, 29), "Leap-year date correct");
Assert(Reject(() => store.GenerateMonthlyPeriods(scope, yearId)), "Duplicate generation rejected");
Assert(Reject(() => store.SaveFinancialYear(scope, yearId, "Changed", "", start.AddDays(1), end, YearVersion())), "Year dates cannot change with periods");
store.SaveFinancialYear(scope, yearId, "FY 2028 renamed", "", start, end, YearVersion());
Assert(store.Read(scope).Years.Single().NameEn == "FY 2028 renamed", "Year name can change");
store.SetPeriodLock(scope, periods[0].Id, true, expectedVersion: PeriodVersion(periods[0].Id));
Assert(store.Read(scope).Periods.Single(p=>p.Id==periods[0].Id).IsLocked, "Period lock");
Assert(Reject(() => store.SetPeriodLock(scope, periods[0].Id, false, expectedVersion: PeriodVersion(periods[0].Id))), "Reopen reason required");
store.SetPeriodLock(scope, periods[0].Id, false, "Test correction", PeriodVersion(periods[0].Id));
Assert(!store.Read(scope).Periods.Single(p=>p.Id==periods[0].Id).IsLocked, "Period reopen with reason");
Assert(Reject(()=>store.SetPeriodLock(scope,periods[0].Id,true,expectedVersion:periods[0].Version)), "Stale lock rejected");
Assert(Reject(()=>store.SetPeriodLock(scope,periods[0].Id,true)), "Missing lock version rejected");
var yearOld = YearVersion();
store.SaveFinancialYear(scope,yearId,"FY 2028 renamed","Updated",start,end,yearOld);
Assert(Reject(()=>store.SaveFinancialYear(scope,yearId,"Stale year","",start,end,yearOld)), "Stale year edit rejected");
store.SaveFinancialYear(scope,yearId,"FY 2028 renamed","",start,end,YearVersion());
Assert(Reject(() => store.SetPeriodLock(other, periods[0].Id, true, expectedVersion: PeriodVersion(periods[0].Id))), "Other company period denied");
store.SaveFinancialYear(other, null, "FY manual", "", new DateTime(2029,1,1), new DateTime(2029,12,31));
int manual = store.Read(other).Years.Single().Id;
Assert(Reject(() => store.CreatePeriod(other, manual, "Outside", new DateTime(2028,12,1), new DateTime(2029,1,31))), "Period outside year denied");
store.CreatePeriod(other, manual, "January", new DateTime(2029,1,1), new DateTime(2029,1,31));
Assert(Reject(() => store.CreatePeriod(other, manual, "Overlap", new DateTime(2029,1,20), new DateTime(2029,2,20))), "Manual overlap denied");
var correction = store.Read(other).Periods.Single();
store.EditPeriod(other,correction.Id,"January corrected",new DateTime(2029,1,1),new DateTime(2029,1,30),correction.Version);
Assert(store.Read(other).Periods.Single().EndDate==new DateTime(2029,1,30),"Unused period correctable");
Assert(Reject(()=>store.RemovePeriod(other,correction.Id,correction.Version)),"Stale period removal rejected");
correction=store.Read(other).Periods.Single();
Assert(Reject(()=>store.RemovePeriod(scope,correction.Id,correction.Version)),"Cross-company period removal rejected");
Assert(Reject(()=>store.RemovePeriod(new AccountingSetupScope(b,"Viewer",false,new[]{AccountingSetupPermission.View}),correction.Id,correction.Version)),"Viewer cannot remove period");
store.SetPeriodLock(other,correction.Id,true,expectedVersion:correction.Version);
correction=store.Read(other).Periods.Single();
Assert(!correction.CanCorrect && Reject(()=>store.RemovePeriod(other,correction.Id,correction.Version)),"Locked period removal denied");
store.SetPeriodLock(other,correction.Id,false,"Test correction",correction.Version);
correction=store.Read(other).Periods.Single();
store.RemovePeriod(other,correction.Id,correction.Version);
Assert(store.Read(other).Periods.Count==0,"Unused period removed");
store.SaveFinancialYear(other,manual,"Corrected year","",new DateTime(2029,2,1),new DateTime(2029,12,31),store.Read(other).Years.Single().Version);
Assert(store.Read(other).Years.Single().StartDate==new DateTime(2029,2,1),"Incorrect unused fiscal calendar can be corrected");
store.SaveSettings(scope, new AccountingSettings { Version=store.Read(scope).Settings!.Version, ReportingBasis="Accrual", ReportingLanguage="EN", LegalForm="Test" });
Assert(store.Read(scope).Settings!.ReportingBasis == "Accrual" && store.Read(other).Settings!.ReportingBasis == "Unspecified", "Settings company-scoped");
Assert(Reject(()=>store.SaveSettings(scope,new AccountingSettings {ReportingBasis="Invalid"})), "Reject invalid reporting basis");
var settingsOld=store.Read(scope).Settings!;
store.SaveSettings(scope,new AccountingSettings {Version=settingsOld.Version,ReportingBasis="Accrual",ReportingLanguage="EN",LegalForm="Updated"});
Assert(Reject(()=>store.SaveSettings(scope,settingsOld)), "Stale settings write rejected");
store.SaveSettings(scope,new AccountingSettings {Version=store.Read(scope).Settings!.Version,ReportingBasis="Accrual",ReportingLanguage="EN",LegalForm="Test"});

var attempts = await Task.WhenAll(Enumerable.Range(0,2).Select(i=>Task.Run(()=>
{
    try
    {
        store.SaveFinancialYear(scope,null,"Concurrent "+i,"",new DateTime(2031,1,1),new DateTime(2031,12,31));
        return true;
    }
    catch(AccountingSetupException){return false;}
})));
Assert(attempts.Count(x=>x)==1, "Concurrent overlapping years only one succeeds");

using var db=new SqlConnection(connection.ConnectionString);
db.Open();
using var cmd=db.CreateCommand();
cmd.CommandText="SELECT COUNT(*) FROM dbo.ACC_Audit WHERE CompanyId=@company AND Entity=N'Period' AND EventName=N'Reopened' AND Details=N'Test correction'";
cmd.Parameters.AddWithValue("@company",a);
Assert((int)cmd.ExecuteScalar()! == 1, "Reopen audit retains reason");
// Unchanged saves must not create new audit history.
cmd.CommandText="SELECT COUNT(*) FROM dbo.ACC_Audit WHERE CompanyId=@company";
int before = (int)cmd.ExecuteScalar()!;
store.SaveFinancialYear(scope, yearId, "FY 2028 renamed", "", start, end, YearVersion());
store.SaveSettings(scope, new AccountingSettings { Version=store.Read(scope).Settings!.Version, ReportingBasis="Accrual", ReportingLanguage="EN", LegalForm="Test" });
Assert((int)cmd.ExecuteScalar()! == before, "Unchanged saves do not create audit rows");
cmd.CommandText="SELECT COUNT(*) FROM dbo.ACC_Audit WHERE CompanyId=@company AND Entity=N'FinancialYear' AND Details LIKE N'%NameEn:%'";
Assert((int)cmd.ExecuteScalar()! == 1, "Financial year audit records changed field");
cmd.CommandText="SELECT COUNT(*) FROM dbo.ACC_Audit WHERE CompanyId=@company AND Entity=N'CompanySettings' AND Details LIKE N'%ReportingBasis:%'";
Assert((int)cmd.ExecuteScalar()! == 1, "Settings audit records changed field");

// Synthetic posted fixture: no real posting API is enabled in Phase 2.
cmd.CommandText=@"INSERT dbo.ACC_Account(CompanyId,Code,NameEn,AccountType,NormalBalance) VALUES
(@company,N'P2-CASH',N'Test Cash','Asset','Debit'),(@company,N'P2-EQ',N'Test Equity','Equity','Credit');
INSERT dbo.ACC_Journal(CompanyId,PeriodId,JournalDate,VoucherType,VoucherNo,Narration,IsPosted,CreatedBy,PostedBy,PostedUtc)
VALUES(@company,@period,@date,'Journal',N'TEST-PHASE2',N'Synthetic fixture',1,N'QA',N'QA',SYSUTCDATETIME());
DECLARE @journal int=CONVERT(int,SCOPE_IDENTITY());
INSERT dbo.ACC_JournalLine(CompanyId,JournalId,LineNumber,AccountId,Debit,Credit)
SELECT @company,@journal,1,Id,10,0 FROM dbo.ACC_Account WHERE CompanyId=@company AND Code=N'P2-CASH'
UNION ALL SELECT @company,@journal,2,Id,0,10 FROM dbo.ACC_Account WHERE CompanyId=@company AND Code=N'P2-EQ';";
cmd.Parameters.AddWithValue("@period",periods[0].Id);
cmd.Parameters.AddWithValue("@date",periods[0].StartDate);
cmd.ExecuteNonQuery();
Assert(Reject(() => store.SaveSettings(scope,new AccountingSettings { Version=store.Read(scope).Settings!.Version, ReportingBasis="Cash", ReportingLanguage="EN", LegalForm="Test" })), "Reporting basis frozen after posted journal");
Assert(store.Read(scope).Settings!.ReportingBasis=="Accrual","Rejected reporting basis has no side effects");
Assert(store.Read(scope).ReportingBasisLocked,"Posted company returns read-only reporting basis state");
var postedPeriod=store.Read(scope).Periods.Single(p=>p.Id==periods[0].Id);
Assert(!postedPeriod.CanCorrect && Reject(()=>store.RemovePeriod(scope,postedPeriod.Id,postedPeriod.Version)), "Posted fiscal period cannot be removed");
var unusedPeriod=store.Read(scope).Periods.Single(p=>p.Id==periods[1].Id);
Assert(unusedPeriod.CanCorrect,"Unused period remains editable after another period has postings");
store.EditPeriod(scope,unusedPeriod.Id,"February corrected",unusedPeriod.StartDate,unusedPeriod.EndDate,unusedPeriod.Version);
Assert(store.Read(scope).Periods.Single(p=>p.Id==unusedPeriod.Id).Name=="February corrected","Correcting unused period preserves posted month");
store.SetPeriodLock(scope,postedPeriod.Id,true,expectedVersion:postedPeriod.Version);
unusedPeriod=store.Read(scope).Periods.Single(p=>p.Id==unusedPeriod.Id);
Assert(unusedPeriod.CanCorrect,"Locked month does not prevent correcting another unused period");
store.RemovePeriod(scope,unusedPeriod.Id,unusedPeriod.Version);
Assert(store.Read(scope).Periods.Any(p=>p.Id==postedPeriod.Id && p.IsLocked),"Used locked period remains unchanged");
cmd.CommandText="SELECT COUNT(*) FROM dbo.ACC_Audit WHERE CompanyId=@company AND Entity=N'Period' AND EventName=N'Created' AND Details LIKE N'%2028-01-15%'";
Assert((int)cmd.ExecuteScalar()! == 1, "Period audit retains name and date range");
cmd.CommandText="INSERT dbo.ACC_SchemaVersion(Version,ScriptName,SchemaHash) VALUES(4,N'Synthetic future version',0x01)";
cmd.ExecuteNonQuery();
Assert(Reject(()=>store.Read(scope)), "Older module refuses newer schema on read");
Assert(Reject(()=>store.SaveFinancialYear(scope,null,"Future schema blocked","",new DateTime(2050,1,1),new DateTime(2050,12,31))), "Older module refuses newer schema on write");
cmd.CommandText="DELETE dbo.ACC_SchemaVersion WHERE Version=4";
cmd.ExecuteNonQuery();
Console.WriteLine("All Phase 2 setup SQL checks passed.");
