using BlindPick.Domain.Games;

namespace BlindPick.Application.Ports;

public sealed class ConcurrentUpdateException : Exception;

public interface IGameRepository
{
    Task AddAsync(Game game, CancellationToken ct = default);

    Task<Game?> FindAsync(Guid id, CancellationToken ct = default);

    /// <summary>The games with a seat of this account, newest first.</summary>
    Task<IReadOnlyList<Game>> FindByUserAsync(string userId, CancellationToken ct = default);

    /// <summary>Throws <see cref="ConcurrentUpdateException"/> when the game changed since it was loaded.</summary>
    Task SaveAsync(Game game, CancellationToken ct = default);

    /// <summary>Games with a seat of an account are kept.</summary>
    Task<long> DeleteAnonymousCreatedBeforeAsync(DateTimeOffset cutoff, CancellationToken ct = default);
}
