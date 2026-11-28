using Mazad.Utilities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Mazad.Utilities.DBSeeding
{
    public class DbInitializer : IDbInitializer
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public DbInitializer(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task InitializeAsync()
        {
            try
            {
                if ((await _context.Database.GetPendingMigrationsAsync()).Any())
                {
                    await _context.Database.MigrateAsync();
                }
            }
            catch (Exception)
            {
                // Can happen before database is created or if migration not created yet
            }

            // Create Roles
            if (!await _roleManager.RoleExistsAsync(Constants.AdminRole))
            {
                await _roleManager.CreateAsync(new IdentityRole(Constants.AdminRole));
            }

            if (!await _roleManager.RoleExistsAsync(Constants.UserRole))
            {
                await _roleManager.CreateAsync(new IdentityRole(Constants.UserRole));
            }

            // Seed Admin User
            var adminEmail = "admin@mazad.com";
            var adminUser = await _userManager.FindByEmailAsync(adminEmail);
            if (adminUser is null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    Name = "Admin Mazad",
                    EmailConfirmed = true
                };

                var result = await _userManager.CreateAsync(adminUser, "Admin@123456");
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(adminUser, Constants.AdminRole);
                }
            }

            // Seed Sample Categories if empty
            if (!await _context.Categories.AnyAsync())
            {
                await _context.Categories.AddRangeAsync(
                    new Category { Name = "إلكترونيات وأجهزة", Description = "هواتف، لابتوبات، شاشات", Status = true },
                    new Category { Name = "سيارات ومركبات", Description = "سيارات، دراجات نارية، قطع غيار", Status = true },
                    new Category { Name = "ساعات ومجوهرات", Description = "ساعات فاخرة، إكسسوارات ومجوهرات", Status = true },
                    new Category { Name = "عقارات وأراضي", Description = "شقق، فلل، أراضي ومكاتب", Status = true },
                    new Category { Name = "أثاث وديكور", Description = "أثاث منزلي، تحف ومقتنيات نادرة", Status = true }
                );

                await _context.SaveChangesAsync();
            }
        }
    }
}
