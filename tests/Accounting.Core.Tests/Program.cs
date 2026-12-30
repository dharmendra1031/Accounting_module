using Accounting.Core;

static AccountingJournalLine D(decimal amount, int id = 1) => new() { AccountId = id, Debit = amount };
static AccountingJournalLine C(decimal amount, int id = 2) => new() { AccountId = id, Credit = amount };
static void Reject(Action test)
{
    try { test(); }
    catch (ArgumentException) { return; }
    throw new Exception("Expected rejection.");
}

var sale = JournalValidator.Validate(new[] { D(10m), C(10m), D(6m, 3), C(6m, 4) }, 3);
if (sale.Debit != 16m || sale.Credit != 16m) throw new Exception("Incorrect totals");
JournalValidator.Validate(new[] { D(100.25m), C(100.25m) }, 2);
JournalValidator.Validate(new[] { D(1.1234m), C(1.1234m) }, 4);
Reject(() => JournalValidator.Validate(new[] { D(1.001m), C(1.001m) }, 2));
Reject(() => JournalValidator.Validate(new[] { D(1), C(2) }, 3));
Reject(() => JournalValidator.Validate(new[] { D(1, 0), C(1) }, 3));
Reject(() => JournalValidator.Validate(new[] { D(0), C(0) }, 3));
Reject(() => JournalValidator.Validate(new[] { D(-1), C(-1) }, 3));
Reject(() => JournalValidator.Validate(new[] { new AccountingJournalLine { AccountId = 1, Debit = 1, Credit = 1 }, C(1) }, 3));
Reject(() => JournalValidator.Validate(new[] { D(1) }, 3));
Reject(() => JournalValidator.Validate(Enumerable.Repeat(D(1), 41).ToArray(), 3));
Reject(() => JournalValidator.Validate(new[] { D(1), C(1) }, 5));
Reject(() => JournalValidator.Validate(new[] { D(1000000000000000m), C(1000000000000000m) }, 3));
Console.WriteLine("13 accounting validation checks passed.");
