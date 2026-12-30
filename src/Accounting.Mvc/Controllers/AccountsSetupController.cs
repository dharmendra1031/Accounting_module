using Accounting.SqlServer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Accounting.Mvc.Controllers;

[Route("Accounts/Setup")]
public sealed class AccountsSetupController : Controller
{
    [HttpGet("")]
    public IActionResult Index()
    {
        var scope = HttpContext.RequestServices.GetService<IAccountingSetupContextAccessor>()?.GetCurrent();
        if (scope is null || !scope.CanSetup(AccountingSetupPermission.View))
            return StatusCode(403);

        ViewData["AccountingLanguage"] = scope.Language;
        return View("~/Views/Accounts/Setup.cshtml");
    }
}
