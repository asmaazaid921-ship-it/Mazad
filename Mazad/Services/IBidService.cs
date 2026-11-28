namespace Mazad.Services
{
    public interface IBidService
    {
        Task<(bool Success, string Message)> PlaceBidAsync(int auctionItemId, string bidderId, decimal amount);
    }
}
