namespace BudgetPlanner.Core.Models
{
    public enum Category
    {
        Products,      
        Household,   
        Clothes,     
        Entertainment,
        Health,       
        Transport      
    }

    public enum RecordType
    {
        Planned,
        Actual
    }

    public enum Priority
    {
        Low,
        Medium,
        High
    }

    public enum Status
    {
        Planned,   
        Bought,   
        Deferred   
    }
}