using Accounting.SqlServer;

namespace Accounting.Mvc;

// Each host resolves the authorized company and actor from its existing login.
// Returning null denies access; never construct this scope from request body IDs.
public interface IAccountingSetupContextAccessor
{
    AccountingSetupScope? GetCurrent();
}
