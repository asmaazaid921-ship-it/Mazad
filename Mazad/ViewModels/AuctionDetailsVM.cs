using Mazad.Models;

namespace Mazad.ViewModels
{
    public class AuctionDetailsVM
    {
        public AuctionItem Auction { get; set; } = null!;
        public IEnumerable<Bid> Bids { get; set; } = new List<Bid>();
        public decimal MinimumNextBid { get; set; }
        public bool CanBid { get; set; }
        public string? CannotBidReason { get; set; }
        public string? CurrentUserId { get; set; }
        public BidVM NewBid { get; set; } = new BidVM();
    }
}
