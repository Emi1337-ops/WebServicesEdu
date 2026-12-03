using Contacts.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Api.Data;

public sealed class DirectoryDbContext(DbContextOptions<DirectoryDbContext> options) : IdentityDbContext(options)
{
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Group>().Property(group => group.Name).HasMaxLength(100);
        modelBuilder.Entity<Contact>().Property(contact => contact.Name).HasMaxLength(100);
        modelBuilder.Entity<Contact>().Property(contact => contact.Phone).HasMaxLength(40);
        modelBuilder.Entity<Group>().HasMany(group => group.Contacts).WithOne(contact => contact.Group)
            .HasForeignKey(contact => contact.GroupId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ChatMessage>(message =>
        {
            message.Property(item => item.Text).HasMaxLength(2000);
            message.Property(item => item.SentAtUtc)
                .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
            message.HasOne(item => item.Sender).WithMany().OnDelete(DeleteBehavior.Restrict);
            message.HasOne(item => item.Recipient).WithMany().OnDelete(DeleteBehavior.Restrict);
            message.HasIndex(item => item.SentAtUtc);
        });
    }
}
