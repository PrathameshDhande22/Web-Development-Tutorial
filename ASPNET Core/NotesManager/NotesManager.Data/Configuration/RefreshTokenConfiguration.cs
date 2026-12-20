using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotesManager.Data.Models;

namespace NotesManager.Data.Configuration
{
    public class RefreshTokenConfiguration : IEntityTypeConfiguration<UserRefreshTokens>
    {
        public void Configure(EntityTypeBuilder<UserRefreshTokens> builder)
        {
            // Configure the Relationship
            builder.HasOne(ur => ur.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // configuring the Index
            builder.HasIndex(ur => ur.Token);
        }
    }
}
