using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using doremiredoWebApp.Models;
using doremiredoWebApp.Data;
using doremiredoWebApp.Models.ViewModels;

public class VendorsController : Controller
{
    private readonly DoremiredoDbContext _context;

    public VendorsController(DoremiredoDbContext context)
    {
        _context = context;
    }

    // GET: VENDORS with filtering
    public async Task<IActionResult> Index(bool? showActive, string searchTerm)
    {
        // Default to showing active vendors only
        bool showActiveOnly = showActive ?? true;

        // Start with base query
        var query = _context.Vendors.AsQueryable();

        // Filter by status
        if (showActiveOnly)
        {
            query = query.Where(v => v.IsActive);
        }
        else
        {
            query = query.Where(v => !v.IsActive);
        }

        // Apply search filter if provided
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            searchTerm = searchTerm.Trim().ToLower();
            query = query.Where(v =>
                v.Name.ToLower().Contains(searchTerm) ||
                (v.Description != null && v.Description.ToLower().Contains(searchTerm)) ||
                (v.Email != null && v.Email.ToLower().Contains(searchTerm)) ||
                (v.Phone != null && v.Phone.Contains(searchTerm)) ||
                (v.Address != null && v.Address.ToLower().Contains(searchTerm)) ||
                (v.ContactPerson != null && v.ContactPerson.ToLower().Contains(searchTerm))
            );
        }

        // Get vendors
        var vendors = await query.ToListAsync();

        // Get statistics
        var totalActive = await _context.Vendors.CountAsync(v => v.IsActive);
        var totalInactive = await _context.Vendors.CountAsync(v => !v.IsActive);
        var totalVendors = await _context.Vendors.CountAsync();

        var viewModel = new VendorsFilterViewModel
        {
            Vendors = vendors,
            ShowActiveOnly = showActiveOnly,
            SearchTerm = searchTerm ?? string.Empty,
            TotalActive = totalActive,
            TotalInactive = totalInactive,
            TotalVendors = totalVendors
        };

        return View(viewModel);
    }

    // GET: VENDORS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var vendor = await _context.Vendors
            .Include(v => v.Expenses)
            .FirstOrDefaultAsync(m => m.VendorId == id);
        if (vendor == null)
        {
            return NotFound();
        }

        return View(vendor);
    }

    // GET: VENDORS/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: VENDORS/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description,Email,Phone,Address,ContactPerson,IsActive")] Vendor vendor)
    {
        if (ModelState.IsValid)
        {
            _context.Add(vendor);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Vendor '{vendor.Name}' created successfully.";
            return RedirectToAction(nameof(Index));
        }
        return View(vendor);
    }

    // GET: VENDORS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var vendor = await _context.Vendors.FindAsync(id);
        if (vendor == null)
        {
            return NotFound();
        }
        return View(vendor);
    }

    // POST: VENDORS/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("VendorId,Name,Description,Email,Phone,Address,ContactPerson,IsActive")] Vendor vendor)
    {
        if (id != vendor.VendorId)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(vendor);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Vendor '{vendor.Name}' updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!VendorExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(vendor);
    }

    // GET: VENDORS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var vendor = await _context.Vendors
            .Include(v => v.Expenses)
            .FirstOrDefaultAsync(m => m.VendorId == id);
        if (vendor == null)
        {
            return NotFound();
        }

        // Check if vendor has expenses
        var hasExpenses = vendor.Expenses != null && vendor.Expenses.Any();
        ViewBag.HasExpenses = hasExpenses;

        return View(vendor);
    }

    // POST: VENDORS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vendor = await _context.Vendors
            .Include(v => v.Expenses)
            .FirstOrDefaultAsync(v => v.VendorId == id);

        if (vendor != null)
        {
            // Check if vendor has expenses
            if (vendor.Expenses != null && vendor.Expenses.Any())
            {
                TempData["ErrorMessage"] = $"Cannot delete vendor '{vendor.Name}' because they have associated expenses. Please deactivate the vendor instead.";
                return RedirectToAction(nameof(Index));
            }

            var vendorName = vendor.Name;
            _context.Vendors.Remove(vendor);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Vendor '{vendorName}' deleted successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = "Vendor not found.";
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: VENDORS/Deactivate/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        var vendor = await _context.Vendors.FindAsync(id);
        if (vendor == null)
        {
            return NotFound();
        }

        vendor.IsActive = false;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Vendor '{vendor.Name}' has been deactivated.";
        return RedirectToAction(nameof(Index));
    }

    // POST: VENDORS/Activate/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id)
    {
        var vendor = await _context.Vendors.FindAsync(id);
        if (vendor == null)
        {
            return NotFound();
        }

        vendor.IsActive = true;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Vendor '{vendor.Name}' has been activated.";
        return RedirectToAction(nameof(Index));
    }

    private bool VendorExists(int id)
    {
        return _context.Vendors.Any(e => e.VendorId == id);
    }
}