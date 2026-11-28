using System.ComponentModel.DataAnnotations.Schema;

namespace Mazad.Models
{
    public class Bid
    {
        public int Id { get; set; }

        public int AuctionItemId { get; set; }

        [ForeignKey(nameof(AuctionItemId))]
        public AuctionItem AuctionItem { get; set; } = null!;

        public string BidderId { get; set; } = string.Empty;

        [ForeignKey(nameof(BidderId))]
        public ApplicationUser Bidder { get; set; } = null!;

        public decimal Amount { get; set; }

        public DateTime BidTime { get; set; } = DateTime.UtcNow;
    }
}
