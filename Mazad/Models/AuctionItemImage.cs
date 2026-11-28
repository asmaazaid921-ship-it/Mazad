using System.ComponentModel.DataAnnotations.Schema;

namespace Mazad.Models
{
    public class AuctionItemImage
    {
        public int Id { get; set; }

        public int AuctionItemId { get; set; }

        [ForeignKey(nameof(AuctionItemId))]
        public AuctionItem AuctionItem { get; set; } = null!;

        public string ImagePath { get; set; } = string.Empty;
    }
}
