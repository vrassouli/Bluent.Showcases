namespace Bluent.CashflowStudio.Services;

public class LocalizationService
{
    public bool IsPersian { get; private set; }
    public string LanguageCode => IsPersian ? "fa" : "en";
    public string Direction => IsPersian ? "rtl" : "ltr";

    public event Action? Changed;

    private static readonly Dictionary<string, (string En, string Fa)> Strings = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AppName"] = ("Bluent Cashflow Studio", "استودیو جریان نقدینگی بلونت"),
        ["AppTagline"] = ("Local-First Financial Command Center", "مرکز مدیریت مالی و جریان نقدینگی"),
        ["Nav.Overview"] = ("Overview", "داشبورد اجرایی"),
        ["Nav.Transactions"] = ("Transactions", "دفتر تراکنش‌ها"),
        ["Nav.Budgets"] = ("Budgets & Goals", "بودجه و اهداف"),
        ["Nav.MoneyFlow"] = ("Money Flow Map", "نقشه جریان پول"),
        ["Nav.Forecast"] = ("What-If Forecast", "شبیه‌ساز آینده"),
        ["Nav.Accounts"] = ("Accounts & Data", "حساب‌ها و داده‌ها"),
        ["Header.DarkTheme"] = ("Dark", "تیره"),
        ["Header.Language"] = ("فارسی", "English"),
        ["Header.PrivacyOn"] = ("Privacy Masked", "حالت محرمانه فعال"),
        ["Header.PrivacyOff"] = ("Privacy Mask", "پوشش مبالغ"),
        ["Header.ThemeColor"] = ("Brand Theme", "رنگ تم"),
        ["Overview.Title"] = ("Executive Cashflow Overview", "نمای کلی جریان نقدینگی"),
        ["Overview.Subtitle"] = ("Real-time local snapshot across all accounts, budgets, and 6-month cash movement.", "نمای لحظه‌ای از موجودی حساب‌ها، سلامت بودجه و روند ۶ ماهه نقدینگی (کاملاً محلی در مرورگر)."),
        ["KPI.NetWorth"] = ("Total Cash Position", "موجودی کل نقدینگی"),
        ["KPI.MonthlyNet"] = ("Monthly Net Cashflow", "جریان خالص این ماه"),
        ["KPI.SavingsRate"] = ("Savings Rate", "نرخ پس‌انداز"),
        ["KPI.Runway"] = ("Cash Runway", "دوام نقدینگی (ماه)"),
        ["Action.NewTx"] = ("Record Transaction", "ثبت تراکنش جدید"),
        ["Action.OpenForecast"] = ("Run What-If Scenario", "اجرای شبیه‌سازی آینده"),
        ["Action.OpenFlow"] = ("Inspect Money Flow", "مشاهده نقشه جریان پول"),
        ["Action.ExportJson"] = ("Export Backup (JSON)", "خروجی پشتیبان (JSON)"),
        ["Action.ExportCsv"] = ("Export CSV", "خروجی CSV"),
        ["Action.ResetDemo"] = ("Reset Demo Data", "بازنشانی داده نمونه"),
        ["Tx.Title"] = ("Transactions Ledger", "دفتر کل تراکنش‌ها"),
        ["Tx.Subtitle"] = ("Virtualized Fluent DataGrid with frozen columns, sorting, multi-criteria filtering, and Undo/Redo.", "جدول مجازی با ستون ثابت، مرتب‌سازی، فیلتر ترکیبی و قابلیت بازگشت/تکرار تغییرات."),
        ["Budgets.Title"] = ("Budgets, Goals & Bills", "بودجه‌بندی، اهداف و قبوض"),
        ["Budgets.Subtitle"] = ("Track monthly spending caps, build savings targets with Wizard, and monitor due dates on Calendar.", "پایش سقف هزینه‌ها، تعریف هدف با ویزارد گام‌به‌گام و تقویم سررسید قبوض."),
        ["Flow.Title"] = ("Money Flow Map", "نقشه بصری جریان پول"),
        ["Flow.Subtitle"] = ("Interactive Bluent.UI.Diagrams canvas paired with live PropertyEditor inspection.", "بوم تعاملی دیاگرام برای ترسیم مسیر درآمد به حساب‌ها و بودجه‌ها همراه با ویرایشگر زنده ویژگی‌ها."),
        ["Forecast.Title"] = ("What-If Forecast Lab", "آزمایشگاه پیش‌بینی سناریوها"),
        ["Forecast.Subtitle"] = ("Adjust growth, spending discipline, and yield parameters to project 12-month liquidity.", "تغییر پارامترهای رشد درآمد، کنترل هزینه و بازده برای شبیه‌سازی ۱۲ ماه آینده."),
        ["Accounts.Title"] = ("Accounts Hierarchy & Local Data", "ساختار حساب‌ها و مدیریت داده‌ها"),
        ["Accounts.Subtitle"] = ("Hierarchical account explorer, JSON/CSV import-export, and privacy lock.", "نمایش درختی حساب‌ها، پشتیبان‌گیری JSON/CSV و قفل محرمانگی محلی."),
        ["Common.Add"] = ("Add", "افزودن"),
        ["Common.Save"] = ("Save", "ذخیره"),
        ["Common.Cancel"] = ("Cancel", "انصراف"),
        ["Common.Delete"] = ("Delete", "حذف"),
        ["Common.Edit"] = ("Edit", "ویرایش"),
        ["Common.Apply"] = ("Apply", "اعمال"),
        ["Common.ClearFilters"] = ("Clear filters", "پاک کردن فیلترها"),
        ["Common.Months"] = ("months", "ماه"),
        ["Common.Income"] = ("Income", "درآمد"),
        ["Common.Expense"] = ("Expense", "هزینه"),
        ["Common.Transfer"] = ("Transfer", "انتقال"),
        ["Common.LocalOnlyNote"] = ("100% Frontend-Only · Saved in browser storage", "۱۰۰٪ کلاینت‌ساید · ذخیره در مرورگر شما"),
    };

    public void SetLanguage(bool persian)
    {
        if (IsPersian == persian) return;
        IsPersian = persian;
        Changed?.Invoke();
    }

    public string T(string key) => Strings.TryGetValue(key, out var pair) ? (IsPersian ? pair.Fa : pair.En) : key;
}
