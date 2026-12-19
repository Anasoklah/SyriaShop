using SyriaShop.Domain;

namespace SyriaShop.Application.Identity;

public interface IRefreshTokenRepository
{
    // Token arguments are SHA-256 hashes computed by the identity service, not raw secrets.
    Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);

    Task<bool> TryRevokeActiveTokenAsync(string token, DateTimeOffset revokedAt, string? replacedByToken, CancellationToken cancellationToken = default);

    Task RevokeActiveTokensForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    void Add(RefreshToken refreshToken);
}
