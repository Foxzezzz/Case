using System;

namespace BudgetPlanner.Core.Models
{
    public class Purchase
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public Category Category { get; set; }
        public RecordType Type { get; set; }

        public decimal Amount { get; set; }

        public Priority Priority { get; set; }
        public Status Status { get; set; }

        public DateTime PlanDate { get; set; }

        public DateTime? ExecutionDate { get; set; }

        public string? Shop { get; set; }
        public int? Quantity { get; set; }
    }
}