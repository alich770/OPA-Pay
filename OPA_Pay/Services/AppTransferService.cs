using Microsoft.EntityFrameworkCore;
using OPA_Pay.Data;
using OPA_Pay.Helpers;
using OPA_Pay.Models;
using OPA_Pay.Repositories.Interfaces;

namespace OPA_Pay.Services
{
    public class AppTransferService : ITransferService
    {
        private readonly ApplicationDbContext _context;
        private readonly ICommissionRepository _commissionRepo;
        private readonly ICurrencyConversionService _currencyService;

        public AppTransferService(
            ApplicationDbContext context,
            ICommissionRepository commissionRepo,
            ICurrencyConversionService currencyService)
        {
            _context = context;
            _commissionRepo = commissionRepo;
            _currencyService = currencyService;
        }

        public async Task<TransferResult> ExecuteTransferAsync(
            int accountId, int beneficiaryId, decimal amount, string userId)
        {
            var account = await _context.Accounts
                .Include(a => a.Currency)
                .FirstOrDefaultAsync(a => a.Id == accountId && a.UserId == userId);

            if (account == null)
                return Fail("Account not found.");

            var beneficiary = await _context.Beneficiaries
                .FirstOrDefaultAsync(b => b.Id == beneficiaryId && b.UserId == userId);

            if (beneficiary == null)
                return Fail("Beneficiary not found.");

            var fee = await CalculateFeeAsync(amount);
            var totalDebit = amount + fee;

            if (account.Balance < totalDebit)
                return Fail("Insufficient balance.");

            account.Balance -= totalDebit;

            var transfer = new Transfer
            {
                Reference = SerialNumberGenerator.TransferReference(),
                AccountId = accountId,
                BeneficiaryId = beneficiaryId,
                Amount = amount,
                Fee = fee,
                Status = "Completed",
                TransferMethod = "Beneficiary",
                CreatedAt = DateTime.Now
            };

            await _context.Transfers.AddAsync(transfer);
            await _context.SaveChangesAsync();

            var recipientAccount = await _context.Accounts
                .Include(a => a.Currency)
                .FirstOrDefaultAsync(a => a.AccountNumber == beneficiary.AccountNumber);

            if (recipientAccount != null && recipientAccount.Id != accountId)
            {
                var convertedAmount = await _currencyService.ConvertBetweenCurrenciesAsync(
                    amount, account.CurrencyId, recipientAccount.CurrencyId);

                recipientAccount.Balance += convertedAmount;
            }

            await AddTransactionAsync(accountId, transfer.Id, amount, "Transfer");
            await AddReceiptAsync(transfer.Id);
            await AddNotificationAsync(userId, "Transfer Completed",
                $"Your transfer of {amount:N2} to {beneficiary.FullName} was completed. Reference: {transfer.Reference}");

            await _context.SaveChangesAsync();

            return new TransferResult { Success = true, TransferId = transfer.Id };
        }

        public async Task<TransferResult> ExecuteMobileTransferAsync(
            int accountId, string recipientName, string mobileNumber, decimal amount, string userId)
        {
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == accountId && a.UserId == userId);

            if (account == null)
                return Fail("Account not found.");

            var fee = await CalculateFeeAsync(amount);
            var totalDebit = amount + fee;

            if (account.Balance < totalDebit)
                return Fail("Insufficient balance.");

            var beneficiary = new Beneficiary
            {
                FullName = recipientName,
                MobileNumber = mobileNumber,
                AccountNumber = mobileNumber,
                BankName = "Mobile Pickup",
                Country = "Local",
                UserId = userId
            };

            await _context.Beneficiaries.AddAsync(beneficiary);
            await _context.SaveChangesAsync();

            account.Balance -= totalDebit;

            var transfer = new Transfer
            {
                Reference = SerialNumberGenerator.TransferReference(),
                AccountId = accountId,
                BeneficiaryId = beneficiary.Id,
                Amount = amount,
                Fee = fee,
                Status = "Pending Pickup",
                TransferMethod = "Mobile",
                CreatedAt = DateTime.Now
            };

            await _context.Transfers.AddAsync(transfer);
            await _context.SaveChangesAsync();

            await AddTransactionAsync(accountId, transfer.Id, amount, "Mobile Transfer");
            await AddReceiptAsync(transfer.Id);
            await AddNotificationAsync(userId, "Mobile Transfer Initiated",
                $"Transfer of {amount:N2} to {recipientName} ({mobileNumber}) is ready for pickup. Reference: {transfer.Reference}");

            await _context.SaveChangesAsync();

            return new TransferResult { Success = true, TransferId = transfer.Id };
        }

        private async Task<decimal> CalculateFeeAsync(decimal amount)
        {
            var commission = await _commissionRepo.GetActiveAsync();
            if (commission == null)
                return 0;

            return Math.Round((amount * commission.Percentage / 100) + commission.FixedAmount, 2);
        }

        private async Task AddTransactionAsync(int accountId, int transferId, decimal amount, string type)
        {
            await _context.Transactions.AddAsync(new Transaction
            {
                AccountId = accountId,
                TransferId = transferId,
                Amount = amount,
                Type = type,
                CreatedAt = DateTime.Now
            });
        }

        private async Task AddReceiptAsync(int transferId)
        {
            await _context.Receipts.AddAsync(new Receipt
            {
                TransferId = transferId,
                ReceiptNumber = SerialNumberGenerator.ReceiptNumber(),
                CreatedAt = DateTime.Now
            });
        }

        private async Task AddNotificationAsync(string userId, string title, string message)
        {
            await _context.Notifications.AddAsync(new Notification
            {
                UserId = userId,
                Title = title,
                Message = message,
                IsRead = false,
                CreatedAt = DateTime.Now
            });
        }

        private static TransferResult Fail(string message)
            => new() { Success = false, ErrorMessage = message };
    }
}
