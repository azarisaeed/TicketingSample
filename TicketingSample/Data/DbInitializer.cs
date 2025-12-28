using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TicketingSample.Models;

namespace TicketingSample.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        // If users already exist, assume the DB is already initialized.
        if (await userManager.Users.AnyAsync()) return;

        // Roles
        if (!await roleManager.RoleExistsAsync(AppRoles.Admin))
            await roleManager.CreateAsync(new IdentityRole<Guid>(AppRoles.Admin));
        if (!await roleManager.RoleExistsAsync(AppRoles.Employee))
            await roleManager.CreateAsync(new IdentityRole<Guid>(AppRoles.Employee));

        // Users
        var admin = new ApplicationUser
        {
            FullName = "System Administrator",
            Email = "admin@example.com",
            UserName = "admin@example.com",
            EmailConfirmed = true
        };
        var employee = new ApplicationUser
        {
            FullName = "Default Employee",
            Email = "employee@example.com",
            UserName = "employee@example.com",
            EmailConfirmed = true
        };

        var createAdmin = await userManager.CreateAsync(admin, "Admin123!");
        if (createAdmin.Succeeded)
            await userManager.AddToRoleAsync(admin, AppRoles.Admin);

        var createEmployee = await userManager.CreateAsync(employee, "Employee123!");
        if (createEmployee.Succeeded)
            await userManager.AddToRoleAsync(employee, AppRoles.Employee);

        // Optional sample tickets
        var t1 = new Ticket
        {
            Title = "Laptop VPN not connecting",
            Description = "VPN fails with error 809 when connecting from home Wi-Fi.",
            Priority = TicketPriority.High,
            Status = TicketStatus.Open,
            CreatedByUserId = employee.Id
        };

        var t2 = new Ticket
        {
            Title = "Need access to shared folder",
            Description = "Please grant access to \\fileserver\\finance\\reports.",
            Priority = TicketPriority.Medium,
            Status = TicketStatus.InProgress,
            CreatedByUserId = employee.Id,
            AssignedToUserId = admin.Id
        };

        db.Tickets.AddRange(t1, t2);
        await db.SaveChangesAsync();
    }
}
