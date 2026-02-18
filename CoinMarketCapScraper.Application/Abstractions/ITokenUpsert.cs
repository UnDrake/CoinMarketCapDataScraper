using CoinMarketCapScraper.Application.Contracts.Token;

namespace CoinMarketCapScraper.Application.Abstractions
{
    public interface ITokenUpsert
    {
        Task UpsertAsync(IReadOnlyList<TokenDto> tokens, DateTime nowUtc, CancellationToken ct = default);
    }
}
