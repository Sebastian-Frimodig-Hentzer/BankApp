using AutoMapper;
using Bankapp.Data;

namespace Bankapp.Services;

public sealed record CustomerView(
    int CustomerId, string? Givenname, string? Surname, string? Gender, string? Streetaddress,
    string? City, string? Zipcode, string? Country, string? CountryCode, DateTime? Birthday,
    string? NationalId, string? Telephonecountrycode, string? Telephonenumber, string? Emailaddress);

public sealed record AccountView(int AccountId, decimal Balance);
public sealed record TransactionView(int TransactionId, DateTime Date, string Type, string? Operation,
    decimal Amount, decimal Balance);
public sealed record StatisticsView(string? Country, int Customers, int Accounts, decimal Balance);
public sealed record CustomerDetails(CustomerView Customer, IReadOnlyList<AccountView> Accounts)
{
    public decimal TotalBalance => Accounts.Sum(a => a.Balance);
}
public sealed record ResultPage<T>(IReadOnlyList<T> Items, bool HasMore);

public sealed class BankMapping : Profile
{
    public BankMapping()
    {
        CreateMap<Customer, CustomerView>();
        CreateMap<Account, AccountView>();
        CreateMap<BankTransaction, TransactionView>();
        CreateMap<CountryStatistics, StatisticsView>();
    }
}

public sealed class BankService(BankRepository repository, IMapper mapper)
{
    public async Task<IReadOnlyList<StatisticsView>> GetStatisticsAsync() =>
        mapper.Map<List<StatisticsView>>(await repository.GetStatisticsAsync());

    public async Task<CustomerDetails?> GetCustomerAsync(int id)
    {
        var customer = await repository.GetCustomerAsync(id);
        if (customer is null)
            return null;

        var accounts = await repository.GetCustomerAccountsAsync(id);
        return new CustomerDetails(mapper.Map<CustomerView>(customer), mapper.Map<List<AccountView>>(accounts));
    }

    public async Task<ResultPage<CustomerView>> SearchAsync(string name, string city, int page)
    {
        int size = BankRepository.CustomerPageSize;
        var customers = await repository.SearchAsync(name, city, (page - 1) * size);
        return new ResultPage<CustomerView>(mapper.Map<List<CustomerView>>(customers.Take(size)),
            customers.Count > size);
    }

    public async Task<AccountView?> GetAccountAsync(int id)
    {
        var account = await repository.GetAccountAsync(id);
        return account is null ? null : mapper.Map<AccountView>(account);
    }

    public async Task<ResultPage<TransactionView>> GetTransactionsAsync(int id, int? beforeId = null)
    {
        int size = BankRepository.TransactionPageSize;
        var transactions = await repository.GetTransactionsAsync(id, beforeId);
        return new ResultPage<TransactionView>(mapper.Map<List<TransactionView>>(transactions.Take(size)),
            transactions.Count > size);
    }

    public Task<string?> MoveMoneyAsync(int id, TransactionKind kind, decimal amount, int? targetId) =>
        repository.MoveMoneyAsync(id, kind, amount, targetId);
}
