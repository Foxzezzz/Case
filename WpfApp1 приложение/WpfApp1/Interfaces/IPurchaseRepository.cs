using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BudgetPlanner.Core.Models;

namespace BudgetPlanner.Core.Interfaces
{
    public interface IPurchaseRepository
    {
        Task<List<Purchase>> GetAllAsync();
        Task<List<Purchase>> GetPlannedPurchasesAsync();
        Task<List<Purchase>> GetActualPurchasesAsync();
        Task<List<Purchase>> GetPurchasesByCategoryAndPeriodAsync(Category category, DateTime start, DateTime end);
        Task AddPurchaseAsync(Purchase purchase);
        Task UpdateStatusAsync(int id, Status newStatus);
        Task<BudgetLimit?> GetBudgetLimitAsync(Category category);
        Task SaveBudgetLimitAsync(BudgetLimit limit);
    }
}