using Bankapp.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bankapp.Pages;

public sealed class IndexModel(BankService bank) : PageModel
{
    public IReadOnlyList<StatisticsView> Countries { get; private set; } = [];

    public async Task OnGetAsync() => Countries = await bank.GetStatisticsAsync();
}
