using Mazad.Models;
using Mazad.Repositories;
using Mazad.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mazad.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = Constants.AdminRole)]
    public class HomeController : Controller
    {
        private readonly IRepository<AuctionItem> _auctionRepo;
        private readonly IRepository<Bid> _bidRepo;
        private readonly IRepository<Payment> _paymentRepo;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(
            IRepository<AuctionItem> auctionRepo,
            IRepository<Bid> bidRepo,
            IRepository<Payment> paymentRepo,
            UserManager<ApplicationUser> userManager)
        {
            _auctionRepo = auctionRepo;
            _bidRepo = bidRepo;
            _paymentRepo = paymentRepo;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var auctions = await _auctionRepo.GetAsync(includes: [a => a.Seller, a => a.Category]);
            var bids = await _bidRepo.GetAsync(includes: [b => b.Bidder]);
            var payments = await _paymentRepo.GetAsync();
            var totalUsers = await _userManager.Users.CountAsync();

            ViewBag.TotalAuctions = auctions.Count();
            ViewBag.LiveAuctions = auctions.Count(a => !a.IsClosed && a.EndTime > DateTime.UtcNow);
            ViewBag.ClosedAuctions = auctions.Count(a => a.IsClosed || a.EndTime <= DateTime.UtcNow);
            ViewBag.TotalBids = bids.Count();
            ViewBag.TotalPayments = payments.Where(p => p.Status == Constants.PaymentCompleted).Sum(p => p.Amount);
            ViewBag.TotalUsers = totalUsers;

            ViewBag.RecentAuctions = auctions.OrderByDescending(a => a.StartTime).Take(5).ToList();
            ViewBag.RecentBids = bids.OrderByDescending(b => b.BidTime).Take(5).ToList();

            return View();
        }
    }
}
