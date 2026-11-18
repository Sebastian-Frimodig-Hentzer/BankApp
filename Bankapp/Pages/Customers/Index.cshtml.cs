using System.ComponentModel.DataAnnotations;
using Bankapp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bankapp.Pages.Customers;

[Authorize(Roles = "Cashier")]
public sealed class IndexModel(BankService bank) : PageModel
{
    [BindProperty(SupportsGet = true), StringLength(100)]
    public string? Name { get; set; }

    [BindProperty(SupportsGet = true), StringLength(100)]
    public string? City { get; set; }

    [BindProperty(SupportsGet = true), Range(1, int.MaxValue / 50)]
    public int PageNumber { get; set; } = 1;

    [BindProperty, Range(1, int.MaxValue, ErrorMessage = "Ange ett giltigt kundnummer.")]
    public int CustomerId { get; set; }

    public ResultPage<CustomerView> Results { get; private set; } = new([], false);

    public async Task OnGetAsync()
    {
        if (ModelState.IsValid)
            await LoadResultsAsync();
    }

    public async Task<IActionResult> OnPostLookupAsync()
    {
        if (ModelState.IsValid)
        {
            if (await bank.GetCustomerAsync(CustomerId) is not null)
                return RedirectToPage("Details", new { id = CustomerId });

            ModelState.AddModelError(nameof(CustomerId), "Det finns ingen kund med det kundnumret.");
        }

        await LoadResultsAsync();
        return Page();
    }

    private async Task LoadResultsAsync() =>
        Results = await bank.SearchAsync(Name?.Trim() ?? "", City?.Trim() ?? "", Math.Clamp(PageNumber, 1, int.MaxValue / 50));
}
