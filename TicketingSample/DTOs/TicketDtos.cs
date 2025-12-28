using System.ComponentModel.DataAnnotations;
using TicketingSample.Models;

namespace TicketingSample.Dtos;

public class CreateTicketRequest
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
}

public class AdminUpdateTicketRequest
{
    public TicketStatus? Status { get; set; }
    public Guid? AssignedToUserId { get; set; }
}

public class TicketDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public Guid CreatedByUserId { get; set; }
    public string CreatedByFullName { get; set; } = string.Empty;

    public Guid? AssignedToUserId { get; set; }
    public string? AssignedToFullName { get; set; }
}

public class TicketStatsDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}
