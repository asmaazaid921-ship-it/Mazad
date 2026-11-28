using System.ComponentModel.DataAnnotations.Schema;

namespace Mazad.Models
{
    public class Payment
    {
        public int Id { get; set; }

        public int AuctionItemId { get; set; }

        [ForeignKey(nameof(AuctionItemId))]
        public AuctionItem AuctionItem { get; set; } = null!;

        public string BuyerId { get; set; } = string.Empty;

        [ForeignKey(nameof(BuyerId))]
        public ApplicationUser Buyer { get; set; } = null!;

        public decimal Amount { get; set; }

        public string? StripeSessionId { get; set; }
        public string? StripePaymentIntentId { get; set; }

        /// <summary>"Pending" | "Completed" | "Failed"</summary>
        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? PaidAt { get; set; }
    }
}
