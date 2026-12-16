using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportDesk.Domain.Entities;

namespace SupportDesk.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users");
        b.HasKey(u => u.Id);
        b.Property(u => u.FullName).HasMaxLength(100).IsRequired();
        b.Property(u => u.Email).HasMaxLength(200).IsRequired();
        b.HasIndex(u => u.Email).IsUnique();
        b.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
        b.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        b.Ignore(u => u.IsAdmin);
    }
}

public class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> b)
    {
        b.ToTable("Conversations");
        b.HasKey(c => c.Id);
        b.Property(c => c.Title).HasMaxLength(Conversation.MaxTitleLength).IsRequired();
        b.Property(c => c.LastMessagePreview).HasMaxLength(Conversation.MaxPreviewLength);
        b.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);

        // SQL Server rowversion -> optimistic concurrency (protects take-over / AI reply races).
        b.Property(c => c.RowVersion).IsRowVersion();

        b.HasOne(c => c.Customer)
            .WithMany()
            .HasForeignKey(c => c.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(c => c.AssignedAdmin)
            .WithMany()
            .HasForeignKey(c => c.AssignedAdminId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(c => new { c.Status, c.LastMessageAt });
        b.HasIndex(c => c.CustomerId);

        b.Ignore(c => c.IsEnded);
        b.Ignore(c => c.CanAiRespond);
    }
}

public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> b)
    {
        b.ToTable("Messages");
        b.HasKey(m => m.Id);
        b.Property(m => m.Content).HasMaxLength(8000).IsRequired();
        b.Property(m => m.SenderType).HasConversion<string>().HasMaxLength(20);

        b.HasOne<Conversation>()
            .WithMany()
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(m => m.SenderUser)
            .WithMany()
            .HasForeignKey(m => m.SenderUserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(m => new { m.ConversationId, m.CreatedAt });
    }
}
