using System.Data.Common;
using Accounting.Mvc;
using Accounting.Mvc.Controllers;
using Accounting.SqlServer;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews().AddApplicationPart(typeof(AccountsController).Assembly);
builder.Services.AddHttpContextAccessor();

var connectionString = builder.Configuration["AccountingDemoSql"];
var setupEnabled = builder.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(connectionString);
if (setupEnabled)
{
    var sql = new SqlConnectionStringBuilder(connectionString);
    if (sql.InitialCatalog is not ("AccountingDemo" or "AccountingSmoke"))
        throw new InvalidOperationException("Demo setup requires the disposable AccountingDemo or AccountingSmoke database.");

    Func<DbConnection> connect = () => new SqlConnection(sql.ConnectionString);
    var store = new AccountingSetupStore(connect);
    int company = store.RegisterCompany("demo-company", "Demo Trading Company", "", "KWD", 3);
    store.RegisterBranch(new AccountingSetupScope(company, "Local demo", true), "demo-main", "Main Branch", "");
    builder.Services.AddSingleton(store);
    var isDemoAdmin = builder.Configuration["AccountingDemoRole"] != "viewer";
    builder.Services.AddScoped<IAccountingSetupContextAccessor, DemoSetupContext>(services =>
        new DemoSetupContext(services.GetRequiredService<IHttpContextAccessor>(), company, isDemoAdmin));
}

var app = builder.Build();
app.UseStaticFiles();
app.MapGet("/", () => Results.Redirect(setupEnabled ? "/Accounts/Setup" : "/Accounts"));
app.MapControllers();
app.Run();

sealed class DemoSetupContext(IHttpContextAccessor http, int companyId, bool isAdministrator) : IAccountingSetupContextAccessor
{
    public AccountingSetupScope? GetCurrent()
    {
        var address = http.HttpContext?.Connection.RemoteIpAddress;
        // Synthetic local development only; real hosts provide authenticated scope.
        if (address is null || !System.Net.IPAddress.IsLoopback(address)) return null;
        var query = http.HttpContext?.Request.Query;
        // Local synthetic demo switches only; real hosts resolve these from signed-in user permissions.
        var language = query?["lang"].ToString() == "ar" ? "ar" : "en";
        var profile = new AccountingCompanyProfile
        {
            NameEn = "Demo Trading Company", NameAr = "شركة تجارية تجريبية",
            BranchEn = "Main Branch", BranchAr = "الفرع الرئيسي", StoreCode = "MAIN"
        };
        return new AccountingSetupScope(companyId, "Local demo", isAdministrator,
            isAdministrator ? null : new[] { AccountingSetupPermission.View }, language, profile);
    }
}
