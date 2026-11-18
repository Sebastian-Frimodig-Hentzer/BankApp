using Bankapp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bankapp.Pages.Customers;

[Authorize(Roles = "Cashier")]
public sealed class DetailsModel(BankService bank) : PageModel
{
    public CustomerDetails Details { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var details = await bank.GetCustomerAsync(id);
        if (details is null)
            return NotFound();

        Details = details;
        return Page();
    }
}
