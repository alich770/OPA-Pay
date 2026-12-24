using System.ComponentModel.DataAnnotations;
using OPA_Pay.Models;

namespace OPA_Pay.ViewModels;

// The form never supplies the owner or EF navigation properties.
public sealed class BeneficiaryForm
{
    public int Id { get; set; }
    [Required] public string FullName { get; set; } = "";
    [Required] public string AccountNumber { get; set; } = "";
    public string? MobileNumber { get; set; }
    public string? BankName { get; set; }
    public string? Country { get; set; }

    public static BeneficiaryForm From(Beneficiary b) => new()
    {
        Id = b.Id,
        FullName = b.FullName,
        AccountNumber = b.AccountNumber,
        MobileNumber = b.MobileNumber,
        BankName = b.BankName,
        Country = b.Country
    };

    public void ApplyTo(Beneficiary b)
    {
        b.FullName = FullName.Trim();
        b.AccountNumber = AccountNumber.Trim();
        b.MobileNumber = MobileNumber?.Trim() ?? "";
        b.BankName = BankName?.Trim() ?? "";
        b.Country = Country?.Trim() ?? "";
    }
}
