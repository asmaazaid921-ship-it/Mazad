using System.ComponentModel.DataAnnotations;

namespace Mazad.ViewModels
{
    public class BidVM
    {
        [Required]
        public int AuctionItemId { get; set; }

        [Required(ErrorMessage = "يرجى تحديد مبلغ المزايدة")]
        [Range(1, 100000000, ErrorMessage = "المبلغ يجب أن يكون أكبر من الصفر")]
        [Display(Name = "مبلغ العرض")]
        public decimal Amount { get; set; }
    }
}
