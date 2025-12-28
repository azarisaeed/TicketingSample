using Microsoft.AspNetCore.Identity;

namespace TicketingSample.Models;

/// <summary>
/// ASP.NET Core Identity user (GUID key) with an extra FullName field.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;

    public ICollection<Ticket> CreatedTickets { get; set; } = new List<Ticket>();
    public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();
}

/// <summary>
/// Role names used throughout the API.
/// </summary>
public static class AppRoles
{
    public const string Employee = "Employee";
    public const string Admin = "Admin";
}
