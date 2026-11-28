using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Mazad.DataAccess
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<AuctionItem> AuctionItems { get; set; }
        public DbSet<AuctionItemImage> AuctionItemImages { get; set; }
        public DbSet<Bid> Bids { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ── Decimal precision ──────────────────────────────────
            builder.Entity<AuctionItem>()
                .Property(a => a.StartingPrice).HasPrecision(18, 2);

            builder.Entity<AuctionItem>()
                .Property(a => a.CurrentPrice).HasPrecision(18, 2);

            builder.Entity<AuctionItem>()
                .Property(a => a.MinBidIncrement).HasPrecision(18, 2);

            builder.Entity<Bid>()
                .Property(b => b.Amount).HasPrecision(18, 2);

            builder.Entity<Payment>()
                .Property(p => p.Amount).HasPrecision(18, 2);

            // ── Relationships ──────────────────────────────────────

            // AuctionItem → Seller (restrict delete, avoid multiple cascade paths)
            builder.Entity<AuctionItem>()
                .HasOne(a => a.Seller)
                .WithMany()
                .HasForeignKey(a => a.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            // AuctionItem → Winner (optional, restrict)
            builder.Entity<AuctionItem>()
                .HasOne(a => a.Winner)
                .WithMany()
                .HasForeignKey(a => a.WinnerId)
                .OnDelete(DeleteBehavior.Restrict);

            // AuctionItem ↔ Payment (one-to-one)
            builder.Entity<AuctionItem>()
                .HasOne(a => a.Payment)
                .WithOne(p => p.AuctionItem)
                .HasForeignKey<Payment>(p => p.AuctionItemId)
                .OnDelete(DeleteBehavior.Cascade);

            // Payment → Buyer (restrict)
            builder.Entity<Payment>()
                .HasOne(p => p.Buyer)
                .WithMany()
                .HasForeignKey(p => p.BuyerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Bid → Bidder (restrict)
            builder.Entity<Bid>()
                .HasOne(b => b.Bidder)
                .WithMany()
                .HasForeignKey(b => b.BidderId)
                .OnDelete(DeleteBehavior.Restrict);

            // Notification → User (cascade)
            builder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
