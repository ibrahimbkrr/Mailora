using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Entities;

namespace MYAcademy_IdentityEmailProject.Context
{
    public class EmailContext : IdentityDbContext<AppUser>
    {
        public EmailContext(DbContextOptions<EmailContext> options)
            : base(options)
        {
        }

        public DbSet<Message> Messages { get; set; }

        public DbSet<Category> Categories { get; set; }

        public DbSet<MessageUserState> MessageUserStates { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Message - Sender ilişkisi
            modelBuilder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany(u => u.SentMessages)
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            // Message - Receiver ilişkisi
            modelBuilder.Entity<Message>()
                .HasOne(m => m.Receiver)
                .WithMany(u => u.ReceivedMessages)
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            // Message - Category ilişkisi
            modelBuilder.Entity<Message>()
                .HasOne(m => m.Category)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Yanıtlanan mesaj ilişkisi
            modelBuilder.Entity<Message>()
                .HasOne(m => m.ReplyToMessage)
                .WithMany()
                .HasForeignKey(m => m.ReplyToMessageId)
                .OnDelete(DeleteBehavior.Restrict);

            // İletilen mesaj ilişkisi
            modelBuilder.Entity<Message>()
                .HasOne(m => m.ForwardedMessage)
                .WithMany()
                .HasForeignKey(m => m.ForwardedMessageId)
                .OnDelete(DeleteBehavior.Restrict);

            // MessageUserState - Message ilişkisi
            modelBuilder.Entity<MessageUserState>()
                .HasOne(s => s.Message)
                .WithMany(m => m.UserStates)
                .HasForeignKey(s => s.MessageId)
                .OnDelete(DeleteBehavior.Cascade);

            // MessageUserState - AppUser ilişkisi
            modelBuilder.Entity<MessageUserState>()
                .HasOne(s => s.User)
                .WithMany(u => u.MessageStates)
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Kullanıcı ve mesaj kombinasyonu benzersiz olmalı
            modelBuilder.Entity<MessageUserState>()
                .HasIndex(s => new { s.MessageId, s.UserId })
                .IsUnique();

            // Gelen mesaj indeksi
            modelBuilder.Entity<Message>()
                .HasIndex(m => new { m.ReceiverId, m.SentDate });

            // Gönderilen mesaj indeksi
            modelBuilder.Entity<Message>()
                .HasIndex(m => new { m.SenderId, m.SentDate });

            // Kullanıcı durumları indeksi
            modelBuilder.Entity<MessageUserState>()
                .HasIndex(s => s.UserId);
        }
    }
}