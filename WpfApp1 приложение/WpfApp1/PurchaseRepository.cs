using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using BudgetPlanner.Core.Models;
using BudgetPlanner.Core.Interfaces;

namespace BudgetPlanner.Data
{
    public class PurchaseRepository : IPurchaseRepository
    {
        private readonly AppDbContext _context;

        public PurchaseRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Purchase>> GetAllAsync()
            => await _context.Purchases.ToListAsync();

        public async Task<List<Purchase>> GetPlannedPurchasesAsync()
            => await _context.Purchases.Where(p => p.Status == Status.Planned).ToListAsync();

        public async Task<List<Purchase>> GetActualPurchasesAsync()
            => await _context.Purchases.Where(p => p.Status == Status.Bought).ToListAsync();

        public async Task<List<Purchase>> GetPurchasesByCategoryAndPeriodAsync(Category category, DateTime start, DateTime end)
        {
            return await _context.Purchases
                .Where(p => p.Category == category &&
                            p.PlanDate >= start &&
                            p.PlanDate <= end)
                .ToListAsync();
        }

        public async Task AddPurchaseAsync(Purchase purchase)
        {
            _context.Purchases.Add(purchase);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateStatusAsync(int id, Status newStatus)
        {
            var purchase = await _context.Purchases.FindAsync(id);
            if (purchase != null)
            {
                purchase.Status = newStatus;
                if (newStatus == Status.Bought && !purchase.ExecutionDate.HasValue)
                {
                    purchase.ExecutionDate = DateTime.Now;
                }
                await _context.SaveChangesAsync();
            }
        }

        public async Task<BudgetLimit?> GetBudgetLimitAsync(Category category)
        {
            return await _context.BudgetLimits.FirstOrDefaultAsync(b => b.Category == category);
        }

        public async Task SaveBudgetLimitAsync(BudgetLimit limit)
        {
            var existing = await _context.BudgetLimits.FirstOrDefaultAsync(b => b.Category == limit.Category);
            if (existing != null)
            {
                existing.MonthlyLimit = limit.MonthlyLimit;
            }
            else
            {
                _context.BudgetLimits.Add(limit);
            }
            await _context.SaveChangesAsync();
        }
    }
}