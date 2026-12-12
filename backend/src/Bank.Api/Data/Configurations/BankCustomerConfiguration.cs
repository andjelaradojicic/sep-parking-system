using Bank.Api.Accounts;
using Bank.Api.Mobile;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Api.Data.Configurations;

internal sealed class BankCustomerConfiguration : IEntityTypeConfiguration<BankCustomer>
{
    public void Configure(EntityTypeBuilder<BankCustomer> customer)
    {
        customer.ToTable("bank_customers");
        customer.HasIndex(x => x.Username).IsUnique();
        customer.HasMany<Account>().WithOne().HasForeignKey(x => x.OwnerCustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        customer.Property(x => x.Username).HasMaxLength(64);
        customer.Property(x => x.PasswordHash).HasMaxLength(200);
        customer.Property(x => x.FullName).HasMaxLength(120);
    }
}
