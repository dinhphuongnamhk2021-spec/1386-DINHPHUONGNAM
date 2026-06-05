using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using webanhang.Models;

namespace webanhang.Models
{
    public class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
    {
        public void Configure(EntityTypeBuilder<ChatMessage> builder)
        {
            builder.HasKey(cm => cm.Id);
            builder.Property(cm => cm.Message).IsRequired();
            builder.Property(cm => cm.SenderId).IsRequired();
            builder.HasOne<ApplicationUser>()
                   .WithMany()
                   .HasForeignKey(cm => cm.SenderId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
