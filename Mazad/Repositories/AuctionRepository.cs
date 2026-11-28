using Microsoft.EntityFrameworkCore;

namespace Mazad.Repositories
{
    public class AuctionRepository : Repository<AuctionItem>, IAuctionRepository
    {
        public AuctionRepository(ApplicationDbContext context) : base(context) { }

        public async Task<IEnumerable<AuctionItem>> GetOpenAuctionsAsync(
            int? categoryId = null, string? search = null)
        {
            var query = _context.AuctionItems
                .Include(a => a.Category)
                .Include(a => a.Seller)
                .Where(a => !a.IsClosed && a.EndTime > DateTime.UtcNow)
                .AsQueryable();

            if (categoryId.HasValue)
                query = query.Where(a => a.CategoryId == categoryId.Value);

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(a => a.Title.Contains(search));

            return await query.OrderBy(a => a.EndTime).ToListAsync();
        }

        public async Task<IEnumerable<AuctionItem>> GetBySellerAsync(string sellerId)
            => await _context.AuctionItems
                .Include(a => a.Category)
                .Include(a => a.Bids)
                .Where(a => a.SellerId == sellerId)
                .OrderByDescending(a => a.StartTime)
                .ToListAsync();

        public async Task<IEnumerable<AuctionItem>> GetBiddenByUserAsync(string userId)
            => await _context.AuctionItems
                .Include(a => a.Seller)
                .Include(a => a.Bids)
                .Where(a => a.Bids.Any(b => b.BidderId == userId))
                .OrderByDescending(a => a.EndTime)
                .ToListAsync();

        public async Task<IEnumerable<AuctionItem>> GetExpiredUnclosedAsync()
            => await _context.AuctionItems
                .Include(a => a.Seller)
                .Include(a => a.Bids)
                    .ThenInclude(b => b.Bidder)
                .Where(a => !a.IsClosed && a.EndTime <= DateTime.UtcNow)
                .ToListAsync();
    }
}
