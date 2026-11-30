using Mazad.Models;

namespace Mazad.ViewModels
{
    public class HomeFilterVM
    {
        public IEnumerable<AuctionItem> Auctions { get; set; } = new List<AuctionItem>();
        public IEnumerable<Category> Categories { get; set; } = new List<Category>();
        public int? SelectedCategoryId { get; set; }
        public string? SearchTerm { get; set; }
        public string? SortBy { get; set; } // "ending_soon", "price_asc", "price_desc", "newest"
    }
}
