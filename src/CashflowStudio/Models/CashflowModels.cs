using System.ComponentModel;

namespace Bluent.CashflowStudio.Models;

public enum TransactionKind { Income, Expense, Transfer }
public enum AccountCategory { Checking, Savings, Cash, Investment, Credit }

public class AccountNode
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = string.Empty;
    public string Group { get; set; } = "Operating";
    public AccountCategory Category { get; set; } = AccountCategory.Checking;
    public decimal OpeningBalance { get; set; }
    public string MaskedAccountNumber { get; set; } = "4532-8810";
    public bool IsActive { get; set; } = true;
}

public class TransactionRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public DateTime Date { get; set; } = DateTime.Today;
    public TimeOnly Time { get; set; } = new(9, 30);
    public string Description { get; set; } = string.Empty;
    public string Counterparty { get; set; } = string.Empty;
    public TransactionKind Kind { get; set; } = TransactionKind.Expense;
    public string Category { get; set; } = "Operations";
    public string AccountId { get; set; } = "acc-checking";
    public decimal Amount { get; set; }
    public string ReferenceCode { get; set; } = "1024-8891";
    public bool IsRecurring { get; set; }
    public bool IsCleared { get; set; } = true;
    public string? ReceiptFileName { get; set; }
    public string Notes { get; set; } = string.Empty;

    public decimal SignedAmount => Kind switch
    {
        TransactionKind.Income => Amount,
        TransactionKind.Expense => -Amount,
        _ => 0m
    };
}

public class BudgetItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Group { get; set; } = "Fixed";
    public string Category { get; set; } = string.Empty;
    public decimal MonthlyLimit { get; set; }
    public int AlertThresholdPercent { get; set; } = 85;
}

public class SavingsGoal
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = string.Empty;
    public decimal TargetAmount { get; set; } = 10000m;
    public decimal CurrentAmount { get; set; }
    public DateTime TargetDate { get; set; } = DateTime.Today.AddMonths(9);
    public string FundingAccountId { get; set; } = "acc-savings";
    public int MonthlyAllocationPercent { get; set; } = 15;
}

public class RecurringBill
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = "Utilities";
    public decimal Amount { get; set; }
    public int DueDay { get; set; } = 15;
    public string AccountId { get; set; } = "acc-checking";
    public bool AutoPay { get; set; } = true;
    public bool PaidThisMonth { get; set; }
}

public class MoneyFlowNodeModel
{
    [Category("Identity")]
    [DisplayName("Node Name")]
    public string Name { get; set; } = string.Empty;

    [Category("Identity")]
    [DisplayName("Role")]
    public string Role { get; set; } = "Account";

    [Category("Allocation")]
    [DisplayName("Monthly Flow ($)")]
    public decimal MonthlyAmount { get; set; }

    [Category("Allocation")]
    [DisplayName("Share (%)")]
    public int AllocationPercent { get; set; }

    [Category("Appearance")]
    [DisplayName("Accent Color")]
    public string AccentColor { get; set; } = "#0F6CBD";

    [Category("Notes")]
    [DisplayName("Policy Note")]
    public string Notes { get; set; } = string.Empty;
}

public class ForecastParameters
{
    public double IncomeGrowthPercent { get; set; } = 8;
    public double DiscretionaryCutPercent { get; set; } = 10;
    public double MonthlySavingsBoost { get; set; } = 400;
    public double AnnualYieldPercent { get; set; } = 4.5;
    public bool IncludeSeasonalBuffer { get; set; } = true;
    public int HorizonMonths { get; set; } = 12;
}

public class CashflowWorkspaceData
{
    public List<AccountNode> Accounts { get; set; } = [];
    public List<TransactionRecord> Transactions { get; set; } = [];
    public List<BudgetItem> Budgets { get; set; } = [];
    public List<SavingsGoal> Goals { get; set; } = [];
    public List<RecurringBill> Bills { get; set; } = [];
    public List<MoneyFlowNodeModel> FlowNodes { get; set; } = [];
    public ForecastParameters Forecast { get; set; } = new();
}
