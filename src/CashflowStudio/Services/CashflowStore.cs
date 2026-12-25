using System.Globalization;
using System.Text;
using System.Text.Json;
using Bluent.CashflowStudio.Models;
using Microsoft.JSInterop;

namespace Bluent.CashflowStudio.Services;

public class CashflowStore
{
    private const string StorageKey = "bluent_cashflow_studio_v1";
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly IJSRuntime _js;
    private readonly Stack<string> _undoStack = new();
    private readonly Stack<string> _redoStack = new();

    public CashflowWorkspaceData Data { get; private set; } = CreateSeedData();
    public bool IsInitialized { get; private set; }
    public bool IsPrivacyMasked { get; private set; }
    public bool HasUnsavedChanges { get; private set; }
    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;

    public event Action? Changed;

    public CashflowStore(IJSRuntime js)
    {
        _js = js;
    }

    public async Task InitializeAsync()
    {
        if (IsInitialized) return;
        try
        {
            var saved = await _js.InvokeAsync<string?>("cashflowStorage.getItem", StorageKey);
            if (!string.IsNullOrWhiteSpace(saved))
            {
                var parsed = JsonSerializer.Deserialize<CashflowWorkspaceData>(saved, JsonOpts);
                if (parsed is not null && parsed.Accounts.Count > 0)
                    Data = parsed;
            }
        }
        catch { }
        finally
        {
            IsInitialized = true;
            Changed?.Invoke();
        }
    }

    public string FormatMoney(decimal amount, bool showSign = false)
    {
        if (IsPrivacyMasked) return "••••••";
        var prefix = showSign && amount > 0 ? "+" : "";
        return $"{prefix}{amount.ToString("C0", CultureInfo.GetCultureInfo("en-US"))}";
    }

    public void TogglePrivacyMask(bool masked)
    {
        IsPrivacyMasked = masked;
        Changed?.Invoke();
    }

    public decimal GetAccountBalance(string accountId)
    {
        var acc = Data.Accounts.FirstOrDefault(a => a.Id == accountId);
        if (acc is null) return 0m;
        var delta = Data.Transactions.Where(t => t.AccountId == accountId).Sum(t => t.SignedAmount);
        return acc.OpeningBalance + delta;
    }

    public decimal TotalCashPosition => Data.Accounts.Sum(a => GetAccountBalance(a.Id));

    public decimal CurrentMonthIncome => Data.Transactions
        .Where(t => t.Kind == TransactionKind.Income && t.Date.Year == DateTime.Today.Year && t.Date.Month == DateTime.Today.Month)
        .Sum(t => t.Amount);

    public decimal CurrentMonthExpense => Data.Transactions
        .Where(t => t.Kind == TransactionKind.Expense && t.Date.Year == DateTime.Today.Year && t.Date.Month == DateTime.Today.Month)
        .Sum(t => t.Amount);

    public decimal CurrentMonthNet => CurrentMonthIncome - CurrentMonthExpense;

    public double SavingsRatePercent => CurrentMonthIncome <= 0
        ? 0
        : Math.Round((double)((CurrentMonthIncome - CurrentMonthExpense) / CurrentMonthIncome) * 100.0, 1);

    public decimal AverageMonthlyBurn
    {
        get
        {
            var monthly = Data.Transactions
                .Where(t => t.Kind == TransactionKind.Expense)
                .GroupBy(t => (t.Date.Year, t.Date.Month))
                .Select(g => g.Sum(x => x.Amount))
                .ToList();
            return monthly.Count == 0 ? 3500m : monthly.Average();
        }
    }

    public double RunwayMonths => AverageMonthlyBurn <= 0
        ? 24.0
        : Math.Round((double)(TotalCashPosition / AverageMonthlyBurn), 1);

    public decimal GetCategorySpentThisMonth(string category) => Data.Transactions
        .Where(t => t.Kind == TransactionKind.Expense
                    && t.Category.Equals(category, StringComparison.OrdinalIgnoreCase)
                    && t.Date.Year == DateTime.Today.Year
                    && t.Date.Month == DateTime.Today.Month)
        .Sum(t => t.Amount);

    public double BudgetHealthScore
    {
        get
        {
            if (Data.Budgets.Count == 0) return 100;
            var totalLimit = Data.Budgets.Sum(b => b.MonthlyLimit);
            if (totalLimit <= 0) return 100;
            var totalSpent = Data.Budgets.Sum(b => GetCategorySpentThisMonth(b.Category));
            var ratio = (double)(totalSpent / totalLimit);
            return Math.Clamp(Math.Round((1.15 - ratio) * 100.0, 0), 10, 100);
        }
    }

    public IEnumerable<KeyValuePair<string, decimal>> GetMonthlySeries(TransactionKind kind, int months = 6)
    {
        var now = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        for (int i = months - 1; i >= 0; i--)
        {
            var m = now.AddMonths(-i);
            var label = m.ToString("MMM yyyy", CultureInfo.InvariantCulture);
            var sum = Data.Transactions
                .Where(t => t.Kind == kind && t.Date.Year == m.Year && t.Date.Month == m.Month)
                .Sum(t => t.Amount);
            yield return new KeyValuePair<string, decimal>(label, sum);
        }
    }

    public IEnumerable<KeyValuePair<string, decimal>> GetMonthlyNetSeries(int months = 6)
    {
        var now = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        for (int i = months - 1; i >= 0; i--)
        {
            var m = now.AddMonths(-i);
            var label = m.ToString("MMM yyyy", CultureInfo.InvariantCulture);
            var inc = Data.Transactions.Where(t => t.Kind == TransactionKind.Income && t.Date.Year == m.Year && t.Date.Month == m.Month).Sum(t => t.Amount);
            var exp = Data.Transactions.Where(t => t.Kind == TransactionKind.Expense && t.Date.Year == m.Year && t.Date.Month == m.Month).Sum(t => t.Amount);
            yield return new KeyValuePair<string, decimal>(label, inc - exp);
        }
    }

    public (List<KeyValuePair<string, decimal>> Baseline, List<KeyValuePair<string, decimal>> Simulated, double ProjectedRunway) ComputeForecast()
    {
        var p = Data.Forecast;
        var baseInc = Math.Max(CurrentMonthIncome, 8500m);
        var baseExp = Math.Max(AverageMonthlyBurn, 4800m);
        var baseBal = TotalCashPosition;
        var simBal = TotalCashPosition;

        var baseline = new List<KeyValuePair<string, decimal>>();
        var simulated = new List<KeyValuePair<string, decimal>>();
        var now = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        for (int m = 1; m <= p.HorizonMonths; m++)
        {
            var monthDate = now.AddMonths(m);
            var label = monthDate.ToString("MMM yy", CultureInfo.InvariantCulture);
            baseBal += (baseInc - baseExp);

            var growthFactor = (decimal)Math.Pow(1.0 + p.IncomeGrowthPercent / 100.0, m / 12.0);
            var simInc = baseInc * growthFactor;
            var simExp = baseExp * (decimal)(1.0 - (p.DiscretionaryCutPercent * 0.45) / 100.0);
            if (p.IncludeSeasonalBuffer && (monthDate.Month == 6 || monthDate.Month == 12))
                simExp += 950m;

            var monthlyYield = simBal * (decimal)(p.AnnualYieldPercent / 100.0 / 12.0);
            simBal += (simInc - simExp) + (decimal)p.MonthlySavingsBoost + monthlyYield;

            baseline.Add(new KeyValuePair<string, decimal>(label, Math.Round(baseBal, 0)));
            simulated.Add(new KeyValuePair<string, decimal>(label, Math.Round(simBal, 0)));
        }

        var simBurn = baseExp * (decimal)(1.0 - (p.DiscretionaryCutPercent * 0.45) / 100.0);
        var runway = simBurn <= 0 ? 36 : Math.Round((double)(simBal / simBurn), 1);
        return (baseline, simulated, Math.Clamp(runway, 1, 48));
    }

    private void PushUndoSnapshot()
    {
        _undoStack.Push(JsonSerializer.Serialize(Data, JsonOpts));
        _redoStack.Clear();
        HasUnsavedChanges = true;
    }

    public async Task SaveAsync()
    {
        var json = JsonSerializer.Serialize(Data, JsonOpts);
        await _js.InvokeVoidAsync("cashflowStorage.setItem", StorageKey, json);
        HasUnsavedChanges = false;
        Changed?.Invoke();
    }

    public async Task UpsertTransactionAsync(TransactionRecord record)
    {
        PushUndoSnapshot();
        var existing = Data.Transactions.FindIndex(t => t.Id == record.Id);
        if (existing >= 0) Data.Transactions[existing] = record;
        else Data.Transactions.Insert(0, record);
        await SaveAsync();
    }

    public async Task DeleteTransactionAsync(string id)
    {
        PushUndoSnapshot();
        Data.Transactions.RemoveAll(t => t.Id == id);
        await SaveAsync();
    }

    public async Task AddGoalAsync(SavingsGoal goal)
    {
        PushUndoSnapshot();
        Data.Goals.Add(goal);
        await SaveAsync();
    }

    public async Task ToggleBillPaidAsync(string id, bool paid)
    {
        PushUndoSnapshot();
        var bill = Data.Bills.FirstOrDefault(b => b.Id == id);
        if (bill is not null)
        {
            bill.PaidThisMonth = paid;
            await SaveAsync();
        }
    }

    public async Task UndoAsync()
    {
        if (!CanUndo) return;
        _redoStack.Push(JsonSerializer.Serialize(Data, JsonOpts));
        var prev = _undoStack.Pop();
        var parsed = JsonSerializer.Deserialize<CashflowWorkspaceData>(prev, JsonOpts);
        if (parsed is not null)
        {
            Data = parsed;
            await SaveAsync();
        }
    }

    public async Task RedoAsync()
    {
        if (!CanRedo) return;
        _undoStack.Push(JsonSerializer.Serialize(Data, JsonOpts));
        var next = _redoStack.Pop();
        var parsed = JsonSerializer.Deserialize<CashflowWorkspaceData>(next, JsonOpts);
        if (parsed is not null)
        {
            Data = parsed;
            await SaveAsync();
        }
    }

    public async Task ResetDemoDataAsync()
    {
        PushUndoSnapshot();
        Data = CreateSeedData();
        await SaveAsync();
    }

    public string ExportJson() => JsonSerializer.Serialize(Data, JsonOpts);

    public async Task<bool> ImportJsonAsync(string json)
    {
        try
        {
            var parsed = JsonSerializer.Deserialize<CashflowWorkspaceData>(json, JsonOpts);
            if (parsed is null || parsed.Accounts.Count == 0) return false;
            PushUndoSnapshot();
            Data = parsed;
            await SaveAsync();
            return true;
        }
        catch { return false; }
    }

    public string ExportTransactionsCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Date,Description,Counterparty,Kind,Category,AccountId,Amount,ReferenceCode,Cleared");
        foreach (var t in Data.Transactions.OrderByDescending(x => x.Date))
        {
            var desc = t.Description.Replace("\"", "\"\"");
            var cp = t.Counterparty.Replace("\"", "\"\"");
            sb.AppendLine($"{t.Date:yyyy-MM-dd},\"{desc}\",\"{cp}\",{t.Kind},{t.Category},{t.AccountId},{t.Amount.ToString(CultureInfo.InvariantCulture)},{t.ReferenceCode},{t.IsCleared}");
        }
        return sb.ToString();
    }

    public void NotifyChanged() => Changed?.Invoke();

    public static CashflowWorkspaceData CreateSeedData()
    {
        var today = DateTime.Today;
        var m0 = new DateTime(today.Year, today.Month, 1);
        var rng = new Random(42);

        var accounts = new List<AccountNode>
        {
            new() { Id = "acc-checking", Name = "Operating Checking", Group = "Operating", Category = AccountCategory.Checking, OpeningBalance = 18400m, MaskedAccountNumber = "4532-8810" },
            new() { Id = "acc-payroll", Name = "Payroll & Tax Reserve", Group = "Operating", Category = AccountCategory.Checking, OpeningBalance = 12200m, MaskedAccountNumber = "4532-9942" },
            new() { Id = "acc-savings", Name = "High-Yield Treasury", Group = "Reserves", Category = AccountCategory.Savings, OpeningBalance = 34500m, MaskedAccountNumber = "8890-3314" },
            new() { Id = "acc-invest", Name = "Index & Bond Portfolio", Group = "Investments", Category = AccountCategory.Investment, OpeningBalance = 26800m, MaskedAccountNumber = "9012-7740" },
            new() { Id = "acc-petty", Name = "Petty Cash Wallet", Group = "Operating", Category = AccountCategory.Cash, OpeningBalance = 1450m, MaskedAccountNumber = "0000-1001" }
        };

        var transactions = new List<TransactionRecord>();
        for (int offset = 5; offset >= 0; offset--)
        {
            var bm = m0.AddMonths(-offset);
            transactions.Add(new() { Id = $"inc-{offset}-1", Date = bm.AddDays(1), Time = new(9, 15), Description = "Enterprise Retainer Invoice", Counterparty = "Northwind Systems", Kind = TransactionKind.Income, Category = "Client Revenue", AccountId = "acc-checking", Amount = 7400m + (5 - offset) * 280m, ReferenceCode = $"10{bm:MM}-0101", IsRecurring = true, IsCleared = true });
            transactions.Add(new() { Id = $"inc-{offset}-2", Date = bm.AddDays(12), Time = new(14, 40), Description = "Product Subscription Payout", Counterparty = "Stripe Clearing", Kind = TransactionKind.Income, Category = "Subscriptions", AccountId = "acc-checking", Amount = 3200m + rng.Next(150, 750), ReferenceCode = $"20{bm:MM}-1204", IsRecurring = true, IsCleared = true });
            transactions.Add(new() { Id = $"exp-{offset}-1", Date = bm.AddDays(3), Time = new(10, 0), Description = "Studio Workspace Lease", Counterparty = "Harbor Plaza Properties", Kind = TransactionKind.Expense, Category = "Housing & Office", AccountId = "acc-checking", Amount = 2150m, ReferenceCode = $"30{bm:MM}-0309", IsRecurring = true, IsCleared = true });
            transactions.Add(new() { Id = $"exp-{offset}-2", Date = bm.AddDays(7), Time = new(11, 20), Description = "Azure & Cloud Hosting", Counterparty = "Microsoft Azure", Kind = TransactionKind.Expense, Category = "Cloud & Infra", AccountId = "acc-checking", Amount = 890m + rng.Next(40, 260), ReferenceCode = $"40{bm:MM}-0712", IsRecurring = true, IsCleared = true });
            transactions.Add(new() { Id = $"exp-{offset}-3", Date = bm.AddDays(14), Time = new(16, 10), Description = "Design & Dev Tooling Licenses", Counterparty = "JetBrains & GitHub", Kind = TransactionKind.Expense, Category = "Software SaaS", AccountId = "acc-checking", Amount = 540m + rng.Next(20, 140), ReferenceCode = $"50{bm:MM}-1418", IsRecurring = true, IsCleared = true });
            transactions.Add(new() { Id = $"exp-{offset}-4", Date = bm.AddDays(18), Time = new(13, 5), Description = "Campaign & Content Promotion", Counterparty = "LinkedIn Ads", Kind = TransactionKind.Expense, Category = "Marketing", AccountId = "acc-checking", Amount = 780m + rng.Next(50, 390), ReferenceCode = $"60{bm:MM}-1822", IsRecurring = false, IsCleared = offset > 0 });
            transactions.Add(new() { Id = $"exp-{offset}-5", Date = bm.AddDays(21), Time = new(18, 30), Description = "Team Offsite & Client Lunch", Counterparty = "Bistro 42", Kind = TransactionKind.Expense, Category = "Travel & Dining", AccountId = "acc-petty", Amount = 320m + rng.Next(40, 210), ReferenceCode = $"70{bm:MM}-2130", IsRecurring = false, IsCleared = true });
        }

        transactions.Add(new() { Id = "exp-cur-util", Date = today.AddDays(-2), Time = new(8, 45), Description = "Fiber Internet & Power", Counterparty = "Pacific Grid & Fiber", Kind = TransactionKind.Expense, Category = "Utilities", AccountId = "acc-checking", Amount = 265m, ReferenceCode = "8012-2601", IsRecurring = true, IsCleared = true });

        var budgets = new List<BudgetItem>
        {
            new() { Id = "b-1", Group = "Fixed Commitments", Category = "Housing & Office", MonthlyLimit = 2200m, AlertThresholdPercent = 90 },
            new() { Id = "b-2", Group = "Fixed Commitments", Category = "Utilities", MonthlyLimit = 350m, AlertThresholdPercent = 85 },
            new() { Id = "b-3", Group = "Operations & Tech", Category = "Cloud & Infra", MonthlyLimit = 1100m, AlertThresholdPercent = 80 },
            new() { Id = "b-4", Group = "Operations & Tech", Category = "Software SaaS", MonthlyLimit = 700m, AlertThresholdPercent = 85 },
            new() { Id = "b-5", Group = "Growth & Variable", Category = "Marketing", MonthlyLimit = 1000m, AlertThresholdPercent = 80 },
            new() { Id = "b-6", Group = "Growth & Variable", Category = "Travel & Dining", MonthlyLimit = 500m, AlertThresholdPercent = 80 }
        };

        var goals = new List<SavingsGoal>
        {
            new() { Id = "g-1", Name = "12-Month Operating Runway", TargetAmount = 60000m, CurrentAmount = 46700m, TargetDate = today.AddMonths(6), FundingAccountId = "acc-savings", MonthlyAllocationPercent = 20 },
            new() { Id = "g-2", Name = "Hardware & Lab Upgrade", TargetAmount = 12000m, CurrentAmount = 8400m, TargetDate = today.AddMonths(4), FundingAccountId = "acc-checking", MonthlyAllocationPercent = 10 },
            new() { Id = "g-3", Name = "Q2 Tax Provision", TargetAmount = 18000m, CurrentAmount = 12200m, TargetDate = today.AddMonths(3), FundingAccountId = "acc-payroll", MonthlyAllocationPercent = 15 }
        };

        var bills = new List<RecurringBill>
        {
            new() { Id = "rb-1", Title = "Studio Workspace Lease", Category = "Housing & Office", Amount = 2150m, DueDay = 3, AccountId = "acc-checking", AutoPay = true, PaidThisMonth = true },
            new() { Id = "rb-2", Title = "Microsoft Azure Subscription", Category = "Cloud & Infra", Amount = 980m, DueDay = 7, AccountId = "acc-checking", AutoPay = true, PaidThisMonth = true },
            new() { Id = "rb-3", Title = "GitHub Enterprise & JetBrains", Category = "Software SaaS", Amount = 590m, DueDay = 14, AccountId = "acc-checking", AutoPay = true, PaidThisMonth = true },
            new() { Id = "rb-4", Title = "Commercial Fiber & Power", Category = "Utilities", Amount = 265m, DueDay = 26, AccountId = "acc-checking", AutoPay = false, PaidThisMonth = false },
            new() { Id = "rb-5", Title = "Quarterly Accounting Retainer", Category = "Operations", Amount = 750m, DueDay = 28, AccountId = "acc-payroll", AutoPay = false, PaidThisMonth = false }
        };

        var flowNodes = new List<MoneyFlowNodeModel>
        {
            new() { Name = "Client & SaaS Revenue", Role = "Income Source", MonthlyAmount = 12400m, AllocationPercent = 100, AccentColor = "#107C41", Notes = "Primary monthly inflows from retainers and subscriptions." },
            new() { Name = "Operating Checking", Role = "Hub Account", MonthlyAmount = 12400m, AllocationPercent = 100, AccentColor = "#0F6CBD", Notes = "Central clearing hub for all incoming revenue." },
            new() { Name = "Fixed & Cloud Operations", Role = "Expense Pool", MonthlyAmount = 4850m, AllocationPercent = 39, AccentColor = "#C43E1C", Notes = "Lease, Azure hosting, SaaS, and utilities." },
            new() { Name = "Tax & Payroll Reserve", Role = "Reserve Account", MonthlyAmount = 2480m, AllocationPercent = 20, AccentColor = "#742774", Notes = "Ring-fenced reserve for quarterly taxes." },
            new() { Name = "High-Yield Treasury", Role = "Savings Goal", MonthlyAmount = 3100m, AllocationPercent = 25, AccentColor = "#0078D4", Notes = "Automated sweep toward 12-month runway." },
            new() { Name = "Index & Bond Portfolio", Role = "Investment", MonthlyAmount = 1970m, AllocationPercent = 16, AccentColor = "#5B5FC7", Notes = "Long-term surplus compounding." }
        };

        return new CashflowWorkspaceData
        {
            Accounts = accounts,
            Transactions = transactions.OrderByDescending(t => t.Date).ToList(),
            Budgets = budgets,
            Goals = goals,
            Bills = bills,
            FlowNodes = flowNodes
        };
    }
}
