namespace BudgetPlanner.Core.Models
{
    public class BudgetLimit
    {
        public int Id { get; set; }
        public Category Category { get; set; }
        public decimal MonthlyLimit { get; set; }
    }
}