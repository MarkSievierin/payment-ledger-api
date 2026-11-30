namespace PaymentLedger.Domain.Ledger;

public sealed class Journal
{
    private Journal(IReadOnlyCollection<LedgerEntry> entries)
    {
        Entries = entries;
    }

    public IReadOnlyCollection<LedgerEntry> Entries { get; }

    public bool IsBalanced =>
        Entries.Where(entry => entry.Direction == LedgerDirection.Debit).Sum(entry => entry.AmountMinor)
        == Entries.Where(entry => entry.Direction == LedgerDirection.Credit).Sum(entry => entry.AmountMinor);

    public static Journal Create(params LedgerEntry[] entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        if (entries.Length == 0)
        {
            throw new ArgumentException("A journal must contain entries.", nameof(entries));
        }

        var currencies = entries.Select(entry => entry.Currency).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (currencies.Length != 1)
        {
            throw new InvalidOperationException("A journal must use one currency.");
        }

        var journal = new Journal(entries);
        if (!journal.IsBalanced)
        {
            throw new InvalidOperationException("A journal must be balanced.");
        }

        return journal;
    }
}
