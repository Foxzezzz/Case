using System;
using System.Collections.Generic;
using System.Linq;
using BudgetPlanner.Core.Models;

namespace BudgetPlanner.Core.Services
{
    public class BudgetCalculatorService
    {
        /// <summary>
        /// </summary>
        public decimal CalculateRemaining(decimal limit, IEnumerable<Purchase> actualExpenses)
        {
            if (actualExpenses == null) return limit;

            var spent = actualExpenses
                .Where(p => p.Type == RecordType.Actual || p.Status == Status.Bought)
                .Sum(p => p.Amount);

            return limit - spent;
        }

        /// <summary>
        /// </summary>
        public bool IsBudgetExceeded(decimal limit, IEnumerable<Purchase> actualExpenses)
        {
            return CalculateRemaining(limit, actualExpenses) < 0;
        }

        /// <summary>
        /// </summary>
        public bool IsApproachingLimit(decimal limit, IEnumerable<Purchase> actualExpenses, double thresholdPercent = 0.9)
        {
            var spent = actualExpenses.Sum(p => p.Amount);
            return spent >= (limit * (decimal)thresholdPercent) && spent <= limit;
        }

        /// <summary>
        /// </summary>
        public bool CanTransitionStatus(Status current, Status next)
        {
            if (current == Status.Bought)
                return false;

            if (current == Status.Deferred && next == Status.Planned)
                return true;

            if (current == Status.Planned && next == Status.Bought)
                return true;

            if (current == Status.Planned && next == Status.Deferred)
                return true;

            return false;
        }

        /// <summary>
        /// </summary>
        public bool ValidateDates(DateTime planDate, DateTime? executionDate)
        {
            if (!executionDate.HasValue) return true; 
            return executionDate.Value >= planDate.Date;
        }
    }
}