using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WedInvite.Web.Models;

namespace WedInvite.Web.Data;

public sealed class WeddingDbContext(DbContextOptions<WeddingDbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<Guest> Guests => Set<Guest>();

    public DbSet<Rsvp> Rsvps => Set<Rsvp>();

    public DbSet<Wish> Wishes => Set<Wish>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WeddingDbContext).Assembly);
    }
}
