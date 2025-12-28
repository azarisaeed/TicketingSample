using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketingSample.Data;
using TicketingSample.Dtos;
using TicketingSample.Models;

namespace TicketingSample.Controllers;

[ApiController]
[Route("tickets")]
[Authorize]
public class TicketsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public TicketsController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    private Guid CurrentUserId
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Missing user id claim"));

    private bool IsAdmin => User.IsInRole(AppRoles.Admin);

    // POST /tickets (Employee only)
    [HttpPost]
    [Authorize(Roles = AppRoles.Employee)]
    public async Task<ActionResult<TicketDto>> Create([FromBody] CreateTicketRequest request)
    {
        var ticket = new Ticket
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Priority = request.Priority,
            Status = TicketStatus.Open,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedByUserId = CurrentUserId
        };

        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();

        // Load CreatedBy for the response
        var createdBy = await _db.Users.AsNoTracking()
            .Where(u => u.Id == ticket.CreatedByUserId)
            .Select(u => u.FullName)
            .SingleAsync();

        return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, new TicketDto
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            Status = ticket.Status.ToString(),
            Priority = ticket.Priority.ToString(),
            CreatedAtUtc = ticket.CreatedAt,
            UpdatedAtUtc = ticket.UpdatedAt,
            CreatedByUserId = ticket.CreatedByUserId,
            CreatedByFullName = createdBy,
            AssignedToUserId = null,
            AssignedToFullName = null
        });
    }

    // GET /tickets/my (Employee only)
    [HttpGet("my")]
    [Authorize(Roles = AppRoles.Employee)]
    public async Task<ActionResult<List<TicketDto>>> MyTickets()
    {
        var userId = CurrentUserId;

        var items = await _db.Tickets
            .AsNoTracking()
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser)
            .Where(t => t.CreatedByUserId == userId)
            .OrderByDescending(t => t.UpdatedAt)
            .Select(t => new TicketDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status.ToString(),
                Priority = t.Priority.ToString(),
                CreatedAtUtc = t.CreatedAt,
                UpdatedAtUtc = t.UpdatedAt,
                CreatedByUserId = t.CreatedByUserId,
                CreatedByFullName = t.CreatedByUser!.FullName,
                AssignedToUserId = t.AssignedToUserId,
                AssignedToFullName = t.AssignedToUser != null ? t.AssignedToUser.FullName : null
            })
            .ToListAsync();

        return Ok(items);
    }

    // GET /tickets (Admin only)
    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<List<TicketDto>>> AllTickets()
    {
        var items = await _db.Tickets
            .AsNoTracking()
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser)
            .OrderByDescending(t => t.UpdatedAt)
            .Select(t => new TicketDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status.ToString(),
                Priority = t.Priority.ToString(),
                CreatedAtUtc = t.CreatedAt,
                UpdatedAtUtc = t.UpdatedAt,
                CreatedByUserId = t.CreatedByUserId,
                CreatedByFullName = t.CreatedByUser!.FullName,
                AssignedToUserId = t.AssignedToUserId,
                AssignedToFullName = t.AssignedToUser != null ? t.AssignedToUser.FullName : null
            })
            .ToListAsync();

        return Ok(items);
    }

    // PUT /tickets/{id} (Admin only) - update status and assignment
    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<TicketDto>> Update(Guid id, [FromBody] AdminUpdateTicketRequest request)
    {
        var ticket = await _db.Tickets
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser)
            .SingleOrDefaultAsync(t => t.Id == id);

        if (ticket is null)
            return NotFound(new { message = "Ticket not found" });

        if (request.Status is not null)
            ticket.Status = request.Status.Value;

        if (request.AssignedToUserId is not null)
        {
            if (request.AssignedToUserId == Guid.Empty)
            {
                ticket.AssignedToUserId = null;
            }
            else
            {
                var assignee = await _db.Users.SingleOrDefaultAsync(u => u.Id == request.AssignedToUserId);
                if (assignee is null)
                    return BadRequest(new { message = "AssignedToUserId does not exist" });

                if (!await _userManager.IsInRoleAsync(assignee, AppRoles.Admin))
                    return BadRequest(new { message = "AssignedToUserId must refer to an Admin user" });

                ticket.AssignedToUserId = assignee.Id;
            }
        }

        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        // Refresh nav props for response
        await _db.Entry(ticket).Reference(t => t.CreatedByUser).LoadAsync();
        await _db.Entry(ticket).Reference(t => t.AssignedToUser).LoadAsync();

        return Ok(new TicketDto
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            Status = ticket.Status.ToString(),
            Priority = ticket.Priority.ToString(),
            CreatedAtUtc = ticket.CreatedAt,
            UpdatedAtUtc = ticket.UpdatedAt,
            CreatedByUserId = ticket.CreatedByUserId,
            CreatedByFullName = ticket.CreatedByUser!.FullName,
            AssignedToUserId = ticket.AssignedToUserId,
            AssignedToFullName = ticket.AssignedToUser != null ? ticket.AssignedToUser.FullName : null
        });
    }

    // GET /tickets/stats (Admin only)
    [HttpGet("stats")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<List<TicketStatsDto>>> Stats()
    {
        var stats = await _db.Tickets
            .AsNoTracking()
            .GroupBy(t => t.Status)
            .Select(g => new TicketStatsDto { Status = g.Key.ToString(), Count = g.Count() })
            .ToListAsync();

        var all = Enum.GetValues<TicketStatus>()
            .Select(s => stats.SingleOrDefault(x => x.Status == s.ToString())
                ?? new TicketStatsDto { Status = s.ToString(), Count = 0 })
            .ToList();

        return Ok(all);
    }

    // BONUS: GET /tickets/{id} (creator or assigned admin; admins can always read)
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TicketDto>> GetById(Guid id)
    {
        var ticket = await _db.Tickets
            .AsNoTracking()
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedToUser)
            .SingleOrDefaultAsync(t => t.Id == id);

        if (ticket is null)
            return NotFound(new { message = "Ticket not found" });

        var userId = CurrentUserId;
        if (!IsAdmin && ticket.CreatedByUserId != userId && ticket.AssignedToUserId != userId)
            return Forbid();

        return Ok(new TicketDto
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            Status = ticket.Status.ToString(),
            Priority = ticket.Priority.ToString(),
            CreatedAtUtc = ticket.CreatedAt,
            UpdatedAtUtc = ticket.UpdatedAt,
            CreatedByUserId = ticket.CreatedByUserId,
            CreatedByFullName = ticket.CreatedByUser!.FullName,
            AssignedToUserId = ticket.AssignedToUserId,
            AssignedToFullName = ticket.AssignedToUser != null ? ticket.AssignedToUser.FullName : null
        });
    }

    // BONUS: DELETE /tickets/{id} (Admin only)
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var ticket = await _db.Tickets.SingleOrDefaultAsync(t => t.Id == id);
        if (ticket is null)
            return NotFound(new { message = "Ticket not found" });

        _db.Tickets.Remove(ticket);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
