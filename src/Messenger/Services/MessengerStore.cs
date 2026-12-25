using Bluent.Messenger.Models;

namespace Bluent.Messenger.Services;

public class MessengerStore
{
    public event Action? Changed;

    public List<ContactModel> Contacts { get; private set; } = [];
    public List<ChatConversation> Conversations { get; private set; } = [];
    public string SelectedConversationId { get; private set; } = "team-design";

    // My local profile preferences (dummy state)
    public string MyNameEn { get; set; } = "Vahid Rassouli";
    public string MyNameFa { get; set; } = "وحید رسولی";
    public string MyHandle { get; set; } = "@vrassouli";
    public PresenceStatus MyStatus { get; set; } = PresenceStatus.Available;
    public string MyStatusNoteEn { get; set; } = "Polishing Bluent v3 showcases";
    public string MyStatusNoteFa { get; set; } = "در حال تکمیل نمونه‌های Bluent v3";
    public bool ReadReceipts { get; set; } = true;
    public bool TypingIndicators { get; set; } = true;
    public bool EnterToSend { get; set; } = true;
    public bool CompactChatList { get; set; }
    public bool ShowDetailsPane { get; set; } = true;

    public MessengerStore()
    {
        SeedDummyData();
    }

    public ChatConversation? SelectedConversation =>
        Conversations.FirstOrDefault(c => c.Id == SelectedConversationId) ?? Conversations.FirstOrDefault();

    public int TotalUnreadCount => Conversations.Sum(c => c.UnreadCount);

    public ContactModel? GetContact(string? id) =>
        string.IsNullOrEmpty(id) ? null : Contacts.FirstOrDefault(c => c.Id == id);

    public void SelectConversation(string id)
    {
        var conv = Conversations.FirstOrDefault(c => c.Id == id);
        if (conv is null) return;
        SelectedConversationId = id;
        conv.UnreadCount = 0;
        Changed?.Invoke();
    }

    public void NotifyChanged() => Changed?.Invoke();

    public void TogglePin(string conversationId)
    {
        var conv = Conversations.FirstOrDefault(c => c.Id == conversationId);
        if (conv is null) return;
        conv.IsPinned = !conv.IsPinned;
        Changed?.Invoke();
    }

    public void ToggleMute(string conversationId)
    {
        var conv = Conversations.FirstOrDefault(c => c.Id == conversationId);
        if (conv is null) return;
        conv.IsMuted = !conv.IsMuted;
        Changed?.Invoke();
    }

    public void ToggleMessagePin(string conversationId, string messageId)
    {
        var msg = Conversations.FirstOrDefault(c => c.Id == conversationId)?.Messages.FirstOrDefault(m => m.Id == messageId);
        if (msg is null) return;
        msg.IsPinned = !msg.IsPinned;
        Changed?.Invoke();
    }

    public void ToggleReaction(string conversationId, string messageId, string emoji)
    {
        var msg = Conversations.FirstOrDefault(c => c.Id == conversationId)?.Messages.FirstOrDefault(m => m.Id == messageId);
        if (msg is null) return;

        var existing = msg.Reactions.FirstOrDefault(r => r.Emoji == emoji);
        if (existing is null)
        {
            msg.Reactions.Add(new MessageReaction { Emoji = emoji, Count = 1, ReactedByMe = true });
        }
        else if (existing.ReactedByMe)
        {
            existing.ReactedByMe = false;
            existing.Count--;
            if (existing.Count <= 0) msg.Reactions.Remove(existing);
        }
        else
        {
            existing.ReactedByMe = true;
            existing.Count++;
        }

        Changed?.Invoke();
    }

    public void SendMessage(string conversationId, string text, bool isPersian, ChatAttachment? attachment = null)
    {
        var conv = Conversations.FirstOrDefault(c => c.Id == conversationId);
        if (conv is null || (string.IsNullOrWhiteSpace(text) && attachment is null)) return;

        var now = DateTime.Now.ToString("HH:mm");
        var message = new ChatMessage
        {
            SenderId = "me",
            SenderNameEn = MyNameEn,
            SenderNameFa = MyNameFa,
            TextEn = text.Trim(),
            TextFa = text.Trim(),
            Timestamp = now,
            DateGroupEn = "Today",
            DateGroupFa = "امروز",
            IsMine = true,
            IsRead = ReadReceipts,
            Kind = attachment is not null ? MessageKind.File : MessageKind.Text,
            Attachment = attachment
        };

        conv.Messages.Add(message);
        if (attachment is not null)
        {
            conv.SharedFiles.Insert(0, new SharedMediaItem
            {
                FileName = attachment.FileName,
                MetaEn = $"Shared by you · {attachment.SizeLabel}",
                MetaFa = $"ارسال‌شده توسط شما · {attachment.SizeLabel}",
                Kind = attachment.Kind
            });
        }

        Changed?.Invoke();
    }

    public void ClearMessages(string conversationId)
    {
        var conv = Conversations.FirstOrDefault(c => c.Id == conversationId);
        if (conv is null) return;
        conv.Messages.Clear();
        conv.Messages.Add(new ChatMessage
        {
            Kind = MessageKind.System,
            TextEn = "Conversation cleared in local preview.",
            TextFa = "پیام‌های این گفتگو در پیش‌نمایش محلی پاک شدند.",
            Timestamp = DateTime.Now.ToString("HH:mm"),
            DateGroupEn = "Today",
            DateGroupFa = "امروز"
        });
        Changed?.Invoke();
    }

    public void StartOrOpenDirectChat(string contactId)
    {
        var existing = Conversations.FirstOrDefault(c => c.Kind == ChatKind.Direct && c.ContactId == contactId);
        if (existing is not null)
        {
            SelectConversation(existing.Id);
            return;
        }

        var contact = GetContact(contactId);
        if (contact is null) return;

        var conv = new ChatConversation
        {
            Id = $"dm-{contact.Id}",
            Kind = ChatKind.Direct,
            ContactId = contact.Id,
            TitleEn = contact.NameEn,
            TitleFa = contact.NameFa,
            SubtitleEn = contact.RoleEn,
            SubtitleFa = contact.RoleFa,
            Presence = contact.Status,
            MemberCount = 2,
            MemberIds = ["me", contact.Id],
            Messages =
            [
                new ChatMessage
                {
                    Kind = MessageKind.System,
                    TextEn = $"You started a preview chat with {contact.NameEn}.",
                    TextFa = $"یک گفتگوی نمونه با {contact.NameFa} شروع شد.",
                    Timestamp = DateTime.Now.ToString("HH:mm"),
                    DateGroupEn = "Today",
                    DateGroupFa = "امروز"
                }
            ]
        };

        Conversations.Insert(0, conv);
        SelectedConversationId = conv.Id;
        Changed?.Invoke();
    }

    public void ResetDemo()
    {
        SeedDummyData();
        SelectedConversationId = "team-design";
        Changed?.Invoke();
    }

    private void SeedDummyData()
    {
        Contacts =
        [
            new("sara", "Sara Mohammadi", "سارا محمدی", "@sara.design", "Staff Product Designer", "طراح ارشد محصول", "Design Systems", "سیستم طراحی", "Tehran, IR", "تهران", "sara@bluent.dev", PresenceStatus.Available, "Reviewing Popover & Drawer tokens", "در حال بررسی توکن‌های Popover و Drawer", true),
            new("amir", "Amir Karimi", "امیر کریمی", "@amir.dev", "Principal Blazor Engineer", "مهندس ارشد Blazor", "Core UI", "هسته رابط کاربری", "Toronto, CA", "تورنتو", "amir@bluent.dev", PresenceStatus.Available, "Refactoring virtualized lists", "در حال بهینه‌سازی لیست‌های مجازی", true),
            new("niloufar", "Niloufar Ahmadi", "نیلوفر احمدی", "@nilou.qa", "Accessibility Lead", "راهبر دسترس‌پذیری", "Quality & A11y", "کیفیت و دسترس‌پذیری", "Berlin, DE", "برلین", "niloufar@bluent.dev", PresenceStatus.Busy, "Running RTL keyboard checks", "در حال اجرای تست‌های کیبورد RTL", true),
            new("daniel", "Daniel Brooks", "دنیل بروکس", "@dbrooks", "Developer Advocate", "نماینده توسعه‌دهندگان", "Community", "جامعه توسعه‌دهندگان", "Seattle, US", "سیاتل", "daniel@bluent.dev", PresenceStatus.Away, "Back in 20 minutes", "تا ۲۰ دقیقه دیگر برمی‌گردم"),
            new("parsa", "Parsa Rahimi", "پارسا رحیمی", "@parsa.ops", "Release Engineer", "مهندس انتشار", "Infrastructure", "زیرساخت", "Tehran, IR", "تهران", "parsa@bluent.dev", PresenceStatus.Available, "Watching GitHub Pages deploy", "در حال پایش دیپلوی گیت‌هاب پیجز"),
            new("maya", "Maya Chen", "مایا چن", "@maya.pm", "Product Manager", "مدیر محصول", "Product", "محصول", "Vancouver, CA", "ونکوور", "maya@bluent.dev", PresenceStatus.Offline, "Offline until Monday", "تا دوشنبه آفلاین هستم")
        ];

        Conversations =
        [
            new ChatConversation
            {
                Id = "team-design",
                Kind = ChatKind.Group,
                TitleEn = "Bluent v3 Design System",
                TitleFa = "سیستم طراحی Bluent v3",
                SubtitleEn = "4 members · 3 online",
                SubtitleFa = "۴ عضو · ۳ آنلاین",
                MemberCount = 4,
                IsPinned = true,
                Presence = PresenceStatus.Available,
                MemberIds = ["me", "sara", "amir", "niloufar"],
                SharedFiles =
                [
                    new() { FileName = "fluent2-token-map.fig", MetaEn = "Sara · 4.2 MB · Today", MetaFa = "سارا · ۴.۲ مگابایت · امروز", Kind = "FIG" },
                    new() { FileName = "rtl-spacing-audit.pdf", MetaEn = "Niloufar · 1.8 MB · Yesterday", MetaFa = "نیلوفر · ۱.۸ مگابایت · دیروز", Kind = "PDF" },
                    new() { FileName = "messenger-shell-spec.md", MetaEn = "Amir · 64 KB · Mon", MetaFa = "امیر · ۶۴ کیلوبایت · دوشنبه", Kind = "MD" }
                ],
                Messages =
                [
                    new ChatMessage
                    {
                        SenderId = "sara",
                        SenderNameEn = "Sara Mohammadi",
                        SenderNameFa = "سارا محمدی",
                        TextEn = "Morning team! I updated the surface hierarchy tokens so the chat list, canvas, and details pane separate cleanly without heavy borders.",
                        TextFa = "سلام تیم! توکن‌های سطح و سایه را به‌روز کردم تا لیست گفتگوها، صفحه چت و پنل جزئیات بدون حاشیه‌های سنگین از هم جدا شوند.",
                        Timestamp = "09:42",
                        DateGroupEn = "Yesterday",
                        DateGroupFa = "دیروز",
                        Reactions = [new() { Emoji = "👍", Count = 3, ReactedByMe = true }]
                    },
                    new ChatMessage
                    {
                        SenderId = "niloufar",
                        SenderNameEn = "Niloufar Ahmadi",
                        SenderNameFa = "نیلوفر احمدی",
                        TextEn = "Checked both Light and Dark themes in RTL — logical inline borders and TabList focus rings look super crisp.",
                        TextFa = "هر دو تم روشن و تیره را در حالت RTL بررسی کردم — حاشیه‌های منطقی و حلقه فوکوس TabList خیلی تمیز است.",
                        Timestamp = "10:15",
                        DateGroupEn = "Yesterday",
                        DateGroupFa = "دیروز",
                        IsPinned = true,
                        Reactions = [new() { Emoji = "🔥", Count = 2, ReactedByMe = false }]
                    },
                    new ChatMessage
                    {
                        SenderId = "amir",
                        SenderNameEn = "Amir Karimi",
                        SenderNameFa = "امیر کریمی",
                        TextEn = "Sharing the latest layout spec below. Everything runs straight on Bluent.UI 3.0.0-beta.2 with zero custom widget hacks.",
                        TextFa = "مشخصات چیدمان جدید را پایین گذاشتم. همه‌چیز مستقیماً روی Bluent.UI نسخه 3.0.0-beta.2 اجرا می‌شود.",
                        Timestamp = "11:04",
                        DateGroupEn = "Today",
                        DateGroupFa = "امروز",
                        Kind = MessageKind.File,
                        Attachment = new ChatAttachment { FileName = "fluent2-token-map.fig", SizeLabel = "4.2 MB", Kind = "FIG" }
                    },
                    new ChatMessage
                    {
                        SenderId = "me",
                        SenderNameEn = "Vahid Rassouli",
                        SenderNameFa = "وحید رسولی",
                        TextEn = "Looks awesome! Let's keep this showcase intentionally clean and minimal — just real Fluent 2 feel with instant theme and RTL switching.",
                        TextFa = "عالی شده! بیایید این showcase را عمداً تمیز و مینیمال نگه داریم — فقط حس واقعی Fluent 2 با سوییچ سریع تم و RTL.",
                        Timestamp = "11:12",
                        DateGroupEn = "Today",
                        DateGroupFa = "امروز",
                        IsMine = true,
                        IsRead = true,
                        Reactions = [new() { Emoji = "❤️", Count = 2, ReactedByMe = false }]
                    },
                    new ChatMessage
                    {
                        SenderId = "sara",
                        SenderNameEn = "Sara Mohammadi",
                        SenderNameFa = "سارا محمدی",
                        TextEn = "Agreed. Try switching the Brand Accent from the top bar — Indigo and Emerald both look great on the bubbles.",
                        TextFa = "موافقم. رنگ برند را از نوار بالا عوض کنید — Indigo و Emerald روی حباب پیام‌ها خیلی خوب می‌نشینند.",
                        Timestamp = "11:18",
                        DateGroupEn = "Today",
                        DateGroupFa = "امروز"
                    }
                ]
            },
            new ChatConversation
            {
                Id = "dm-sara",
                Kind = ChatKind.Direct,
                ContactId = "sara",
                TitleEn = "Sara Mohammadi",
                TitleFa = "سارا محمدی",
                SubtitleEn = "Staff Product Designer",
                SubtitleFa = "طراح ارشد محصول",
                Presence = PresenceStatus.Available,
                UnreadCount = 2,
                IsPinned = true,
                IsTyping = true,
                MemberCount = 2,
                MemberIds = ["me", "sara"],
                SharedFiles =
                [
                    new() { FileName = "avatar-presence-states.png", MetaEn = "Sara · 890 KB · Today", MetaFa = "سارا · ۸۹۰ کیلوبایت · امروز", Kind = "IMG" }
                ],
                Messages =
                [
                    new ChatMessage
                    {
                        SenderId = "sara",
                        SenderNameEn = "Sara Mohammadi",
                        SenderNameFa = "سارا محمدی",
                        TextEn = "Did you test how Avatar looks inside the compact chat list?",
                        TextFa = "ظاهر Avatar را داخل حالت فشرده لیست گفتگوها تست کردی؟",
                        Timestamp = "10:48",
                        DateGroupEn = "Today",
                        DateGroupFa = "امروز"
                    },
                    new ChatMessage
                    {
                        SenderId = "sara",
                        SenderNameEn = "Sara Mohammadi",
                        SenderNameFa = "سارا محمدی",
                        TextEn = "The 36px size paired with the subtle presence dot balances the typography nicely.",
                        TextFa = "اندازه ۳۶ پیکسل همراه با نقطه وضعیت، تعادل خیلی خوبی با تایپوگرافی دارد.",
                        Timestamp = "10:49",
                        DateGroupEn = "Today",
                        DateGroupFa = "امروز"
                    }
                ]
            },
            new ChatConversation
            {
                Id = "dm-amir",
                Kind = ChatKind.Direct,
                ContactId = "amir",
                TitleEn = "Amir Karimi",
                TitleFa = "امیر کریمی",
                SubtitleEn = "Principal Blazor Engineer",
                SubtitleFa = "مهندس ارشد Blazor",
                Presence = PresenceStatus.Available,
                MemberCount = 2,
                MemberIds = ["me", "amir"],
                Messages =
                [
                    new ChatMessage
                    {
                        SenderId = "me",
                        SenderNameEn = "Vahid Rassouli",
                        SenderNameFa = "وحید رسولی",
                        TextEn = "Is the Messenger showcase using the exact same NuGet version as Cashflow Studio?",
                        TextFa = "آیا این showcase دقیقاً از همان نسخه NuGet که Cashflow Studio استفاده می‌کند بهره می‌برد؟",
                        Timestamp = "09:10",
                        DateGroupEn = "Today",
                        DateGroupFa = "امروز",
                        IsMine = true,
                        IsRead = true
                    },
                    new ChatMessage
                    {
                        SenderId = "amir",
                        SenderNameEn = "Amir Karimi",
                        SenderNameFa = "امیر کریمی",
                        TextEn = "Yep — Bluent.UI 3.0.0-beta.2 straight from NuGet.org, zero backend needed.",
                        TextFa = "بله — مستقیماً Bluent.UI 3.0.0-beta.2 از NuGet.org، بدون نیاز به هیچ بک‌اندی.",
                        Timestamp = "09:14",
                        DateGroupEn = "Today",
                        DateGroupFa = "امروز",
                        Reactions = [new() { Emoji = "🚀", Count = 1, ReactedByMe = true }]
                    }
                ]
            },
            new ChatConversation
            {
                Id = "release-ops",
                Kind = ChatKind.Channel,
                TitleEn = "# releases-and-pages",
                TitleFa = "# انتشار-و-دیپلوی",
                SubtitleEn = "6 members · GitHub Pages CI",
                SubtitleFa = "۶ عضو · دیپلوی GitHub Pages",
                MemberCount = 6,
                UnreadCount = 1,
                Presence = PresenceStatus.Busy,
                MemberIds = ["me", "parsa", "amir", "daniel", "sara", "maya"],
                SharedFiles =
                [
                    new() { FileName = "deploy-pages.yml", MetaEn = "Parsa · 2.1 KB · Today", MetaFa = "پارسا · ۲.۱ کیلوبایت · امروز", Kind = "YML" }
                ],
                Messages =
                [
                    new ChatMessage
                    {
                        SenderId = "parsa",
                        SenderNameEn = "Parsa Rahimi",
                        SenderNameFa = "پارسا رحیمی",
                        TextEn = "GitHub Pages subpath routing is ready for `/messenger/`. Push to main will publish both Cashflow Studio and Messenger.",
                        TextFa = "مسیریابی زیرمسیر GitHub Pages برای `/messenger/` آماده است. با push روی main هر دو showcase منتشر می‌شوند.",
                        Timestamp = "08:55",
                        DateGroupEn = "Today",
                        DateGroupFa = "امروز"
                    }
                ]
            },
            new ChatConversation
            {
                Id = "dm-niloufar",
                Kind = ChatKind.Direct,
                ContactId = "niloufar",
                TitleEn = "Niloufar Ahmadi",
                TitleFa = "نیلوفر احمدی",
                SubtitleEn = "Accessibility Lead",
                SubtitleFa = "راهبر دسترس‌پذیری",
                Presence = PresenceStatus.Busy,
                IsMuted = true,
                MemberCount = 2,
                MemberIds = ["me", "niloufar"],
                Messages =
                [
                    new ChatMessage
                    {
                        SenderId = "niloufar",
                        SenderNameEn = "Niloufar Ahmadi",
                        SenderNameFa = "نیلوفر احمدی",
                        TextEn = "Let me know once the Message composer is live so I can double-check focus contrast.",
                        TextFa = "وقتی باکس ارسال پیام آماده شد خبرم کن تا کنتراست فوکوس را دوباره چک کنم.",
                        Timestamp = "Yesterday",
                        DateGroupEn = "Yesterday",
                        DateGroupFa = "دیروز"
                    }
                ]
            },
            new ChatConversation
            {
                Id = "dm-daniel",
                Kind = ChatKind.Direct,
                ContactId = "daniel",
                TitleEn = "Daniel Brooks",
                TitleFa = "دنیل بروکس",
                SubtitleEn = "Developer Advocate",
                SubtitleFa = "نماینده توسعه‌دهندگان",
                Presence = PresenceStatus.Away,
                MemberCount = 2,
                MemberIds = ["me", "daniel"],
                Messages =
                [
                    new ChatMessage
                    {
                        SenderId = "daniel",
                        SenderNameEn = "Daniel Brooks",
                        SenderNameFa = "دنیل بروکس",
                        TextEn = "That subtle Yahoo Messenger Buzz nod in the toolbar is going to make people smile!",
                        TextFa = "اون دکمه ظریف Buzz داخل نوار ابزار حسابی لبخند میاره روی لب همه!",
                        Timestamp = "Mon",
                        DateGroupEn = "Earlier",
                        DateGroupFa = "پیش‌تر"
                    }
                ]
            }
        ];
    }
}
