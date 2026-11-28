using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Mazad.ViewModels
{
    public class AuctionItemVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "عنوان المزاد مطلوب")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "العنوان يجب أن يكون بين 3 و 150 حرفاً")]
        [Display(Name = "عنوان المزاد")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "وصف المزاد والسلعة")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "السعر الابتدائي مطلوب")]
        [Range(1, 100000000, ErrorMessage = "السعر الابتدائي يجب أن يكون 1 ج.م على الأقل")]
        [Display(Name = "السعر الابتدائي")]
        public decimal StartingPrice { get; set; }

        [Required(ErrorMessage = "الحد الأدنى للزيادة مطلوب")]
        [Range(1, 1000000, ErrorMessage = "الحد الأدنى للزيادة يجب أن يكون 1 ج.م على الأقل")]
        [Display(Name = "الحد الأدنى للزيادة (Bid Increment)")]
        public decimal MinBidIncrement { get; set; } = 50;

        [Required(ErrorMessage = "تاريخ ووقت انتهاء المزاد مطلوب")]
        [Display(Name = "تاريخ ووقت انتهاء المزاد")]
        public DateTime EndTime { get; set; } = DateTime.Now.AddDays(3);

        [Required(ErrorMessage = "يرجى اختيار التصنيف")]
        [Display(Name = "التصنيف")]
        public int CategoryId { get; set; }

        [Display(Name = "الصورة الرئيسية للمنتج")]
        public IFormFile? MainImageFile { get; set; }

        [Display(Name = "صور إضافية للمنتج")]
        public List<IFormFile>? AdditionalImages { get; set; }
    }
}
