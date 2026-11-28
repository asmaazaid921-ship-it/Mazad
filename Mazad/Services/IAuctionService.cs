namespace Mazad.Services
{
    public interface IAuctionService
    {
        Task CloseExpiredAuctionsAsync();
    }
}
