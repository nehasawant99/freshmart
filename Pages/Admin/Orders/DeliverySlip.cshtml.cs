using GroceryShopping.Data;
using GroceryShopping.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GroceryShopping.Pages.Admin.Orders;

[Authorize(Roles = "Admin")]
public class DeliverySlipModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public DeliverySlipModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public Order? Order { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Order = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id);

        return Order == null ? NotFound() : Page();
    }
}
