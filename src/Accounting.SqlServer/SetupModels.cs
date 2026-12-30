using System;
using System.Collections.Generic;

namespace Accounting.SqlServer;

public sealed class AccountingCompany
{
    public int Id { get; set; }
    public string NameEn { get; set; } = "";
    public string NameAr { get; set; } = "";
    public string BaseCurrency { get; set; } = "";
    public int Precision { get; set; }
}

public sealed class AccountingFinancialYear
{
    public int Id { get; set; }
    public string NameEn { get; set; } = "";
    public string NameAr { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}

public sealed class AccountingPeriod
{
    public int Id { get; set; }
    public int FinancialYearId { get; set; }
    public string Name { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsLocked { get; set; }
}

public sealed class AccountingSettings
{
    public string LegalForm { get; set; } = "";
    public string RegistrationNo { get; set; } = "";
    public string TaxIdentifier { get; set; } = "";
    public string ReportingBasis { get; set; } = "Unspecified";
    public string ReportingLanguage { get; set; } = "Both";
}

public sealed class AccountingSetupPage
{
    public AccountingCompany Company { get; set; } = new AccountingCompany();
    public AccountingSettings Settings { get; set; } = new AccountingSettings();
    public List<AccountingFinancialYear> Years { get; } = new List<AccountingFinancialYear>();
    public List<AccountingPeriod> Periods { get; } = new List<AccountingPeriod>();
    public bool CanManage { get; set; }
}

// Construct only from a host's authenticated, server-side company context.
public sealed class AccountingSetupScope
{
    public AccountingSetupScope(int companyId, string actor, bool canManage)
    {
        if (companyId <= 0 || string.IsNullOrWhiteSpace(actor) || actor.Length > 128)
            throw new ArgumentException("Invalid accounting scope.");
        CompanyId = companyId;
        Actor = actor;
        CanManage = canManage;
    }
    public int CompanyId { get; }
    public string Actor { get; }
    public bool CanManage { get; }
}

public sealed class AccountingSetupException : Exception
{
    public AccountingSetupException(string message) : base(message) { }
}
