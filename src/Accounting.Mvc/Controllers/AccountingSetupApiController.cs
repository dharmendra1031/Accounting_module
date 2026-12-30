using System;
using Accounting.SqlServer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Accounting.Mvc.Controllers;

[ApiController]
[Route("api/accounts/v1")]
public sealed class AccountingSetupApiController : ControllerBase
{
    [HttpGet("setup")]
    public IActionResult GetSetup() => Handle(AccountingSetupPermission.View,(store,scope)=>Ok(store.Read(scope)));

    [HttpPost("years"), ValidateAntiForgeryToken]
    public IActionResult CreateYear(YearInput input) => SaveYear(null,input);

    [HttpPut("years/{id:int}"), ValidateAntiForgeryToken]
    public IActionResult EditYear(int id,YearInput input) => SaveYear(id,input);

    private IActionResult SaveYear(int? id,YearInput input) => Handle(id.HasValue ? AccountingSetupPermission.EditYear : AccountingSetupPermission.AddYear, (store,scope)=>
    {
        if(!input.StartDate.HasValue||!input.EndDate.HasValue)
            return BadRequest(new {message="Start and end dates are required."});
        store.SaveFinancialYear(scope,id,input.NameEn??"",input.NameAr??"",input.StartDate.Value,input.EndDate.Value,input.Version);
        return Ok(new {message="Financial year saved."});
    });

    [HttpPost("years/{id:int}/periods"), ValidateAntiForgeryToken]
    public IActionResult CreatePeriod(int id,PeriodInput input) => Handle(AccountingSetupPermission.AddPeriod,(store,scope)=>
    {
        if(!input.StartDate.HasValue||!input.EndDate.HasValue)
            return BadRequest(new {message="Start and end dates are required."});
        store.CreatePeriod(scope,id,input.Name??"",input.StartDate.Value,input.EndDate.Value);
        return Ok(new {message="Accounting period saved."});
    });

    [HttpPut("periods/{id:int}"), ValidateAntiForgeryToken]
    public IActionResult EditPeriod(int id, PeriodInput input) => Handle(AccountingSetupPermission.Administrator, (store, scope) =>
    {
        if (!input.StartDate.HasValue || !input.EndDate.HasValue)
            return BadRequest(new { message = "Start and end dates are required." });
        store.EditPeriod(scope, id, input.Name ?? "", input.StartDate.Value, input.EndDate.Value, input.Version ?? "");
        return Ok(new { message = "Accounting period saved." });
    });

    [HttpPost("periods/{id:int}/remove"), ValidateAntiForgeryToken]
    public IActionResult RemovePeriod(int id, VersionInput input) => Handle(AccountingSetupPermission.Administrator, (store, scope) =>
    {
        store.RemovePeriod(scope, id, input.Version ?? "");
        return Ok(new { message = "Accounting period removed." });
    });

    [HttpPost("years/{id:int}/generate"), ValidateAntiForgeryToken]
    public IActionResult Generate(int id) => Handle(AccountingSetupPermission.GeneratePeriods,(store,scope)=>
    {
        store.GenerateMonthlyPeriods(scope,id);
        return Ok(new {message="Monthly periods generated."});
    });

    [HttpPost("periods/{id:int}/lock"), ValidateAntiForgeryToken]
    public IActionResult Lock(int id,LockInput input) => Handle(AccountingSetupPermission.LockPeriod,(store,scope)=>
    {
        if (!input.Locked.HasValue) return BadRequest(new { message = "Select a lock state." });
        store.SetPeriodLock(scope,id,input.Locked.Value,input.Reason,input.Version);
        return Ok(new {message=input.Locked.Value?"Period locked.":"Period reopened."});
    });

    [HttpPost("settings"), ValidateAntiForgeryToken]
    public IActionResult Settings(AccountingSettings input) => Handle(AccountingSetupPermission.Administrator,(store,scope)=>
    {
        store.SaveSettings(scope,input);
        return Ok(new {message="Accounting settings saved."});
    });

    private IActionResult Handle(string permission,Func<AccountingSetupStore,AccountingSetupScope,IActionResult> action)
    {
        var provider=HttpContext.RequestServices;
        var scope=provider.GetService<IAccountingSetupContextAccessor>()?.GetCurrent();
        var store=provider.GetService<AccountingSetupStore>();
        if(scope is null || store is null || !scope.CanSetup(permission))
            return StatusCode(403,new {message="Accounting setup access is not permitted."});
        try { return action(store,scope); }
        catch(AccountingSetupConflictException e){return Conflict(new {message=e.Message});}
        catch(AccountingSetupException e){return BadRequest(new {message=e.Message});}
        catch(UnauthorizedAccessException){return StatusCode(403,new {message="Accounting setup access is not permitted."});}
    }

    public class VersionInput
    {
        public string? Version { get; set; }
    }
    public sealed class YearInput : VersionInput
    {
        public string? NameEn {get;set;}
        public string? NameAr {get;set;}
        public DateTime? StartDate {get;set;}
        public DateTime? EndDate {get;set;}
    }
    public sealed class PeriodInput : VersionInput
    {
        public string? Name {get;set;}
        public DateTime? StartDate {get;set;}
        public DateTime? EndDate {get;set;}
    }
    public sealed class LockInput : VersionInput
    {
        public bool? Locked {get;set;}
        public string? Reason {get;set;}
    }
}
