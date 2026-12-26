using System.Data;
using System.Security.Claims;
using GroceryShopping.Data;
using GroceryShopping.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GroceryShopping.Pages;

[Authorize]
public class OrdersModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public OrdersModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public List<Order> Orders { get; private set; } = new();

    public bool CanCancel(Order order)
    {
        return string.Equals(order.Status, "Pending", StringComparison.OrdinalIgnoreCase)
            && (order.Payment == null
                || string.Equals(order.Payment.Status, "Pending", StringComparison.OrdinalIgnoreCase)
                || string.Equals(order.Payment.Status, "Failed", StringComparison.OrdinalIgnoreCase)
                || string.Equals(order.Payment.Status, "Expired", StringComparison.OrdinalIgnoreCase));
    }

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        Orders = await _context.Orders
            .AsNoTracking()
            .Include(order => order.OrderItems)
            .Include(order => order.Payment)
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.OrderDate)
            .ThenByDescending(order => order.Id)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostCancelAsync(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        // Serializable isolation prevents two simultaneous cancel requests
        // from restoring the same order's stock more than once.
        await using var transaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        var order = await _context.Orders
            .Include(item => item.OrderItems)
            .Include(item => item.Payment)
            .FirstOrDefaultAsync(item => item.Id == id && item.UserId == userId);

        if (order == null)
        {
            await transaction.RollbackAsync();
            return NotFound();
        }

        if (!CanCancel(order))
        {
            await transaction.RollbackAsync();
            TempData["OrderMessage"] = "This order can no longer be cancelled. Paid or confirmed orders cannot be cancelled here.";
            return RedirectToPage();
        }

        foreach (var orderItem in order.OrderItems)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(item => item.Id == orderItem.ProductId);

            if (product != null)
            {
                product.StockQuantity += orderItem.Quantity;
            }
        }

        order.Status = "Cancelled";
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["OrderMessage"] = $"Order #{order.Id} was cancelled successfully.";
        return RedirectToPage();
    }
}
