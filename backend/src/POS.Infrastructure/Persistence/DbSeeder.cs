using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence;

/// <summary>
/// Seeds initial branch, roles, and default admin user if the database is empty.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(PosDbContext context, IPasswordHasher passwordHasher)
    {
        await context.Database.MigrateAsync();

        if (!await context.Branches.AnyAsync())
        {
            context.Branches.Add(new Branch
            {
                Name = "Main Branch",
                Code = "MAIN",
                Address = "Head Office",
                IsActive = true
            });
            await context.SaveChangesAsync();
        }

        if (!await context.Roles.AnyAsync())
        {
            context.Roles.AddRange(
                new Role { Name = "SuperAdmin", Description = "Global access across all branches and roles" },
                new Role { Name = "Admin", Description = "Branch administrator" },
                new Role { Name = "Manager", Description = "Store operations and reporting" },
                new Role { Name = "Cashier", Description = "POS billing terminal and shift" }
            );
            await context.SaveChangesAsync();
        }
        else if (!await context.Roles.AnyAsync(r => r.Name == "SuperAdmin"))
        {
            context.Roles.Add(new Role
            {
                Name = "SuperAdmin",
                Description = "Global access across all branches and roles"
            });
            await context.SaveChangesAsync();
        }

        if (!await context.Users.AnyAsync())
        {
            var mainBranch = await context.Branches.FirstAsync();
            var adminRole = await context.Roles.FirstAsync(r => r.Name == "Admin");

            context.Users.Add(new User
            {
                FullName = "Branch Administrator",
                Username = "admin",
                Email = "admin@pos.local",
                PasswordHash = passwordHasher.Hash("Admin@123"),
                PinHash = passwordHasher.Hash("1234"),
                IsActive = true,
                RoleId = adminRole.Id,
                BranchId = mainBranch.Id
            });
            await context.SaveChangesAsync();
        }

        if (!await context.Users.AnyAsync(u => u.Role.Name == "SuperAdmin"))
        {
            var mainBranch = await context.Branches.FirstAsync();
            var superRole = await context.Roles.FirstAsync(r => r.Name == "SuperAdmin");

            context.Users.Add(new User
            {
                FullName = "Super Administrator",
                Username = "superadmin",
                Email = "superadmin@pos.local",
                PasswordHash = passwordHasher.Hash("SuperAdmin@123"),
                PinHash = passwordHasher.Hash("0000"),
                IsActive = true,
                RoleId = superRole.Id,
                BranchId = mainBranch.Id
            });
            await context.SaveChangesAsync();
        }

        if (!await context.Categories.AnyAsync())
        {
            context.Categories.AddRange(
                new Category { Name = "General", Description = "General retail items" },
                new Category { Name = "Beverages", Description = "Drinks, tea, coffee, juice" },
                new Category { Name = "Groceries", Description = "Daily essentials & food items" }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.Units.AnyAsync())
        {
            context.Units.AddRange(
                new Unit { Name = "Piece", ShortName = "pcs" },
                new Unit { Name = "Kilogram", ShortName = "kg" },
                new Unit { Name = "Liter", ShortName = "L" },
                new Unit { Name = "Box", ShortName = "box" }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.PromoCodes.AnyAsync())
        {
            context.PromoCodes.Add(new PromoCode
            {
                Code = "WELCOME10",
                DiscountPercent = 10,
                MaxDiscountAmount = 500,
                MinOrderAmount = 100,
                IsActive = true
            });
            await context.SaveChangesAsync();
        }

        // Backfill BranchStocks for existing products in Main Branch
        if (!await context.BranchStocks.AnyAsync() && await context.Products.AnyAsync())
        {
            var mainBranch = await context.Branches.FirstAsync();
            var existingProducts = await context.Products.Where(p => !p.IsDeleted).ToListAsync();
            foreach (var p in existingProducts)
            {
                context.BranchStocks.Add(new BranchStock
                {
                    BranchId = mainBranch.Id,
                    ProductId = p.Id,
                    StockQuantity = p.StockQuantity,
                    ReorderLevel = p.ReorderLevel
                });
            }
            await context.SaveChangesAsync();
        }
    }
}
