using Mazad.Models;
using Mazad.Repositories;
using Mazad.Services;
using Mazad.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mazad.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = Constants.AdminRole)]
    public class AuctionController : Controller
    {
        private readonly IAuctionRepository _auctionRepo;
        private readonly IAuctionService _auctionService;

        public AuctionController(IAuctionRepository auctionRepo, IAuctionService auctionService)
        {
            _auctionRepo = auctionRepo;
            _auctionService = auctionService;
        }

        public async Task<IActionResult> Index()
        {
            var auctions = await _auctionRepo.GetAsync(
                includes: [a => a.Category, a => a.Seller, a => a.Winner!]);
            return View(auctions.OrderByDescending(a => a.StartTime));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CloseAuction(int id)
        {
            var auction = await _auctionRepo.GetOneAsync(a => a.Id == id);
            if (auction is null)
                return NotFound();

            auction.EndTime = DateTime.UtcNow;
            _auctionRepo.Update(auction);
            await _auctionRepo.CommitAsync();

            // Run expiry service logic to finalize winner immediately
            await _auctionService.CloseExpiredAuctionsAsync();

            TempData["Success"] = "تم إغلاق المزاد وتحديد الفائز بنجاح!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var auction = await _auctionRepo.GetOneAsync(
                filter: a => a.Id == id,
                includes: [a => a.Bids]);

            if (auction is null)
                return NotFound();

            _auctionRepo.Delete(auction);
            await _auctionRepo.CommitAsync();

            TempData["Success"] = "تم حذف المزاد بالكامل من قبل الإدارة.";
            return RedirectToAction(nameof(Index));
        }
    }
}
