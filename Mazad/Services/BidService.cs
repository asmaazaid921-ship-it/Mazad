using Mazad.Repositories;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace Mazad.Services
{
    public class BidService : IBidService
    {
        private readonly IAuctionRepository _auctionRepo;
        private readonly IRepository<Bid> _bidRepo;
        private readonly IRepository<Notification> _notificationRepo;
        private readonly IEmailSender _emailSender;

        public BidService(
            IAuctionRepository auctionRepo,
            IRepository<Bid> bidRepo,
            IRepository<Notification> notificationRepo,
            IEmailSender emailSender)
        {
            _auctionRepo = auctionRepo;
            _bidRepo = bidRepo;
            _notificationRepo = notificationRepo;
            _emailSender = emailSender;
        }

        public async Task<(bool Success, string Message)> PlaceBidAsync(int auctionItemId, string bidderId, decimal amount)
        {
            var auction = await _auctionRepo.GetOneAsync(
                filter: a => a.Id == auctionItemId,
                includes: [a => a.Bids, a => a.Seller]);

            if (auction is null)
                return (false, "المزاد المطلوب غير موجود.");

            if (auction.IsClosed || auction.EndTime <= DateTime.UtcNow)
                return (false, "عفواً، هذا المزاد مغلق أو انتهى وقته.");

            if (auction.SellerId == bidderId)
                return (false, "لا يمكنك تقديم عروض على مزاد خاص بك.");

            decimal requiredMinimum = auction.CurrentPrice == 0
                ? auction.StartingPrice
                : auction.CurrentPrice + auction.MinBidIncrement;

            if (amount < requiredMinimum)
                return (false, $"قيمة العرض غير مقبولة. الحد الأدنى للمزايدة القادمة هو {requiredMinimum:N2} ج.م.");

            // Highest existing bidder before this bid
            var previousTopBid = auction.Bids
                .OrderByDescending(b => b.Amount)
                .FirstOrDefault();

            // Create new bid
            var newBid = new Bid
            {
                AuctionItemId = auctionItemId,
                BidderId = bidderId,
                Amount = amount,
                BidTime = DateTime.UtcNow
            };

            await _bidRepo.CreateAsync(newBid);

            // Update current auction price
            auction.CurrentPrice = amount;
            _auctionRepo.Update(auction);

            await _bidRepo.CommitAsync();

            // Notify previously highest bidder that they were outbid
            if (previousTopBid is not null && previousTopBid.BidderId != bidderId)
            {
                await _notificationRepo.CreateAsync(new Notification
                {
                    UserId = previousTopBid.BidderId,
                    Message = $"⚠️ تم تجاوز عرضك في مزاد '{auction.Title}'. العرض الحالي الجديد: {amount:N2} ج.م.",
                    Link = $"/Buyer/Home/Details/{auctionItemId}",
                    CreatedAt = DateTime.UtcNow
                });
                await _notificationRepo.CommitAsync();

                if (previousTopBid.Bidder is not null && !string.IsNullOrEmpty(previousTopBid.Bidder.Email))
                {
                    var emailHtml = $@"
                        <div dir='rtl' style='font-family: Arial; line-height: 1.6;'>
                            <h3 style='color: #dc3545;'>تنبيه: تم تخطي عرضك!</h3>
                            <p>مرحباً {previousTopBid.Bidder.Name}،</p>
                            <p>قام مستخدم آخر بتقديم عرض أعلى في مزاد <strong>{auction.Title}</strong> بقيمة <strong>{amount:N2} ج.م</strong>.</p>
                            <p><a href='/Buyer/Home/Details/{auctionItemId}' style='background-color: #28a745; color: white; padding: 8px 16px; text-decoration: none; border-radius: 4px;'>زايد الآن لاستعادة تقدمك</a></p>
                        </div>";

                    await _emailSender.SendEmailAsync(
                        previousTopBid.Bidder.Email,
                        $"⚠️ تنبيه مزاد: شخص ما تفوق على عرضك في {auction.Title}",
                        emailHtml);
                }
            }

            return (true, "تم تسجيل عرضك بالمزاد بنجاح!");
        }
    }
}
