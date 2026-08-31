using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WedInvite.Web.Models;

namespace WedInvite.Web.Data.Configurations;

public sealed class WishConfiguration : IEntityTypeConfiguration<Wish>
{
    public void Configure(EntityTypeBuilder<Wish> builder)
    {
        builder.HasIndex(w => new { w.IsHidden, w.CreatedAt });

        builder.Property(w => w.Name).HasMaxLength(120);
        builder.Property(w => w.Message).HasMaxLength(500);
        builder.Property(w => w.CreatedAt).HasDefaultValueSql("SYSDATETIMEOFFSET()");

        builder.HasOne(w => w.Guest)
            .WithMany(g => g.Wishes)
            .HasForeignKey(w => w.GuestId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
