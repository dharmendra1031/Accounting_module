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
Assert(Reject(() => store.RegisterCompany("setup-A", "Test A", "", "INR", 2)), "Currency cannot silently change");
var scope = new AccountingSetupScope(a, "Setup tests", true);
var other = new AccountingSetupScope(b, "Other company", true);
var viewer = new AccountingSetupScope(a, "Read only", false);
int branch = store.RegisterBranch(scope, "store-1", "Main Branch", "");
Assert(store.RegisterBranch(scope, "store-1", "Main Branch", "") == branch, "Branch mapping is idempotent");
Assert(store.RegisterBranch(other, "store-1", "Other Branch", "") != branch, "Branch mappings remain company-scoped");
var start = new DateTime(2028, 1, 15);
var end = new DateTime(2028, 12, 18);
store.SaveFinancialYear(scope, null, "FY 2028", "", start, end);
int yearId = store.Read(scope).Years.Single().Id;
Assert(Reject(() => store.SaveFinancialYear(scope, null, "Overlap", "", new DateTime(2028, 12, 1), new DateTime(2029, 1, 1))), "Overlapping year rejected");
Assert(Reject(() => store.SaveFinancialYear(scope, null, "Invalid", "", end, start)), "Invalid dates rejected");
Assert(Reject(() => store.SaveFinancialYear(viewer, null, "No rights", "", new DateTime(2030, 1, 1), new DateTime(2030, 12, 31))), "Read-only user cannot write");
Assert(store.Read(viewer).Years.Count == 1 && !store.Read(viewer).CanManage, "Read-only scope can read");
Assert(Reject(() => store.GenerateMonthlyPeriods(other, yearId)), "Other company cannot access year");
store.GenerateMonthlyPeriods(scope, yearId);
var periods = store.Read(scope).Periods.OrderBy(x => x.StartDate).ToArray();
Assert(periods.Length == 12 && periods.First().StartDate == start && periods.Last().EndDate == end, "Monthly generation clips partial months");
Assert(periods[1].EndDate == new DateTime(2028, 2, 29), "Leap-year date correct");
Assert(Reject(() => store.GenerateMonthlyPeriods(scope, yearId)), "Duplicate generation rejected");
Assert(Reject(() => store.SaveFinancialYear(scope, yearId, "Changed", "", start.AddDays(1), end)), "Year dates cannot change with periods");
store.SaveFinancialYear(scope, yearId, "FY 2028 renamed", "", start, end);
Assert(store.Read(scope).Years.Single().NameEn == "FY 2028 renamed", "Year name can change");
store.SetPeriodLock(scope, periods[0].Id, true);
Assert(store.Read(scope).Periods.Single(p=>p.Id==periods[0].Id).IsLocked, "Period lock");
Assert(Reject(() => store.SetPeriodLock(scope, periods[0].Id, false)), "Reopen reason required");
store.SetPeriodLock(scope, periods[0].Id, false, "Test correction");
Assert(!store.Read(scope).Periods.Single(p=>p.Id==periods[0].Id).IsLocked, "Period reopen with reason");
Assert(Reject(() => store.SetPeriodLock(other, periods[0].Id, true)), "Other company period denied");
store.SaveFinancialYear(other, null, "FY manual", "", new DateTime(2029,1,1), new DateTime(2029,12,31));
int manual = store.Read(other).Years.Single().Id;
Assert(Reject(() => store.CreatePeriod(other, manual, "Outside", new DateTime(2028,12,1), new DateTime(2029,1,31))), "Period outside year denied");
store.CreatePeriod(other, manual, "January", new DateTime(2029,1,1), new DateTime(2029,1,31));
Assert(Reject(() => store.CreatePeriod(other, manual, "Overlap", new DateTime(2029,1,20), new DateTime(2029,2,20))), "Manual overlap denied");
store.SaveSettings(scope, new AccountingSettings { ReportingBasis="Accrual", ReportingLanguage="EN", LegalForm="Test" });
Assert(store.Read(scope).Settings.ReportingBasis == "Accrual" && store.Read(other).Settings.ReportingBasis == "Unspecified", "Settings company-scoped");
Assert(Reject(()=>store.SaveSettings(scope,new AccountingSettings {ReportingBasis="Invalid"})), "Reject invalid reporting basis");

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
Console.WriteLine("All Phase 2 setup SQL checks passed.");
