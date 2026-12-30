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
    public string Version { get; set; } = "";
    public int Id { get; set; }
    public string NameEn { get; set; } = "";
    public string NameAr { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}

public sealed class AccountingPeriod
{
    public string Version { get; set; } = "";
    public bool CanCorrect { get; set; }
    public int Id { get; set; }
    public int FinancialYearId { get; set; }
    public string Name { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsLocked { get; set; }
}

public sealed class AccountingSettings
{
    public string Version { get; set; } = "new";
    public string LegalForm { get; set; } = "";
    public string RegistrationNo { get; set; } = "";
    public string TaxIdentifier { get; set; } = "";
    public string ReportingBasis { get; set; } = "Unspecified";
    public string ReportingLanguage { get; set; } = "Both";
}

public sealed class AccountingSetupPage
{
    public DateTime BusinessDate { get; set; }
    public AccountingCompany Company { get; set; } = new AccountingCompany();
    public AccountingSettings? Settings { get; set; }
    public AccountingCompanyProfile? Profile { get; set; }
    public List<AccountingFinancialYear> Years { get; } = new List<AccountingFinancialYear>();
    public List<AccountingPeriod> Periods { get; } = new List<AccountingPeriod>();
    public bool CanAddYear { get; set; }
    public bool CanEditYear { get; set; }
    public bool CanAddPeriod { get; set; }
    public bool CanGeneratePeriods { get; set; }
    public bool CanLockPeriods { get; set; }
    public bool CanViewSettings { get; set; }
    public bool ReportingBasisLocked { get; set; }
}

// Host profile is read-only display data, not another stored master.
public sealed class AccountingCompanyProfile
{
    public string NameEn { get; set; } = "";
    public string NameAr { get; set; } = "";
    public string BranchEn { get; set; } = "";
    public string BranchAr { get; set; } = "";
    public string AddressEn { get; set; } = "";
    public string AddressAr { get; set; } = "";
    public string StoreCode { get; set; } = "";
    public string PosNo { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string WhatsappNo { get; set; } = "";
}

public static class AccountingSetupPermission
{
    public const string View = "SETUP_VIEW";
    public const string AddYear = "FY_ADD";
    public const string EditYear = "FY_EDIT";
    public const string AddPeriod = "PERIOD_ADD";
    public const string GeneratePeriods = "PERIOD_GENERATE";
    public const string LockPeriod = "PERIOD_LOCK";
    public const string Administrator = "ADMIN_ONLY";
}

// Construct only from the authenticated host's company, role and language.
public sealed class AccountingSetupScope
{
    private readonly HashSet<string> permissions;
    public AccountingSetupScope(int companyId, string actor, bool isAdministrator,
        IEnumerable<string>? permissions = null, string language = "en", AccountingCompanyProfile? profile = null, DateTime? businessDate = null)
    {
        if (companyId <= 0 || string.IsNullOrWhiteSpace(actor) || actor.Length > 128)
            throw new ArgumentException("Invalid accounting scope.");
        CompanyId = companyId;
        Actor = actor;
        IsAdministrator = isAdministrator;
        this.permissions = new HashSet<string>(permissions ?? Array.Empty<string>(), StringComparer.Ordinal);
        Language = language.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";
        Profile = profile;
        BusinessDate = (businessDate ?? DateTime.Today).Date;
    }

    public int CompanyId { get; }
    public string Actor { get; }
    public bool IsAdministrator { get; }
    public string Language { get; }
    public AccountingCompanyProfile? Profile { get; }
    public DateTime BusinessDate { get; }

    public bool Can(string permission) =>
        IsAdministrator || (permission != AccountingSetupPermission.Administrator &&
            permissions.Contains(permission));

    public bool CanSetup(string permission) => Can(AccountingSetupPermission.View) && Can(permission);
}

public class AccountingSetupException : Exception
{
    public AccountingSetupException(string message) : base(message) { }
}

public sealed class AccountingSetupConflictException : AccountingSetupException
{
    public AccountingSetupConflictException() : base("This record has changed. Refresh and try again.") { }
}
