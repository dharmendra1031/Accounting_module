using System;
using System.Collections.Generic;

namespace Accounting.Core
{
    public sealed class JournalTotals
    {
        internal JournalTotals(decimal debit, decimal credit)
        {
            Debit = debit;
            Credit = credit;
        }

        public decimal Debit { get; }
        public decimal Credit { get; }
    }

    public static class JournalValidator
    {
        private const decimal MaximumAmount = 999999999999999.9999m;

        public static JournalTotals Validate(IReadOnlyList<AccountingJournalLine> lines, int precision)
        {
            if (precision < 0 || precision > 4)
                throw new ArgumentOutOfRangeException(nameof(precision));
            if (lines == null) throw new ArgumentNullException(nameof(lines));
            if (lines.Count < 2 || lines.Count > 40)
                throw new ArgumentException("A voucher requires 2 to 40 lines.", nameof(lines));

            decimal debit = 0, credit = 0;
            foreach (var line in lines)
            {
                if (line == null || line.AccountId <= 0 ||
                    !ValidAmount(line.Debit, precision) || !ValidAmount(line.Credit, precision) ||
                    (line.Debit > 0) == (line.Credit > 0))
                    throw new ArgumentException("Each line requires a valid account and one positive debit or credit.", nameof(lines));

                debit += line.Debit;
                credit += line.Credit;
            }

            if (debit != credit)
                throw new ArgumentException("Total debit and credit must match.", nameof(lines));

            return new JournalTotals(debit, credit);
        }

        private static bool ValidAmount(decimal value, int precision) =>
            value >= 0 && value <= MaximumAmount && decimal.Round(value, precision) == value;
    }
}
