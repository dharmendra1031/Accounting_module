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
    builder.Services.AddScoped<IAccountingSetupContextAccessor, DemoSetupContext>(services =>
        new DemoSetupContext(services.GetRequiredService<IHttpContextAccessor>(), company));
}

var app = builder.Build();
app.UseStaticFiles();
app.MapGet("/", () => Results.Redirect(setupEnabled ? "/Accounts/Setup" : "/Accounts"));
app.MapControllers();
app.Run();

sealed class DemoSetupContext(IHttpContextAccessor http, int companyId) : IAccountingSetupContextAccessor
{
    public AccountingSetupScope? GetCurrent()
    {
        var address = http.HttpContext?.Connection.RemoteIpAddress;
        // Synthetic local development only; real hosts provide authenticated scope.
        return address is not null && System.Net.IPAddress.IsLoopback(address)
            ? new AccountingSetupScope(companyId, "Local demo", true) : null;
    }
}
