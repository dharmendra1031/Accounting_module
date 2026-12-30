using Accounting.SqlServer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Accounting.Mvc.Controllers;

[Route("Accounts")]
public sealed class AccountsController : Controller
{
    [HttpGet("")]
    public IActionResult Index()
    {
        var accessor = HttpContext.RequestServices.GetService<IAccountingSetupContextAccessor>();
        if (accessor is null)
            return View("~/Views/Accounts/Index.cshtml"); // Standalone foundation preview only.

        var scope = accessor.GetCurrent();
        if (scope is null || !scope.CanSetup(AccountingSetupPermission.View))
            return StatusCode(403);

        return RedirectToAction(nameof(AccountsSetupController.Index), "AccountsSetup");
    }
}
