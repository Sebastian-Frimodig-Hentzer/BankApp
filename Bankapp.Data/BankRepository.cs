using System.Data;
using Microsoft.EntityFrameworkCore;

namespace Bankapp.Data;

public sealed record CountryStatistics(string? Country, int Customers, int Accounts, decimal Balance);
public enum TransactionKind { Deposit, Withdrawal, Transfer }

public sealed class BankRepository(BankContext db)
{
    public const int CustomerPageSize = 50;
    public const int TransactionPageSize = 20;

    public async Task<IReadOnlyList<CountryStatistics>> GetStatisticsAsync()
    {
        var countries = await db.Customers.GroupBy(c => c.Country)
            .Select(g => new { Country = g.Key, Count = g.Count() }).ToListAsync();
        // Ett gemensamt konto räknas bara en gång per land.
        var accounts = await db.Dispositions
            .Select(d => new { d.Customer.Country, d.AccountId, d.Account.Balance })
            .Distinct().GroupBy(a => a.Country)
            .Select(g => new { Country = g.Key, Count = g.Count(), Balance = g.Sum(a => a.Balance) })
            .ToListAsync();

        return countries.OrderBy(c => c.Country).Select(c =>
        {
            var total = accounts.Find(a => a.Country == c.Country);
            return new CountryStatistics(c.Country, c.Count, total?.Count ?? 0, total?.Balance ?? 0);
        }).ToList();
    }

    public Task<Customer?> GetCustomerAsync(int id) =>
        db.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.CustomerId == id);

    public Task<List<Account>> GetCustomerAccountsAsync(int id) =>
        db.Dispositions.AsNoTracking().Where(d => d.CustomerId == id)
            .Select(d => d.Account).Distinct().OrderBy(a => a.AccountId).ToListAsync();

    public Task<List<Customer>> SearchAsync(string name, string city, int offset) =>
        db.Customers.AsNoTracking()
            .Where(c => (c.Givenname + " " + c.Surname).Contains(name) && (c.City ?? "").Contains(city))
            .OrderBy(c => c.CustomerId).Skip(offset).Take(CustomerPageSize + 1).ToListAsync();

    public Task<Account?> GetAccountAsync(int id) =>
        db.Accounts.AsNoTracking().SingleOrDefaultAsync(a => a.AccountId == id);

    public Task<List<BankTransaction>> GetTransactionsAsync(int id, int? beforeId) =>
        db.Transactions.AsNoTracking().Where(t => t.AccountId == id)
            .Where(t => beforeId == null || db.Transactions.Any(previous =>
                previous.TransactionId == beforeId && previous.AccountId == id &&
                (t.Date < previous.Date || (t.Date == previous.Date && t.TransactionId < previous.TransactionId))))
            .OrderByDescending(t => t.Date).ThenByDescending(t => t.TransactionId)
            .Take(TransactionPageSize + 1).ToListAsync();

    public async Task<string?> MoveMoneyAsync(int accountId, TransactionKind kind, decimal amount, int? targetId)
    {
        if (!Enum.IsDefined(kind) || amount <= 0 || amount > 999999999 || amount != decimal.Round(amount, 2))
            return "Ange ett giltigt belopp med högst två decimaler.";
        if (kind == TransactionKind.Transfer && (targetId is null or <= 0 || targetId == accountId))
            return "Ange ett annat mottagarkonto.";

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        // Bankdatabasen kräver unika transaktionsnummer och referensnummer.
        // Låset hålls tills saldon och rader har sparats, även om två kassörer arbetar samtidigt.
        var numbers = (await db.Database.SqlQueryRaw<LedgerNumbers>(
            """
            SELECT COALESCE(MAX(TransactionId), 0) AS LastId,
                   COALESCE(MIN(ReferenceId), 0) AS FirstReference
            FROM dbo.Transactions WITH (TABLOCKX, HOLDLOCK)
            """).ToListAsync()).Single();
        int entries = kind == TransactionKind.Transfer ? 2 : 1;
        int reference = Math.Min(0, numbers.FirstReference);
        if (numbers.LastId > int.MaxValue - entries || reference < int.MinValue + entries)
            return "Det går inte att skapa fler transaktionsnummer.";
        var ids = kind == TransactionKind.Transfer ? new[] { accountId, targetId!.Value } : new[] { accountId };
        var accounts = new Dictionary<int, Account>();
        foreach (var id in ids.Order())
        {
            var account = await db.Accounts.FromSqlInterpolated(
                $"""SELECT [AccountId], [Balance] FROM [dbo].[Accounts] WITH (UPDLOCK) WHERE [AccountId] = {id}""")
                .SingleOrDefaultAsync();
            if (account is null)
                return $"Konto {id} finns inte.";
            accounts.Add(id, account);
        }

        var source = accounts[accountId];
        if (kind != TransactionKind.Deposit && source.Balance < amount)
            return "Det finns inte tillräckligt med pengar på kontot.";

        const decimal maximumBalance = 99999999999.99m;
        if ((kind == TransactionKind.Deposit && source.Balance + amount > maximumBalance) ||
            (kind == TransactionKind.Transfer && accounts[targetId!.Value].Balance + amount > maximumBalance))
            return "Mottagarkontots saldo skulle bli för högt.";

        var date = DateTime.UtcNow.Date;
        var operation = kind.ToString();
        AddEntry(source, kind == TransactionKind.Deposit ? amount : -amount,
            date, operation, numbers.LastId + 1, reference - 1);

        if (kind == TransactionKind.Transfer)
            AddEntry(accounts[targetId!.Value], amount, date, operation, numbers.LastId + 2, reference - 2);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }

    private sealed record LedgerNumbers(int LastId, int FirstReference);

    private void AddEntry(Account account, decimal change, DateTime date, string operation,
        int transactionId, int referenceId)
    {
        account.Balance += change;
        db.Transactions.Add(new BankTransaction
        {
            TransactionId = transactionId,
            ReferenceId = referenceId,
            AccountId = account.AccountId,
            Date = date,
            Type = change > 0 ? "Credit" : "Debit",
            Operation = operation,
            Amount = Math.Abs(change),
            Balance = account.Balance
        });
    }
}
