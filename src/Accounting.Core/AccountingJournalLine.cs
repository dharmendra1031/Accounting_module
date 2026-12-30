namespace Accounting.Core
{
    public sealed class AccountingJournalLine
    {
        public int AccountId { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
    }
}
