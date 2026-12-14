using Microsoft.EntityFrameworkCore;
using Bank.Api.Accounts;
using Bank.Api.Cards;
using Bank.Api.Mobile;

namespace Bank.Api.Data;

public class BankDbContext(DbContextOptions<BankDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountMovement> AccountMovements => Set<AccountMovement>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<PaymentRequest> PaymentRequests => Set<PaymentRequest>();
    public DbSet<BankMerchant> BankMerchants => Set<BankMerchant>();
    public DbSet<BankCustomer> BankCustomers => Set<BankCustomer>();
    public DbSet<QrPayment> QrPayments => Set<QrPayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BankDbContext).Assembly);
    }
}
