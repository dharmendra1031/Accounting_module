using Microsoft.AspNetCore.Mvc;

namespace Accounting.Mvc.Controllers;

[Route("Accounts")]
public sealed class AccountsController : Controller
{
    // Foundation preview only; no data reads or financial writes.
    [HttpGet("")]
    public IActionResult Index() => View("~/Views/Accounts/Index.cshtml");
}
