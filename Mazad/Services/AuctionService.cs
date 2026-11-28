using Mazad.Repositories;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace Mazad.Services
{
    public class AuctionService : IAuctionService
    {
        private readonly IAuctionRepository _auctionRepo;
        private readonly IRepository<Notification> _notificationRepo;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<AuctionService> _logger;

        public AuctionService(
            IAuctionRepository auctionRepo,
            IRepository<Notification> notificationRepo,
            IEmailSender emailSender,
            ILogger<AuctionService> logger)
        {
            _auctionRepo = auctionRepo;
            _notificationRepo = notificationRepo;
            _emailSender = emailSender;
            _logger = logger;
        }

        public async Task CloseExpiredAuctionsAsync()
        {
            var expiredAuctions = await _auctionRepo.GetExpiredUnclosedAsync();

            foreach (var auction in expiredAuctions)
            {
                auction.IsClosed = true;

                var highestBid = auction.Bids.OrderByDescending(b => b.Amount).FirstOrDefault();

                if (highestBid is not null && highestBid.Bidder is not null)
                {
                    auction.WinnerId = highestBid.BidderId;

                    // Notification for Winner
                    await _notificationRepo.CreateAsync(new Notification
                    {
                        UserId = highestBid.BidderId,
                        Message = $"🎉 مبروك! لقد فزت بمزاد '{auction.Title}' بمبلغ {highestBid.Amount:N2} ج.م. اضغط لإتمام عملية الدفع.",
                        Link = $"/Buyer/Payment/Checkout?auctionId={auction.Id}",
                        CreatedAt = DateTime.UtcNow
                    });

                    // Email to Winner
                    if (!string.IsNullOrEmpty(highestBid.Bidder.Email))
                    {
                        var emailBody = $@"
                            <div dir='rtl' style='font-family: Arial; line-height: 1.6;'>
                                <h2 style='color: #28a745;'>مبروك! لقد فزت بالمزاد</h2>
                                <p>مرحباً {highestBid.Bidder.Name}،</p>
                                <p>يسعدنا إبلاغك بأنك الفائز في مزاد <strong>{auction.Title}</strong> بأعلى سعر: <strong>{highestBid.Amount:N2} ج.م</strong>.</p>
                                <p>يرجى إتمام عملية الدفع لتأكيد حجز واستلام المنتج.</p>
                                <p><a href='/Buyer/Payment/Checkout?auctionId={auction.Id}' style='background-color: #007bff; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>إتمام الدفع الآن</a></p>
                            </div>";

                        await _emailSender.SendEmailAsync(
                            highestBid.Bidder.Email,
                            $"🏆 مبروك فوزك بمزاد: {auction.Title}",
                            emailBody);
                    }

                    // Notification for Seller
                    if (auction.Seller is not null)
                    {
                        await _notificationRepo.CreateAsync(new Notification
                        {
                            UserId = auction.SellerId,
                            Message = $"🔔 انتهى مزادك '{auction.Title}' بنجاح! الفائز هو {highestBid.Bidder.Name} بمبلغ {highestBid.Amount:N2} ج.م.",
                            Link = $"/Seller/Auction/Details/{auction.Id}",
                            CreatedAt = DateTime.UtcNow
                        });

                        if (!string.IsNullOrEmpty(auction.Seller.Email))
                        {
                            var sellerEmailBody = $@"
                                <div dir='rtl' style='font-family: Arial; line-height: 1.6;'>
                                    <h2>انتهى مزادك بنجاح</h2>
                                    <p>مرحباً {auction.Seller.Name}،</p>
                                    <p>تم إغلاق المزاد الخاص بك <strong>{auction.Title}</strong>.</p>
                                    <p>أعلى عرض كان من: <strong>{highestBid.Bidder.Name}</strong> بقيمة: <strong>{highestBid.Amount:N2} ج.م</strong>.</p>
                                </div>";

                            await _emailSender.SendEmailAsync(
                                auction.Seller.Email,
                                $"انتهى مزادك: {auction.Title}",
                                sellerEmailBody);
                        }
                    }
                }
                else
                {
                    // No bids placed
                    if (auction.Seller is not null)
                    {
                        await _notificationRepo.CreateAsync(new Notification
                        {
                            UserId = auction.SellerId,
                            Message = $"ℹ️ انتهى وقت مزادك '{auction.Title}' دون تقديم أي عروض شراء.",
                            Link = $"/Seller/Auction/Details/{auction.Id}",
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                }

                _auctionRepo.Update(auction);
            }

            if (expiredAuctions.Any())
            {
                await _auctionRepo.CommitAsync();
                _logger.LogInformation("Successfully closed {Count} expired auctions.", expiredAuctions.Count());
            }
        }
    }
}
