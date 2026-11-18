namespace Bankapp.Data;

public sealed class Customer
{
    public int CustomerId { get; set; }
    public string? Gender { get; set; }
    public string? Givenname { get; set; }
    public string? Surname { get; set; }
    public string? Streetaddress { get; set; }
    public string? City { get; set; }
    public string? Zipcode { get; set; }
    public string? Country { get; set; }
    public string? CountryCode { get; set; }
    public DateTime? Birthday { get; set; }
    public string? NationalId { get; set; }
    public string? Telephonecountrycode { get; set; }
    public string? Telephonenumber { get; set; }
    public string? Emailaddress { get; set; }
}

public sealed class Account
{
    public int AccountId { get; set; }
    public decimal Balance { get; set; }
}

public sealed class Disposition
{
    public int DispositionId { get; set; }
    public int CustomerId { get; set; }
    public int AccountId { get; set; }
    public Customer Customer { get; set; } = null!;
    public Account Account { get; set; } = null!;
}

public sealed class BankTransaction
{
    public int TransactionId { get; set; }
    public int ReferenceId { get; set; }
    public int AccountId { get; set; }
    public DateTime Date { get; set; }
    public string Type { get; set; } = "";
    public string Operation { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal Balance { get; set; }
}
