using Contacts.Mvc.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Mvc.Data;

public sealed class ContactsDbContext(DbContextOptions<ContactsDbContext> options) : IdentityDbContext(options)
{
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<Group> Groups => Set<Group>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Group>().Property(group => group.Name).HasMaxLength(100);
        modelBuilder.Entity<Contact>().Property(contact => contact.Name).HasMaxLength(100);
        modelBuilder.Entity<Contact>().Property(contact => contact.Phone).HasMaxLength(40);
        modelBuilder.Entity<Group>().HasData(
            new Group { Id = 1, Name = "Семья" },
            new Group { Id = 2, Name = "Друзья" },
            new Group { Id = 3, Name = "Работа" });
    }
}
