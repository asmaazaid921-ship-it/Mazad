using Microsoft.EntityFrameworkCore;

namespace Mazad.Repositories
{
    public interface IAuctionRepository : IRepository<AuctionItem>
    {
        Task<IEnumerable<AuctionItem>> GetOpenAuctionsAsync(int? categoryId = null, string? search = null);
        Task<IEnumerable<AuctionItem>> GetBySellerAsync(string sellerId);
        Task<IEnumerable<AuctionItem>> GetBiddenByUserAsync(string userId);
        Task<IEnumerable<AuctionItem>> GetExpiredUnclosedAsync();
    }
}
