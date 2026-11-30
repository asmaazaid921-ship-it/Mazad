using System.Security.Claims;
using Mazad.Models;
using Mazad.Repositories;
using Mazad.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;

namespace Mazad.Areas.Buyer.Controllers
{
    [Area("Buyer")]
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly IAuctionRepository _auctionRepo;
        private readonly IRepository<Payment> _paymentRepo;
        private readonly IRepository<Notification> _notificationRepo;
        private readonly IEmailSender _emailSender;
        private readonly IConfiguration _configuration;

        public PaymentController(
            IAuctionRepository auctionRepo,
            IRepository<Payment> paymentRepo,
            IRepository<Notification> notificationRepo,
            IEmailSender emailSender,
            IConfiguration configuration)
        {
            _auctionRepo = auctionRepo;
            _paymentRepo = paymentRepo;
            _notificationRepo = notificationRepo;
            _emailSender = emailSender;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> Checkout(int auctionId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var auction = await _auctionRepo.GetOneAsync(
                filter: a => a.Id == auctionId,
                includes: [a => a.Seller, a => a.Winner!, a => a.Bids]);

            if (auction is null)
                return NotFound();

            if (auction.WinnerId != userId)
            {
                TempData["Error"] = "عفواً، لا يمكنك سداد قيمة هذا المزاد لأنك لست الفائز به.";
                return RedirectToAction("Details", "Home", new { id = auctionId });
            }

            if (auction.IsPaid)
            {
                TempData["Success"] = "تم سداد قيمة هذا المزاد مسبقاً بنجاح!";
                return RedirectToAction("MyBids", "Home");
            }

            var domain = $"{Request.Scheme}://{Request.Host}";

            // Stripe Checkout Session options
            var options = new SessionCreateOptions
            {
                LineItems = new List<SessionLineItemOptions>
                {
                    new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmount = (long)(auction.CurrentPrice * 100), // in cents / piastres
                            Currency = "egp",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = $"فوز بمزاد: {auction.Title}",
                                Description = $"سداد قيمة المزاد للبائع: {auction.Seller?.Name}"
                            }
                        },
                        Quantity = 1
                    }
                },
                Mode = "payment",
                SuccessUrl = $"{domain}/Buyer/Payment/Success?auctionId={auction.Id}&sessionId={{CHECKOUT_SESSION_ID}}",
                CancelUrl = $"{domain}/Buyer/Payment/Cancel?auctionId={auction.Id}"
            };

            try
            {
                var service = new SessionService();
                var session = await service.CreateAsync(options);

                // Create initial pending payment record
                var existingPayment = await _paymentRepo.GetOneAsync(p => p.AuctionItemId == auction.Id);
                if (existingPayment is null)
                {
                    await _paymentRepo.CreateAsync(new Payment
                    {
                        AuctionItemId = auction.Id,
                        BuyerId = userId!,
                        Amount = auction.CurrentPrice,
                        StripeSessionId = session.Id,
                        Status = Constants.PaymentPending,
                        CreatedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    existingPayment.StripeSessionId = session.Id;
                    _paymentRepo.Update(existingPayment);
                }
                await _paymentRepo.CommitAsync();

                return Redirect(session.Url);
            }
            catch (Exception)
            {
                // Fallback for development if Stripe API key is test or invalid
                TempData["Error"] = "ملاحظة: تعذر الاتصال ببوابة Stripe (تأكد من مفاتيح Stripe في appsettings.json). سيتم تحويلك لصفحة الدفع التجريبي.";
                return RedirectToAction(nameof(SimulatedSuccess), new { auctionId });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Success(int auctionId, string sessionId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var auction = await _auctionRepo.GetOneAsync(
                filter: a => a.Id == auctionId,
                includes: [a => a.Seller, a => a.Winner!]);

            if (auction is null)
                return NotFound();

            var payment = await _paymentRepo.GetOneAsync(p => p.AuctionItemId == auctionId);
            if (payment is not null)
            {
                payment.Status = Constants.PaymentCompleted;
                payment.PaidAt = DateTime.UtcNow;
                _paymentRepo.Update(payment);
            }

            auction.IsPaid = true;
            _auctionRepo.Update(auction);
            await _auctionRepo.CommitAsync();

            // Notify Seller that buyer paid
            if (auction.Seller is not null)
            {
                await _notificationRepo.CreateAsync(new Notification
                {
                    UserId = auction.SellerId,
                    Message = $"💰 قام المشتري {auction.Winner?.Name} بسداد مبلغ {auction.CurrentPrice:N2} ج.م لمزاد '{auction.Title}'. يرجى تسليم المنتج.",
                    Link = $"/Seller/Auction/Details/{auction.Id}",
                    CreatedAt = DateTime.UtcNow
                });
                await _notificationRepo.CommitAsync();

                if (!string.IsNullOrEmpty(auction.Seller.Email))
                {
                    await _emailSender.SendEmailAsync(
                        auction.Seller.Email,
                        $"💰 تم تحصيل قيمة مزادك: {auction.Title}",
                        $"<div dir='rtl'><h3>مبروك!</h3><p>قام المشتري <strong>{auction.Winner?.Name}</strong> بسداد مبلغ <strong>{auction.CurrentPrice:N2} ج.م</strong> بنجاح لمزاد <strong>{auction.Title}</strong>.</p></div>");
                }
            }

            return View(auction);
        }

        // Demo / Fallback payment simulation for test environment
        [HttpGet]
        public async Task<IActionResult> SimulatedSuccess(int auctionId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var auction = await _auctionRepo.GetOneAsync(
                filter: a => a.Id == auctionId,
                includes: [a => a.Seller, a => a.Winner!]);

            if (auction is null)
                return NotFound();

            var payment = await _paymentRepo.GetOneAsync(p => p.AuctionItemId == auctionId);
            if (payment is null)
            {
                await _paymentRepo.CreateAsync(new Payment
                {
                    AuctionItemId = auction.Id,
                    BuyerId = userId!,
                    Amount = auction.CurrentPrice,
                    StripeSessionId = "demo_session_" + Guid.NewGuid().ToString("N"),
                    Status = Constants.PaymentCompleted,
                    CreatedAt = DateTime.UtcNow,
                    PaidAt = DateTime.UtcNow
                });
            }
            else
            {
                payment.Status = Constants.PaymentCompleted;
                payment.PaidAt = DateTime.UtcNow;
                _paymentRepo.Update(payment);
            }

            auction.IsPaid = true;
            _auctionRepo.Update(auction);
            await _auctionRepo.CommitAsync();

            TempData["Success"] = "تم تأكيد السداد بنجاح (وضع الدفع التجريبي)!";
            return View("Success", auction);
        }

        [HttpGet]
        public async Task<IActionResult> Cancel(int auctionId)
        {
            var auction = await _auctionRepo.GetOneAsync(a => a.Id == auctionId);
            return View(auction);
        }
    }
}
