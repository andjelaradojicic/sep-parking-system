using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Psp.Api.Domain;

namespace Psp.Api.Data.Configurations;

public class AdminConfiguration : IEntityTypeConfiguration<Admin>
{
    public void Configure(EntityTypeBuilder<Admin> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Username).HasMaxLength(64);
        b.Property(x => x.PasswordHash).HasMaxLength(200);
        b.HasIndex(x => x.Username).IsUnique();
    }
}
