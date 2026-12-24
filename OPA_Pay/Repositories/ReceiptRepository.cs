using Microsoft.EntityFrameworkCore;
using OPA_Pay.Data;
using OPA_Pay.Models;
using OPA_Pay.Repositories.Interfaces;

namespace OPA_Pay.Repositories.Implementations
{
    public class ReceiptRepository : IReceiptRepository
    {
        private readonly ApplicationDbContext _context;

        public ReceiptRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Receipt>> GetAllAsync()
        {
            return await _context.Receipts
                .Include(r => r.Transfer)
                .ToListAsync();
        }

        public async Task<Receipt?> GetByTransferIdAsync(int transferId)
        {
            return await _context.Receipts
                .FirstOrDefaultAsync(r => r.TransferId == transferId);
        }

        public async Task AddAsync(Receipt receipt)
        {
            await _context.Receipts.AddAsync(receipt);
        }

        public async Task SaveAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}