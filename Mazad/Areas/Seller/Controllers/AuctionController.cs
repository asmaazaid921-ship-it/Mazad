using System.Security.Claims;
using Mazad.Repositories;
using Mazad.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Mazad.Areas.Seller.Controllers
{
    [Area("Seller")]
    [Authorize]
    public class AuctionController : Controller
    {
        private readonly IAuctionRepository _auctionRepo;
        private readonly IRepository<Category> _categoryRepo;
        private readonly IRepository<AuctionItemImage> _imageRepo;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public AuctionController(
            IAuctionRepository auctionRepo,
            IRepository<Category> categoryRepo,
            IRepository<AuctionItemImage> imageRepo,
            IWebHostEnvironment webHostEnvironment)
        {
            _auctionRepo = auctionRepo;
            _categoryRepo = categoryRepo;
            _imageRepo = imageRepo;
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var auctions = await _auctionRepo.GetBySellerAsync(userId);
            return View(auctions);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateCategoriesDropdown();
            var model = new AuctionItemVM
            {
                EndTime = DateTime.Now.AddDays(3),
                MinBidIncrement = 50,
                StartingPrice = 100
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AuctionItemVM model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            if (model.EndTime <= DateTime.Now)
            {
                ModelState.AddModelError(nameof(model.EndTime), "تاريخ ووقت انتهاء المزاد يجب أن يكون في المستقبل.");
            }

            if (model.MainImageFile is null || model.MainImageFile.Length == 0)
            {
                ModelState.AddModelError(nameof(model.MainImageFile), "الصورة الرئيسية مطلوبة لإنشاء المزاد.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateCategoriesDropdown();
                return View(model);
            }

            // Save Main Image
            string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "auctions");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            string mainFileName = Guid.NewGuid().ToString() + Path.GetExtension(model.MainImageFile!.FileName);
            string mainFilePath = Path.Combine(uploadsFolder, mainFileName);
            using (var fileStream = new FileStream(mainFilePath, FileMode.Create))
            {
                await model.MainImageFile.CopyToAsync(fileStream);
            }

            var auction = new AuctionItem
            {
                Title = model.Title,
                Description = model.Description,
                CategoryId = model.CategoryId,
                StartingPrice = model.StartingPrice,
                CurrentPrice = model.StartingPrice,
                MinBidIncrement = model.MinBidIncrement,
                StartTime = DateTime.UtcNow,
                EndTime = model.EndTime.ToUniversalTime(),
                SellerId = userId,
                MainImage = mainFileName,
                IsClosed = false
            };

            await _auctionRepo.CreateAsync(auction);
            await _auctionRepo.CommitAsync();

            // Save Additional Images if provided
            if (model.AdditionalImages is not null && model.AdditionalImages.Count > 0)
            {
                foreach (var imgFile in model.AdditionalImages)
                {
                    if (imgFile.Length > 0)
                    {
                        string subFileName = Guid.NewGuid().ToString() + Path.GetExtension(imgFile.FileName);
                        string subFilePath = Path.Combine(uploadsFolder, subFileName);
                        using (var subStream = new FileStream(subFilePath, FileMode.Create))
                        {
                            await imgFile.CopyToAsync(subStream);
                        }

                        await _imageRepo.CreateAsync(new AuctionItemImage
                        {
                            AuctionItemId = auction.Id,
                            ImagePath = subFileName
                        });
                    }
                }
                await _imageRepo.CommitAsync();
            }

            TempData["Success"] = "تم نشر المزاد الخاص بك بنجاح! يمكن للجميع الآن البدء بالمزايدة.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var auction = await _auctionRepo.GetOneAsync(
                filter: a => a.Id == id && a.SellerId == userId,
                includes: [a => a.Bids]);

            if (auction is null)
                return NotFound();

            if (auction.Bids.Any())
            {
                TempData["Error"] = "عفواً، لا يمكن تعديل بيانات المزاد بعد أن بدأت المزايدة عليه بالفعل حفاظاً على النزاهة.";
                return RedirectToAction(nameof(Index));
            }

            if (auction.IsClosed || auction.EndTime <= DateTime.UtcNow)
            {
                TempData["Error"] = "لا يمكن تعديل مزاد مغلق أو منتهي.";
                return RedirectToAction(nameof(Index));
            }

            await PopulateCategoriesDropdown();

            var vm = new AuctionItemVM
            {
                Id = auction.Id,
                Title = auction.Title,
                Description = auction.Description,
                CategoryId = auction.CategoryId,
                StartingPrice = auction.StartingPrice,
                MinBidIncrement = auction.MinBidIncrement,
                EndTime = auction.EndTime.ToLocalTime()
            };

            ViewBag.CurrentMainImage = auction.MainImage;
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AuctionItemVM model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var auction = await _auctionRepo.GetOneAsync(
                filter: a => a.Id == id && a.SellerId == userId,
                includes: [a => a.Bids]);

            if (auction is null)
                return NotFound();

            if (auction.Bids.Any())
            {
                TempData["Error"] = "عفواً، لا يمكن تعديل المزاد بعد بدء المزايدة عليه.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                await PopulateCategoriesDropdown();
                ViewBag.CurrentMainImage = auction.MainImage;
                return View(model);
            }

            // Update fields
            auction.Title = model.Title;
            auction.Description = model.Description;
            auction.CategoryId = model.CategoryId;
            auction.StartingPrice = model.StartingPrice;
            auction.CurrentPrice = model.StartingPrice;
            auction.MinBidIncrement = model.MinBidIncrement;
            auction.EndTime = model.EndTime.ToUniversalTime();

            // Update main image if new one uploaded
            if (model.MainImageFile is not null && model.MainImageFile.Length > 0)
            {
                string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "auctions");
                string mainFileName = Guid.NewGuid().ToString() + Path.GetExtension(model.MainImageFile.FileName);
                string mainFilePath = Path.Combine(uploadsFolder, mainFileName);
                using (var fileStream = new FileStream(mainFilePath, FileMode.Create))
                {
                    await model.MainImageFile.CopyToAsync(fileStream);
                }
                auction.MainImage = mainFileName;
            }

            _auctionRepo.Update(auction);
            await _auctionRepo.CommitAsync();

            TempData["Success"] = "تم تحديث بيانات المزاد بنجاح!";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var auction = await _auctionRepo.GetOneAsync(
                filter: a => a.Id == id && a.SellerId == userId,
                includes: [
                    a => a.Category,
                    a => a.Images,
                    a => a.Bids,
                    a => a.Winner!,
                    a => a.Payment!
                ]);

            if (auction is null)
                return NotFound();

            return View(auction);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var auction = await _auctionRepo.GetOneAsync(
                filter: a => a.Id == id && a.SellerId == userId,
                includes: [a => a.Bids]);

            if (auction is null)
                return NotFound();

            if (auction.Bids.Any())
            {
                TempData["Error"] = "لا يمكنك حذف مزاد تم تقديم عروض عليه بالفعل.";
                return RedirectToAction(nameof(Index));
            }

            _auctionRepo.Delete(auction);
            await _auctionRepo.CommitAsync();

            TempData["Success"] = "تم حذف المزاد بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateCategoriesDropdown()
        {
            var categories = await _categoryRepo.GetAsync(filter: c => c.Status);
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
        }
    }
}
