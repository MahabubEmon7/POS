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
                new Role { Name = "Admin", Description = "Full system access" },
                new Role { Name = "Manager", Description = "Store operations and reporting" },
                new Role { Name = "Cashier", Description = "POS billing terminal and shift" }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.Users.AnyAsync())
        {
            var mainBranch = await context.Branches.FirstAsync();
            var adminRole = await context.Roles.FirstAsync(r => r.Name == "Admin");

            context.Users.Add(new User
            {
                FullName = "System Administrator",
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
    }
}
