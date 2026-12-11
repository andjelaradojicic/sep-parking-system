using Bank.Api.Accounts;
using Bank.Api.Cards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Api.Data.Configurations;

internal sealed class PaymentRequestConfiguration : IEntityTypeConfiguration<PaymentRequest>
{
    public const string RequestIndex = "ix_payment_requests_merchant_stan_timestamp";

    public void Configure(EntityTypeBuilder<PaymentRequest> request)
    {
        request.ToTable("payment_requests");
        request.HasIndex(x => x.PaymentId).IsUnique();
        request.HasIndex(x => new { x.BankMerchantId, x.Stan, x.PspTimestamp }).IsUnique().HasDatabaseName(RequestIndex);
        request.HasIndex(x => x.GlobalTransactionId).IsUnique();
        request.HasOne<BankMerchant>().WithMany().HasForeignKey(x => x.BankMerchantId)
            .HasPrincipalKey(x => x.BankMerchantId).OnDelete(DeleteBehavior.Restrict);
        request.Property(x => x.BankMerchantId).HasMaxLength(64);
        request.Property(x => x.Stan).HasMaxLength(6).IsFixedLength();
        request.Property(x => x.Amount).HasPrecision(18, 2);
        request.Property(x => x.Currency).HasMaxLength(3).IsFixedLength();
        request.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
    }
}
