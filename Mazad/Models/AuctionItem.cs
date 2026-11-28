using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mazad.Models
{
    public class AuctionItem
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150, MinimumLength = 3)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string MainImage { get; set; } = "default.png";

        [Range(0.01, double.MaxValue)]
        public decimal StartingPrice { get; set; }

        public decimal CurrentPrice { get; set; }

        [Range(0.01, double.MaxValue)]
        public decimal MinBidIncrement { get; set; } = 1;

        public DateTime StartTime { get; set; } = DateTime.UtcNow;

        public DateTime EndTime { get; set; }

        public bool IsClosed { get; set; } = false;

        public bool IsPaid { get; set; } = false;

        // ── Seller ─────────────────────────────────────────────
        public string SellerId { get; set; } = string.Empty;

        [ForeignKey(nameof(SellerId))]
        public ApplicationUser Seller { get; set; } = null!;

        // ── Winner (set when auction closes) ───────────────────
        public string? WinnerId { get; set; }

        [ForeignKey(nameof(WinnerId))]
        public ApplicationUser? Winner { get; set; }

        // ── Category ───────────────────────────────────────────
        public int CategoryId { get; set; }

        [ForeignKey(nameof(CategoryId))]
        public Category Category { get; set; } = null!;

        // ── Navigation ─────────────────────────────────────────
        public ICollection<AuctionItemImage> Images { get; set; } = [];
        public ICollection<Bid> Bids { get; set; } = [];
        public Payment? Payment { get; set; }
    }
}
