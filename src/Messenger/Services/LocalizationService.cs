namespace Bluent.Messenger.Services;

public class LocalizationService
{
    public bool IsPersian { get; private set; }
    public string LanguageCode => IsPersian ? "fa" : "en";
    public string Direction => IsPersian ? "rtl" : "ltr";

    public event Action? Changed;

    private static readonly Dictionary<string, (string En, string Fa)> Strings = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AppName"] = ("Bluent Messenger", "پیام‌رسان بلونت"),
        ["AppBadge"] = ("v3 Showcase", "نمایش نسخه ۳"),
        ["Search.Placeholder"] = ("Search chats, people...", "جست‌وجو در گفتگوها و مخاطبین..."),
        ["Nav.Chats"] = ("Chats", "گفتگوها"),
        ["Nav.Rooms"] = ("Chat Rooms", "چت‌روم‌ها"),
        ["Nav.Contacts"] = ("Contacts", "مخاطبین"),
        ["Nav.Settings"] = ("Settings", "تنظیمات"),
        ["Filter.All"] = ("All", "همه"),
        ["Filter.Unread"] = ("Unread", "خوانده‌نشده"),
        ["Filter.Groups"] = ("Groups", "گروه‌ها"),
        ["Filter.Pinned"] = ("Pinned", "سنجاق‌شده"),
        ["Section.Pinned"] = ("Pinned", "سنجاق‌شده"),
        ["Section.Recent"] = ("Recent", "اخیر"),
        ["Status.Available"] = ("Available", "آنلاین"),
        ["Status.Busy"] = ("Busy", "مشغول"),
        ["Status.Away"] = ("Away", "دور از میز"),
        ["Status.Offline"] = ("Offline", "آفلاین"),
        ["Status.Typing"] = ("typing...", "در حال نوشتن..."),
        ["Action.NewChat"] = ("New chat", "گفتگوی جدید"),
        ["Action.Send"] = ("Send", "ارسال"),
        ["Action.Mute"] = ("Mute", "بی‌صدا"),
        ["Action.Unmute"] = ("Unmute", "باصدا"),
        ["Action.Pin"] = ("Pin chat", "سنجاق گفتگو"),
        ["Action.Unpin"] = ("Unpin chat", "برداشتن سنجاق"),
        ["Action.MarkRead"] = ("Mark as read", "علامت خوانده‌شدن"),
        ["Action.ClearChat"] = ("Clear demo messages", "پاک‌سازی پیام‌ها"),
        ["Action.Details"] = ("Chat details", "جزئیات گفتگو"),
        ["Action.StartChat"] = ("Message", "پیام"),
        ["Action.Attach"] = ("Attach sample file", "پیوست فایل نمونه"),
        ["Action.Save"] = ("Save", "ذخیره"),
        ["Action.Cancel"] = ("Cancel", "انصراف"),
        ["Action.Close"] = ("Close", "بستن"),
        ["Action.Dark"] = ("Dark", "تیره"),
        ["Action.Language"] = ("فارسی", "English"),
        ["Composer.Placeholder"] = ("Type a message...", "پیامی بنویسید..."),
        ["Composer.Hint"] = ("Press Enter to send · Shift+Enter for new line", "برای ارسال Enter و برای خط جدید Shift+Enter بزنید"),
        ["Details.Title"] = ("Details", "جزئیات"),
        ["Details.Overview"] = ("Overview", "اطلاعات"),
        ["Details.Files"] = ("Shared files", "فایل‌ها"),
        ["Details.Members"] = ("Members", "اعضا"),
        ["Details.Notifications"] = ("Notifications", "اعلان‌ها"),
        ["Details.PinnedMsgs"] = ("Pinned messages", "پیام‌های سنجاق‌شده"),
        ["Details.NoPinned"] = ("No pinned messages in this conversation.", "پیام سنجاق‌شده‌ای در این گفتگو وجود ندارد."),
        ["Details.NoFiles"] = ("No shared files yet.", "فایلی به اشتراک گذاشته نشده است."),
        ["Empty.NoMatches"] = ("No conversations match your filter.", "گفتگویی با این فیلتر پیدا نشد."),
        ["Empty.ResetFilter"] = ("Clear filters", "پاک کردن فیلتر"),
        ["Empty.SelectChat"] = ("Select a conversation to preview Bluent v3 components.", "یک گفتگو را برای مشاهده کامپوننت‌های Bluent v3 انتخاب کنید."),
        ["Header.DemoNote"] = ("Frontend-only showcase with dummy data", "نمونه فرانت‌اند با داده‌های ساختگی"),
        ["Header.ThemeColor"] = ("Theme color", "رنگ تم"),
        ["Header.Call"] = ("Voice call", "تماس صوتی"),
        ["Header.Video"] = ("Video call", "تماس تصویری"),
        ["Settings.Title"] = ("Appearance & Preferences", "ظاهر و تنظیمات"),
        ["Settings.Subtitle"] = ("Preview Bluent v3 tokens, density, themes, and RTL direction live across the messenger.", "پیش‌نمایش زنده توکن‌ها، چیدمان، تم‌ها و جهت راست‌به‌چپ Bluent v3 در محیط پیام‌رسان."),
        ["Settings.Appearance"] = ("Appearance", "ظاهر"),
        ["Settings.ThemeMode"] = ("Dark mode", "حالت تیره"),
        ["Settings.BrandAccent"] = ("Brand accent", "رنگ برند"),
        ["Settings.Direction"] = ("Language & direction", "زبان و جهت"),
        ["Settings.ReadReceipts"] = ("Read receipts", "تیک خوانده‌شدن"),
        ["Settings.TypingIndicators"] = ("Typing indicators", "نمایش در حال نوشتن"),
        ["Settings.EnterToSend"] = ("Press Enter to send", "ارسال با کلید Enter"),
        ["Settings.CompactList"] = ("Compact chat list", "لیست فشرده گفتگوها"),
        ["Settings.MyStatus"] = ("My status", "وضعیت من"),
        ["Settings.StatusNote"] = ("Custom status message", "متن وضعیت دلخواه"),
        ["Settings.Profile"] = ("Profile", "پروفایل"),
        ["Settings.Privacy"] = ("Chat & privacy", "گفتگو و حریم خصوصی"),
        ["Settings.ComponentsTitle"] = ("Bluent v3 components showcased", "کامپوننت‌های استفاده‌شده در این نمایش"),
        ["Settings.ResetDemo"] = ("Reset dummy data", "بازنشانی داده‌های نمونه"),
        ["Contacts.Title"] = ("People & Directory", "مخاطبین و دایرکتوری"),
        ["Contacts.Subtitle"] = ("Click any contact to open a conversation or inspect their profile.", "روی هر مخاطب کلیک کنید تا گفتگو باز شود یا پروفایل او را ببینید."),
        ["Contacts.SearchPlaceholder"] = ("Search by name, role, or department...", "جست‌وجو بر اساس نام، نقش یا دپارتمان..."),
        ["Contacts.All"] = ("All", "همه"),
        ["NewChat.Title"] = ("Start a new conversation", "شروع گفتگوی جدید"),
        ["NewChat.Subtitle"] = ("Select a colleague from the dummy directory to start chatting.", "یکی از همکاران را از لیست نمونه انتخاب کنید."),
        ["Rooms.Title"] = ("Chat Rooms", "چت‌روم‌ها"),
        ["Rooms.SearchPlaceholder"] = ("Search rooms or topics...", "جست‌وجو در چت‌روم‌ها و موضوعات..."),
        ["Rooms.Joined"] = ("Joined rooms", "اتاق‌های عضو‌شده"),
        ["Rooms.Directory"] = ("Public directory", "اتاق‌های عمومی"),
        ["Rooms.Online"] = ("online", "آنلاین"),
        ["Rooms.Join"] = ("Join room", "ورود به اتاق"),
        ["Rooms.Leave"] = ("Leave", "خروج"),
        ["Rooms.Create"] = ("New room", "اتاق جدید"),
        ["Rooms.CreateTitle"] = ("Create a public chat room", "ساخت چت‌روم عمومی جدید"),
        ["Rooms.NameLabel"] = ("Room name", "نام اتاق"),
        ["Rooms.CategoryLabel"] = ("Category", "دسته‌بندی"),
        ["Rooms.TopicLabel"] = ("Topic", "موضوع گفتگو"),
        ["Rooms.LanguageLabel"] = ("Language tag", "برچسب زبان"),
        ["Rooms.Participants"] = ("In this room", "افراد داخل اتاق"),
        ["Rooms.Mod"] = ("Mod", "مدیر"),
        ["Rooms.PrivateMessage"] = ("Private message", "پیام خصوصی"),
        ["Rooms.JoinPrompt"] = ("You're previewing this room. Join to send messages and react.", "در حال پیش‌نمایش این اتاق هستید. برای ارسال پیام و واکنش وارد اتاق شوید."),
        ["Rooms.NoMatches"] = ("No chat rooms match your search.", "چت‌رومی با این فیلتر پیدا نشد."),
        ["Rooms.Cat.All"] = ("All", "همه"),
        ["Rooms.Cat.Technology"] = ("Tech", "فناوری"),
        ["Rooms.Cat.Design"] = ("Design", "طراحی"),
        ["Rooms.Cat.PersianCafe"] = ("Persian Cafe", "کافه فارسی"),
        ["Rooms.Cat.Lounge"] = ("Lounge", "دورهمی"),
        ["Rooms.Cat.Gaming"] = ("Gaming", "گیمینگ"),
        ["Rooms.JoinedToast"] = ("Joined room!", "وارد اتاق شدید!"),
        ["Rooms.LeftToast"] = ("Left room.", "از اتاق خارج شدید."),
        ["Rooms.CreatedToast"] = ("Room created!", "اتاق جدید ساخته شد!"),
        ["Toast.DemoCall"] = ("This is a frontend-only UI showcase with no real calling backend.", "این یک نمونه رابط کاربری بدون بک‌اند تماس واقعی است."),
        ["Toast.Buzz"] = ("Buzz sent! (Classic messenger nod)", "باز (Buzz) فرستاده شد!"),
        ["Toast.Reset"] = ("Dummy conversations restored.", "گفتگوهای نمونه بازنشانی شدند."),
        ["Toast.Cleared"] = ("Messages cleared for this preview.", "پیام‌های این گفتگو پاک شدند."),
        ["Toast.Saved"] = ("Preferences saved locally.", "تنظیمات در مرورگر ذخیره شد.")
    };

    public void SetLanguage(bool persian)
    {
        if (IsPersian == persian) return;
        IsPersian = persian;
        Changed?.Invoke();
    }

    public string T(string key) => Strings.TryGetValue(key, out var pair) ? (IsPersian ? pair.Fa : pair.En) : key;
    public string Pick(string en, string fa) => IsPersian ? fa : en;
}
