using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Controllers;

public class OrdersController(LibraryContext context) : Controller
{
    public async Task<IActionResult> Index(int? customerId)
    {
        ViewBag.Customers = new SelectList(await context.Customer.OrderBy(c => c.Name).ToListAsync(), "CustomerID", "Name", customerId);
        var orders = context.Order.AsNoTracking().Include(o => o.Customer).Include(o => o.Book).AsQueryable();
        if (customerId.HasValue) orders = orders.Where(o => o.CustomerID == customerId);
        return View(await orders.OrderByDescending(o => o.OrderDate).ToListAsync());
    }
    public async Task<IActionResult> Details(int? id) { if (id == null) return NotFound(); var o = await context.Order.Include(o => o.Customer).Include(o => o.Book).FirstOrDefaultAsync(o => o.OrderID == id); return o == null ? NotFound() : View(o); }
    public async Task<IActionResult> Create() { await Populate(); return View(new Order { OrderDate = DateTime.Today }); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("CustomerID,BookID,OrderDate")] Order order)
    { if (ModelState.IsValid) { context.Add(order); await context.SaveChangesAsync(); return RedirectToAction(nameof(Index)); } await Populate(order.CustomerID, order.BookID); return View(order); }
    public async Task<IActionResult> Edit(int? id) { if (id == null) return NotFound(); var o = await context.Order.FindAsync(id); if (o == null) return NotFound(); await Populate(o.CustomerID, o.BookID); return View(o); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("OrderID,CustomerID,BookID,OrderDate")] Order posted)
    { if (id != posted.OrderID) return NotFound(); if (!ModelState.IsValid) { await Populate(posted.CustomerID, posted.BookID); return View(posted); } var o = await context.Order.FindAsync(id); if (o == null) return NotFound(); o.CustomerID = posted.CustomerID; o.BookID = posted.BookID; o.OrderDate = posted.OrderDate; await context.SaveChangesAsync(); return RedirectToAction(nameof(Index)); }
    public async Task<IActionResult> Delete(int? id) { if (id == null) return NotFound(); var o = await context.Order.Include(x => x.Customer).Include(x => x.Book).FirstOrDefaultAsync(x => x.OrderID == id); return o == null ? NotFound() : View(o); }
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id) { var o = await context.Order.FindAsync(id); if (o != null) { context.Order.Remove(o); await context.SaveChangesAsync(); } return RedirectToAction(nameof(Index)); }
    private async Task Populate(int? customer = null, int? book = null)
    { ViewData["CustomerID"] = new SelectList(await context.Customer.OrderBy(c => c.Name).ToListAsync(), "CustomerID", "Name", customer); ViewData["BookID"] = new SelectList(await context.Book.OrderBy(b => b.Title).ToListAsync(), "ID", "Title", book); }
}
