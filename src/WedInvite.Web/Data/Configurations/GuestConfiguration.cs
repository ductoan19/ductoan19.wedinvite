using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WedInvite.Web.Models;

namespace WedInvite.Web.Data.Configurations;

public sealed class GuestConfiguration : IEntityTypeConfiguration<Guest>
{
    public void Configure(EntityTypeBuilder<Guest> builder)
    {
        builder.HasIndex(g => g.Slug).IsUnique();
        builder.HasIndex(g => g.Slug2).IsUnique();
        builder.HasIndex(g => new { g.InvitedVenue, g.InvitedAt });

        builder.Property(g => g.Slug).HasMaxLength(32).IsUnicode(false);
        builder.Property(g => g.Slug2).HasMaxLength(32).IsUnicode(false);
        builder.Property(g => g.DisplayName).HasMaxLength(120);
        builder.Property(g => g.Salutation).HasMaxLength(40);
        builder.Property(g => g.DisplayName2).HasMaxLength(120);
        builder.Property(g => g.InvitedSeats).HasDefaultValue(0);
        builder.Property(g => g.PersonalMessage).HasMaxLength(500);
        builder.Property(g => g.PersonalMessage2).HasMaxLength(500);
        builder.Property(g => g.InvitedVenue)
            .HasConversion<string>()
            .HasMaxLength(10)
            .HasDefaultValue(VenueSide.Groom);
        builder.Property(g => g.CreatedAt).HasDefaultValueSql("SYSDATETIMEOFFSET()");
    }
}
