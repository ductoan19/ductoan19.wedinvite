using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WedInvite.Web.Models;

namespace WedInvite.Web.Data.Configurations;

public sealed class RsvpConfiguration : IEntityTypeConfiguration<Rsvp>
{
    public void Configure(EntityTypeBuilder<Rsvp> builder)
    {
        // Filtered so the anonymous rows from the generic invitation, which all
        // have a null GuestId, do not collide on the unique index.
        builder.HasIndex(r => r.GuestId).IsUnique().HasFilter("[GuestId] IS NOT NULL");

        builder.Property(r => r.Name).HasMaxLength(120);
        builder.Property(r => r.Note).HasMaxLength(300);
        builder.Property(r => r.Attending).HasConversion<string>().HasMaxLength(10);
        builder.Property(r => r.CreatedAt).HasDefaultValueSql("SYSDATETIMEOFFSET()");

        builder.HasOne(r => r.Guest)
            .WithOne(g => g.Rsvp!)
            .HasForeignKey<Rsvp>(r => r.GuestId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
