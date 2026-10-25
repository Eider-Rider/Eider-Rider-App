using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eider_Rider.Persistence.Domain.Users;

public class RefreshTokenEntity
{
    public Guid Id { get; init; }
    public required string Token { get; init; }
    public required DateTime ExpiresAt { get; init; }
    public required Guid UserId { get; init; }
    public UserEntity User { get; init; }
}

internal class RefreshTokenEntityConfiguration : IEntityTypeConfiguration<RefreshTokenEntity>
{
    public void Configure(EntityTypeBuilder<RefreshTokenEntity> builder)
    {
        builder.HasKey(x => x.Id);
        
        builder.HasOne(x => x.User)
            .WithOne(u => u.RefreshToken)
            .HasForeignKey<RefreshTokenEntity>(x => x.UserId);
    }
}