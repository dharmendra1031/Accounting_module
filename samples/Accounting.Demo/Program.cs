using Accounting.Mvc.Controllers;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews().AddApplicationPart(typeof(AccountsController).Assembly);
var app = builder.Build();
app.MapGet("/", () => Results.Redirect("/Accounts"));
app.MapControllers();
app.Run();
