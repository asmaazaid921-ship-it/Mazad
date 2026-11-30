using System.Diagnostics;
using System.Security.Claims;
using Mazad.Models;
using Mazad.Repositories;
using Mazad.Services;
using Mazad.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Mazad.Areas.Buyer.Controllers
{
    [Area("Buyer")]
    public class HomeController : Controller
    {
        private readonly IAuctionRepository _auctionRepo;
        private readonly IRepository<Category> _categoryRepo;
        private readonly IRepository<Notification> _notificationRepo;
        private readonly IBidService _bidService;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(
            IAuctionRepository auctionRepo,
            IRepository<Category> categoryRepo,
            IRepository<Notification> notificationRepo,
            IBidService bidService,
            UserManager<ApplicationUser> userManager)
        {
            _auctionRepo = auctionRepo;
            _categoryRepo = categoryRepo;
            _notificationRepo = notificationRepo;
            _bidService = bidService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(int? categoryId = null, string? search = null, string? sortBy = "ending_soon")
        {
            var auctions = await _auctionRepo.GetOpenAuctionsAsync(categoryId, search);
            var categories = await _categoryRepo.GetAsync(c => c.Status);

            // Sorting logic
            auctions = sortBy switch
            {
                "price_asc" => auctions.OrderBy(a => a.CurrentPrice),
                "price_desc" => auctions.OrderByDescending(a => a.CurrentPrice),
                "newest" => auctions.OrderByDescending(a => a.StartTime),
                _ => auctions.OrderBy(a => a.EndTime) // ending_soon is default
            };

            var viewModel = new HomeFilterVM
            {
                Auctions = auctions,
                Categories = categories,
                SelectedCategoryId = categoryId,
                SearchTerm = search,
                SortBy = sortBy
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Details(int id)
        {
            var auction = await _auctionRepo.GetOneAsync(
                filter: a => a.Id == id,
                includes: [
                    a => a.Category,
                    a => a.Seller,
                    a => a.Images,
                    a => a.Bids
                ]);

            if (auction is null)
                return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isClosed = auction.IsClosed || auction.EndTime <= DateTime.UtcNow;

            decimal minimumNextBid = auction.CurrentPrice == 0
                ? auction.StartingPrice
                : auction.CurrentPrice + auction.MinBidIncrement;

            bool canBid = true;
            string? cannotBidReason = null;

            if (isClosed)
            {
                canBid = false;
                cannotBidReason = "المزاد منتهي أو مغلق حالياً.";
            }
            else if (!User.Identity?.IsAuthenticated ?? true)
            {
                canBid = false;
                cannotBidReason = "يجب تسجيل الدخول لتتمكن من المزايدة.";
            }
            else if (auction.SellerId == currentUserId)
            {
                canBid = false;
                cannotBidReason = "لا يمكنك المزايدة على مزادك الخاص.";
            }

            var vm = new AuctionDetailsVM
            {
                Auction = auction,
                Bids = auction.Bids.OrderByDescending(b => b.Amount).ToList(),
                MinimumNextBid = minimumNextBid,
                CanBid = canBid,
                CannotBidReason = cannotBidReason,
                CurrentUserId = currentUserId,
                NewBid = new BidVM
                {
                    AuctionItemId = auction.Id,
                    Amount = minimumNextBid
                }
            };

            return View(vm);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceBid(BidVM model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            // Fallback if model binder didn't match properties
            if (model.AuctionItemId == 0 && int.TryParse(Request.Form["NewBid.AuctionItemId"], out int parsedId))
            {
                model.AuctionItemId = parsedId;
            }
            if (model.Amount == 0 && decimal.TryParse(Request.Form["NewBid.Amount"], out decimal parsedAmount))
            {
                model.Amount = parsedAmount;
            }

            if (!ModelState.IsValid || model.AuctionItemId == 0)
            {
                TempData["Error"] = "يرجى إدخال مبلغ صحيح للمزايدة.";
                if (model.AuctionItemId > 0)
                    return RedirectToAction(nameof(Details), new { id = model.AuctionItemId });
                return RedirectToAction(nameof(Index));
            }

            var (success, message) = await _bidService.PlaceBidAsync(model.AuctionItemId, userId, model.Amount);

            if (success)
            {
                TempData["Success"] = message;
            }
            else
            {
                TempData["Error"] = message;
            }

            return RedirectToAction(nameof(Details), new { id = model.AuctionItemId });
        }

        [Authorize]
        public async Task<IActionResult> MyBids()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var auctions = await _auctionRepo.GetBiddenByUserAsync(userId);
            ViewBag.CurrentUserId = userId;
            return View(auctions);
        }

        [Authorize]
        public async Task<IActionResult> Notifications()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var notifications = await _notificationRepo.GetAsync(
                filter: n => n.UserId == userId,
                tracked: true);

            var list = notifications.OrderByDescending(n => n.CreatedAt).ToList();

            // Mark unread as read
            foreach (var n in list.Where(n => !n.IsRead))
            {
                n.IsRead = true;
                _notificationRepo.Update(n);
            }
            await _notificationRepo.CommitAsync();

            return View(list);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
