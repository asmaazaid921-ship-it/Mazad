using Mazad.Models;
using Mazad.Repositories;
using Mazad.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mazad.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = Constants.AdminRole)]
    public class CategoryController : Controller
    {
        private readonly IRepository<Category> _categoryRepo;
        private readonly IRepository<AuctionItem> _auctionRepo;

        public CategoryController(IRepository<Category> categoryRepo, IRepository<AuctionItem> auctionRepo)
        {
            _categoryRepo = categoryRepo;
            _auctionRepo = auctionRepo;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _categoryRepo.GetAsync();
            return View(categories);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Category { Status = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category model)
        {
            if (!ModelState.IsValid)
                return View(model);

            await _categoryRepo.CreateAsync(model);
            await _categoryRepo.CommitAsync();

            TempData["Success"] = "تمت إضافة التصنيف بنجاح!";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _categoryRepo.GetOneAsync(c => c.Id == id);
            if (category is null)
                return NotFound();

            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Category model)
        {
            if (!ModelState.IsValid)
                return View(model);

            _categoryRepo.Update(model);
            await _categoryRepo.CommitAsync();

            TempData["Success"] = "تم تحديث بيانات التصنيف بنجاح!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _categoryRepo.GetOneAsync(c => c.Id == id);
            if (category is null)
                return NotFound();

            var relatedAuctions = await _auctionRepo.GetAsync(a => a.CategoryId == id);
            if (relatedAuctions.Any())
            {
                TempData["Error"] = "لا يمكن حذف هذا التصنيف لأنه يحتوي على مزادات مرتبطة به بالفعل.";
                return RedirectToAction(nameof(Index));
            }

            _categoryRepo.Delete(category);
            await _categoryRepo.CommitAsync();

            TempData["Success"] = "تم حذف التصنيف بنجاح.";
            return RedirectToAction(nameof(Index));
        }
    }
}
