using System.Security.Claims;
using GroceryShopping.Data;
using GroceryShopping.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GroceryShopping.Pages;

[Authorize]
public class OrderDetailsModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public OrderDetailsModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public Order? Order { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        // Ownership is enforced in the database query, not just in the UI.
        Order = await _context.Orders
            .AsNoTracking()
            .Include(order => order.OrderItems)
            .Include(order => order.Payment)
            .FirstOrDefaultAsync(order => order.Id == id && order.UserId == userId);

        if (Order == null)
        {
            return NotFound();
        }

        return Page();
    }
}
