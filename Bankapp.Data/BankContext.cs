using Microsoft.EntityFrameworkCore;

namespace Bankapp.Data;

public sealed class BankContext(DbContextOptions<BankContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Disposition> Dispositions => Set<Disposition>();
    public DbSet<BankTransaction> Transactions => Set<BankTransaction>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Tabellerna ägs av den återställda bankdatabasen.
        model.Entity<Customer>().ToTable("Customers", "dbo");
        model.Entity<Account>().ToTable("Accounts", "dbo");
        model.Entity<Disposition>().ToTable("Dispositions", "dbo");
        model.Entity<BankTransaction>().ToTable("Transactions", "dbo");
        model.Entity<BankTransaction>().HasKey(t => t.TransactionId);
        model.Entity<BankTransaction>().Property(t => t.TransactionId).ValueGeneratedNever();
        model.Entity<Customer>().Property(c => c.Birthday).HasColumnType("date");
        model.Entity<Account>().Property(a => a.Balance).HasPrecision(13, 2);
        model.Entity<BankTransaction>().Property(t => t.Date).HasColumnType("date");
        model.Entity<BankTransaction>().Property(t => t.Amount).HasPrecision(13, 2);
        model.Entity<BankTransaction>().Property(t => t.Balance).HasPrecision(13, 2);
    }
}
