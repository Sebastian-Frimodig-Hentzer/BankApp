using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Bankapp.Data;
using Bankapp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bankapp.Pages.Accounts;

[Authorize(Roles = "Cashier")]
public sealed class DetailsModel(BankService bank) : PageModel
{
    [BindProperty, EnumDataType(typeof(TransactionKind))]
    public TransactionKind Kind { get; set; }

    [BindProperty, Required(ErrorMessage = "Ange ett belopp."), StringLength(20)]
    public string Amount { get; set; } = "";

    [BindProperty, Range(1, int.MaxValue, ErrorMessage = "Ange ett giltigt mottagarkonto.")]
    public int? TargetId { get; set; }

    [TempData]
    public string? Message { get; set; }

    public AccountView Account { get; private set; } = null!;
    public ResultPage<TransactionView> Transactions { get; private set; } = new([], false);

    public async Task<IActionResult> OnGetAsync(int id) => await LoadAsync(id) ? Page() : NotFound();

    public async Task<IActionResult> OnGetTransactionsAsync(int id, int? before)
    {
        if (!ModelState.IsValid || before is null or <= 0)
            return BadRequest();

        var transactions = await bank.GetTransactionsAsync(id, before);
        return new JsonResult(new
        {
            rows = transactions.Items.Select(t => new
            {
                date = t.Date.ToString("yyyy-MM-dd"),
                t.Type,
                t.Operation,
                amount = t.Amount.ToString("N2"),
                balance = t.Balance.ToString("N2")
            }),
            next = transactions.HasMore ? transactions.Items[^1].TransactionId : (int?)null
        });
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!decimal.TryParse(Amount?.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var amount))
            ModelState.AddModelError(nameof(Amount), "Ange ett belopp som ett tal.");

        if (ModelState.IsValid)
        {
            var error = await bank.MoveMoneyAsync(id, Kind, amount, TargetId);
            if (error is null)
            {
                Message = "Transaktionen sparades.";
                return RedirectToPage(new { id });
            }

            ModelState.AddModelError("", error);
        }

        return await LoadAsync(id) ? Page() : NotFound();
    }

    private async Task<bool> LoadAsync(int id)
    {
        var account = await bank.GetAccountAsync(id);
        if (account is null)
            return false;

        Account = account;
        Transactions = await bank.GetTransactionsAsync(id);
        return true;
    }
}
