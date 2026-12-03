using Contacts.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Api.Data;

public sealed class DirectoryDbContext(DbContextOptions<DirectoryDbContext> options) : IdentityDbContext(options)
{
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<Group> Groups => Set<Group>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Group>().Property(group => group.Name).HasMaxLength(100);
        modelBuilder.Entity<Contact>().Property(contact => contact.Name).HasMaxLength(100);
        modelBuilder.Entity<Contact>().Property(contact => contact.Phone).HasMaxLength(40);
        modelBuilder.Entity<Group>().HasMany(group => group.Contacts).WithOne(contact => contact.Group)
            .HasForeignKey(contact => contact.GroupId).OnDelete(DeleteBehavior.Restrict);
    }
}
