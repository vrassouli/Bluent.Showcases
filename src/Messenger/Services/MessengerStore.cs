using Bluent.Messenger.Models;

namespace Bluent.Messenger.Services;

public class MessengerStore
{
    public event Action? Changed;

    public List<ContactModel> Contacts { get; private set; } = [];
    public List<ChatConversation> Conversations { get; private set; } = [];
    public List<ChatRoom> Rooms { get; private set; } = [];

    public string SelectedConversationId { get; private set; } = "team-design";
    public string SelectedRoomId { get; private set; } = "room-persian-cafe";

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
    public bool IsDarkTheme { get; private set; }
    public string BrandTheme { get; private set; } = "default";
    public bool ShowDetailsPane { get; set; }
    public bool ShowRoomParticipantsPane { get; set; }
    public bool DetailsPaneInitialized { get; set; }
    public bool RoomParticipantsPaneInitialized { get; set; }

    public MessengerStore()
    {
        SeedDummyData();
    }

    public void SetDarkTheme(bool isDark)
    {
        if (IsDarkTheme == isDark) return;
        IsDarkTheme = isDark;
        Changed?.Invoke();
    }

    public void SetBrandTheme(string brandKey)
    {
        if (string.IsNullOrWhiteSpace(brandKey) || BrandTheme == brandKey) return;
        BrandTheme = brandKey;
        Changed?.Invoke();
    }

    public ChatConversation? SelectedConversation =>
        Conversations.FirstOrDefault(c => c.Id == SelectedConversationId) ?? Conversations.FirstOrDefault();

    public ChatRoom? SelectedRoom =>
        Rooms.FirstOrDefault(r => r.Id == SelectedRoomId) ?? Rooms.FirstOrDefault();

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

    public void SelectRoom(string roomId)
    {
        if (Rooms.All(r => r.Id != roomId)) return;
        SelectedRoomId = roomId;
        Changed?.Invoke();
    }

    public void JoinRoom(string roomId)
    {
        var room = Rooms.FirstOrDefault(r => r.Id == roomId);
        if (room is null) return;

        SelectedRoomId = roomId;
        if (!room.IsJoined)
        {
            room.IsJoined = true;
            room.OnlineCount++;
            if (room.Participants.All(p => p.Id != "me"))
            {
                room.Participants.Insert(0, new ChatRoomParticipant
                {
                    Id = "me",
                    NameEn = MyNameEn,
                    NameFa = MyNameFa,
                    Handle = MyHandle,
                    Status = MyStatus
                });
            }
            room.Messages.Add(new ChatMessage
            {
                Kind = MessageKind.System,
                TextEn = $"{MyNameEn} joined the room.",
                TextFa = $"{MyNameFa} وارد اتاق شد.",
                Timestamp = DateTime.Now.ToString("HH:mm")
            });
        }
        Changed?.Invoke();
    }

    public void LeaveRoom(string roomId)
    {
        var room = Rooms.FirstOrDefault(r => r.Id == roomId);
        if (room is null || !room.IsJoined) return;

        room.IsJoined = false;
        room.OnlineCount = Math.Max(1, room.OnlineCount - 1);
        room.Participants.RemoveAll(p => p.Id == "me");
        room.Messages.Add(new ChatMessage
        {
            Kind = MessageKind.System,
            TextEn = $"{MyNameEn} left the room.",
            TextFa = $"{MyNameFa} از اتاق خارج شد.",
            Timestamp = DateTime.Now.ToString("HH:mm")
        });
        Changed?.Invoke();
    }

    public void SendRoomMessage(string roomId, string text)
    {
        var room = Rooms.FirstOrDefault(r => r.Id == roomId);
        if (room is null || string.IsNullOrWhiteSpace(text)) return;
        if (!room.IsJoined) JoinRoom(roomId);

        var trimmed = text.Trim();
        room.Messages.Add(new ChatMessage
        {
            SenderId = "me",
            SenderNameEn = MyNameEn,
            SenderNameFa = MyNameFa,
            TextEn = trimmed,
            TextFa = trimmed,
            Timestamp = DateTime.Now.ToString("HH:mm"),
            IsMine = true,
            IsRead = true
        });
        Changed?.Invoke();
    }

    public void ToggleRoomReaction(string roomId, string messageId, string emoji)
    {
        var msg = Rooms.FirstOrDefault(r => r.Id == roomId)?.Messages.FirstOrDefault(m => m.Id == messageId);
        if (msg is null) return;
        ToggleReactionCore(msg, emoji);
        Changed?.Invoke();
    }

    public ChatRoom CreateRoom(string name, RoomCategory category, string topic, string languageBadge)
    {
        var room = new ChatRoom
        {
            Id = $"room-{Guid.NewGuid():N}"[..12],
            NameEn = name,
            NameFa = name,
            Category = category,
            TopicEn = topic,
            TopicFa = topic,
            LanguageBadge = languageBadge,
            OnlineCount = 1,
            IsJoined = true,
            Participants =
            [
                new ChatRoomParticipant
                {
                    Id = "me",
                    NameEn = MyNameEn,
                    NameFa = MyNameFa,
                    Handle = MyHandle,
                    Status = MyStatus,
                    IsModerator = true
                }
            ],
            Messages =
            [
                new ChatMessage
                {
                    Kind = MessageKind.System,
                    TextEn = $"Room \"{name}\" created by {MyNameEn}.",
                    TextFa = $"اتاق «{name}» توسط {MyNameFa} ساخته شد.",
                    Timestamp = DateTime.Now.ToString("HH:mm")
                }
            ]
        };

        Rooms.Insert(0, room);
        SelectedRoomId = room.Id;
        Changed?.Invoke();
        return room;
    }

    public void StartDirectChatFromParticipant(ChatRoomParticipant participant)
    {
        if (participant.Id == "me") return;
        if (!string.IsNullOrEmpty(participant.ContactId))
        {
            StartOrOpenDirectChat(participant.ContactId);
            return;
        }

        var existingContact = Contacts.FirstOrDefault(c => c.Id == participant.Id);
        if (existingContact is null)
        {
            Contacts.Add(new ContactModel(
                participant.Id,
                participant.NameEn,
                participant.NameFa,
                participant.Handle,
                "Community Member",
                "عضو چت‌روم",
                "Public Rooms",
                "چت‌روم‌های عمومی",
                "Online",
                "آنلاین",
                $"{participant.Handle.TrimStart('@')}@bluent.dev",
                participant.Status,
                "Met in a Bluent chat room",
                "آشنایی در چت‌روم بلونت"));
        }

        StartOrOpenDirectChat(participant.Id);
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
        ToggleReactionCore(msg, emoji);
        Changed?.Invoke();
    }

    private static void ToggleReactionCore(ChatMessage msg, string emoji)
    {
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
        SelectedRoomId = "room-persian-cafe";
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
                        TextEn = "Sharing the latest layout spec below. Everything runs straight on Bluent.UI 3.0.0-beta.3 with zero custom widget hacks.",
                        TextFa = "مشخصات چیدمان جدید را پایین گذاشتم. همه‌چیز مستقیماً روی Bluent.UI نسخه 3.0.0-beta.3 اجرا می‌شود.",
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
                        TextEn = "Yep — Bluent.UI 3.0.0-beta.3 straight from NuGet.org, zero backend needed.",
                        TextFa = "بله — مستقیماً Bluent.UI 3.0.0-beta.3 از NuGet.org، بدون نیاز به هیچ بک‌اندی.",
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

        Rooms =
        [
            new ChatRoom
            {
                Id = "room-persian-cafe",
                NameEn = "Tehran Cafe · Room 1",
                NameFa = "کافه تهران · اتاق ۱",
                Category = RoomCategory.PersianCafe,
                TopicEn = "Classic Yahoo Messenger chatroom nostalgia, tea, code, and friendly evening banter.",
                TopicFa = "یاد قدیم‌های اتاق‌های ایران ۱ و ۲ یاهو مسنجر — چای، کد، موسیقی و گپ‌وگفت دوستانه!",
                LanguageBadge = "FA",
                OnlineCount = 94,
                IsJoined = true,
                Participants =
                [
                    new() { Id = "me", NameEn = MyNameEn, NameFa = MyNameFa, Handle = MyHandle, Status = PresenceStatus.Available },
                    new() { Id = "sara", NameEn = "Sara Mohammadi", NameFa = "سارا محمدی", Handle = "@sara.design", Status = PresenceStatus.Available, IsModerator = true, ContactId = "sara" },
                    new() { Id = "parsa", NameEn = "Parsa Rahimi", NameFa = "پارسا رحیمی", Handle = "@parsa.ops", Status = PresenceStatus.Available, ContactId = "parsa" },
                    new() { Id = "kian", NameEn = "Kian Azizi", NameFa = "کیان عزیزی", Handle = "@kian98", Status = PresenceStatus.Available },
                    new() { Id = "tara", NameEn = "Tara Nouri", NameFa = "تارا نوری", Handle = "@tara.music", Status = PresenceStatus.Away }
                ],
                Messages =
                [
                    new ChatMessage
                    {
                        Kind = MessageKind.System,
                        TextEn = "Welcome to Tehran Cafe · Room 1. Be kind and keep the classic chatroom spirit alive!",
                        TextFa = "به کافه تهران · اتاق ۱ خوش آمدید! حال‌وهوای خوب چت‌روم‌های قدیمی را زنده نگه دارید.",
                        Timestamp = "17:10"
                    },
                    new ChatMessage
                    {
                        SenderId = "kian",
                        SenderNameEn = "Kian Azizi",
                        SenderNameFa = "کیان عزیزی",
                        TextEn = "Anyone else remember dialing up at 2 AM just to see who's still awake in Iran:1? 😄",
                        TextFa = "کی یادشه ساعت ۲ شب با دایل‌آپ وصل می‌شدیم ببینیم کی توی اتاق Iran:1 بیداره؟ 😄",
                        Timestamp = "17:22",
                        Reactions = [new() { Emoji = "😂", Count = 6, ReactedByMe = true }, new() { Emoji = "❤️", Count = 4 }]
                    },
                    new ChatMessage
                    {
                        SenderId = "sara",
                        SenderNameEn = "Sara Mohammadi",
                        SenderNameFa = "سارا محمدی",
                        TextEn = "Haha yes! And hitting Buzz the second someone took more than 10 seconds to reply.",
                        TextFa = "دقیقاً! و تا طرف ۱۰ ثانیه دیر جواب می‌داد سریع دکمه‌ی Buzz رو می‌زدیم!",
                        Timestamp = "17:25",
                        IsModerator = true,
                        Reactions = [new() { Emoji = "🔥", Count = 3 }]
                    },
                    new ChatMessage
                    {
                        SenderId = "tara",
                        SenderNameEn = "Tara Nouri",
                        SenderNameFa = "تارا نوری",
                        TextEn = "This Fluent 2 version feels so much calmer and cleaner though — especially in Dark mode.",
                        TextFa = "ولی این نسخه‌ی Fluent 2 خیلی آروم‌تر و تمیزتره — مخصوصاً توی حالت تیره.",
                        Timestamp = "17:29"
                    }
                ]
            },
            new ChatRoom
            {
                Id = "room-bluent-blazor",
                NameEn = "Bluent & Blazor Lounge",
                NameFa = "لانج Bluent و Blazor",
                Category = RoomCategory.Technology,
                TopicEn = "Blazor WebAssembly, .NET 10, Fluent 2 tokens, and component ergonomics.",
                TopicFa = "گفتگو درباره Blazor WebAssembly، دات‌نت ۱۰، توکن‌های Fluent 2 و طراحی کامپوننت‌ها.",
                LanguageBadge = "EN/FA",
                OnlineCount = 48,
                IsJoined = true,
                Participants =
                [
                    new() { Id = "me", NameEn = MyNameEn, NameFa = MyNameFa, Handle = MyHandle, Status = PresenceStatus.Available },
                    new() { Id = "amir", NameEn = "Amir Karimi", NameFa = "امیر کریمی", Handle = "@amir.dev", Status = PresenceStatus.Available, IsModerator = true, ContactId = "amir" },
                    new() { Id = "niloufar", NameEn = "Niloufar Ahmadi", NameFa = "نیلوفر احمدی", Handle = "@nilou.qa", Status = PresenceStatus.Busy, ContactId = "niloufar" },
                    new() { Id = "elena", NameEn = "Elena Rossi", NameFa = "النا روسی", Handle = "@erossi.net", Status = PresenceStatus.Available }
                ],
                Messages =
                [
                    new ChatMessage
                    {
                        SenderId = "amir",
                        SenderNameEn = "Amir Karimi",
                        SenderNameFa = "امیر کریمی",
                        TextEn = "Welcome everyone! Drop your favorite Bluent v3 component or ask anything about 3.0.0-beta.3.",
                        TextFa = "خوش آمدید! کامپوننت محبوب‌تون توی Bluent v3 چیه؟ هر سوالی درباره 3.0.0-beta.3 دارید بپرسید.",
                        Timestamp = "16:40",
                        IsModerator = true
                    },
                    new ChatMessage
                    {
                        SenderId = "elena",
                        SenderNameEn = "Elena Rossi",
                        SenderNameFa = "النا روسی",
                        TextEn = "Love that Switch enforces accessible labels at runtime — caught a missing aria-label on our first test!",
                        TextFa = "خیلی خوبه که Switch در زمان اجرا وجود aria-label رو چک می‌کنه — همون تست اول مشکل دسترس‌پذیری رو پیدا کرد!",
                        Timestamp = "16:45",
                        Reactions = [new() { Emoji = "👍", Count = 5, ReactedByMe = true }]
                    }
                ]
            },
            new ChatRoom
            {
                Id = "room-design-critique",
                NameEn = "Fluent 2 Design Critique",
                NameFa = "نقد طراحی Fluent 2",
                Category = RoomCategory.Design,
                TopicEn = "Share layouts, micro-interactions, RTL typography, and surface contrast feedback.",
                TopicFa = "بررسی چیدمان‌ها، تایپوگرافی RTL و کنتراست سطوح در طراحی رابط کاربری.",
                LanguageBadge = "EN",
                OnlineCount = 31,
                IsJoined = true,
                Participants =
                [
                    new() { Id = "me", NameEn = MyNameEn, NameFa = MyNameFa, Handle = MyHandle, Status = PresenceStatus.Available },
                    new() { Id = "sara", NameEn = "Sara Mohammadi", NameFa = "سارا محمدی", Handle = "@sara.design", Status = PresenceStatus.Available, IsModerator = true, ContactId = "sara" },
                    new() { Id = "lucas", NameEn = "Lucas Meyer", NameFa = "لوکاس مایر", Handle = "@lmeyer.ui", Status = PresenceStatus.Away }
                ],
                Messages =
                [
                    new ChatMessage
                    {
                        SenderId = "sara",
                        SenderNameEn = "Sara Mohammadi",
                        SenderNameFa = "سارا محمدی",
                        TextEn = "Tip of the day: use `border-inline-end` instead of `border-right` everywhere so RTL flips cleanly with zero overrides.",
                        TextFa = "نکته امروز: همه‌جا به‌جای `border-right` از `border-inline-end` استفاده کنید تا RTL بدون دردسر برعکس بشه.",
                        Timestamp = "15:12",
                        IsModerator = true,
                        Reactions = [new() { Emoji = "✨", Count = 4 }]
                    }
                ]
            },
            new ChatRoom
            {
                Id = "room-music-lounge",
                NameEn = "Late Night Music & Chill",
                NameFa = "موسیقی شبانه و آرامش",
                Category = RoomCategory.Lounge,
                TopicEn = "Lo-fi beats, acoustic sessions, and coding playlists.",
                TopicFa = "پلی‌لیست‌های کدنویسی، موسیقی بی‌کلام و گپ شبانه.",
                LanguageBadge = "EN",
                OnlineCount = 62,
                IsJoined = false,
                Participants =
                [
                    new() { Id = "daniel", NameEn = "Daniel Brooks", NameFa = "دنیل بروکس", Handle = "@dbrooks", Status = PresenceStatus.Away, IsModerator = true, ContactId = "daniel" },
                    new() { Id = "tara", NameEn = "Tara Nouri", NameFa = "تارا نوری", Handle = "@tara.music", Status = PresenceStatus.Available }
                ],
                Messages =
                [
                    new ChatMessage
                    {
                        SenderId = "daniel",
                        SenderNameEn = "Daniel Brooks",
                        SenderNameFa = "دنیل بروکس",
                        TextEn = "Now spinning: ambient synthwave for Friday afternoon bug hunting 🎧",
                        TextFa = "در حال پخش: سینث‌ویو آرام برای دیباگ کردن عصر جمعه 🎧",
                        Timestamp = "16:58",
                        IsModerator = true
                    }
                ]
            },
            new ChatRoom
            {
                Id = "room-local-ai",
                NameEn = "Local AI & LLMs",
                NameFa = "هوش مصنوعی محلی و LLM",
                Category = RoomCategory.Technology,
                TopicEn = "Running GGUF models, Apple Silicon MLX, RAG pipelines, and MCP workflows.",
                TopicFa = "اجرای مدل‌های محلی GGUF، پیاده‌سازی RAG و ابزارهای MCP.",
                LanguageBadge = "EN/FA",
                OnlineCount = 37,
                IsJoined = false,
                Participants =
                [
                    new() { Id = "parsa", NameEn = "Parsa Rahimi", NameFa = "پارسا رحیمی", Handle = "@parsa.ops", Status = PresenceStatus.Available, IsModerator = true, ContactId = "parsa" },
                    new() { Id = "nima", NameEn = "Nima Sadeghi", NameFa = "نیما صادقی", Handle = "@nima.ml", Status = PresenceStatus.Available }
                ],
                Messages =
                [
                    new ChatMessage
                    {
                        SenderId = "nima",
                        SenderNameEn = "Nima Sadeghi",
                        SenderNameFa = "نیما صادقی",
                        TextEn = "Has anyone benchmarked Q4_K_M vs Q8_0 throughput on 48GB unified memory yet?",
                        TextFa = "کسی سرعت Q4_K_M رو با Q8_0 روی رم یکپارچه ۴۸ گیگ بنچمارک گرفته؟",
                        Timestamp = "16:20"
                    }
                ]
            },
            new ChatRoom
            {
                Id = "room-retro-gaming",
                NameEn = "Retro Gaming Arena",
                NameFa = "آرنا گیمینگ نوستالژیک",
                Category = RoomCategory.Gaming,
                TopicEn = "Classic RTS, LAN party memories, and weekend co-op lobbies.",
                TopicFa = "خاطرات گیم‌نت، بازی‌های استراتژیک کلاسیک و دورهمی آخر هفته.",
                LanguageBadge = "EN",
                OnlineCount = 53,
                IsJoined = false,
                Participants =
                [
                    new() { Id = "kian", NameEn = "Kian Azizi", NameFa = "کیان عزیزی", Handle = "@kian98", Status = PresenceStatus.Available, IsModerator = true },
                    new() { Id = "maya", NameEn = "Maya Chen", NameFa = "مایا چن", Handle = "@maya.pm", Status = PresenceStatus.Offline, ContactId = "maya" }
                ],
                Messages =
                [
                    new ChatMessage
                    {
                        SenderId = "kian",
                        SenderNameEn = "Kian Azizi",
                        SenderNameFa = "کیان عزیزی",
                        TextEn = "Friday night lobby opens at 21:00! Drop your handle if you're in.",
                        TextFa = "لابی جمعه شب ساعت ۲۱ باز می‌شه! هرکی هست هندلش رو بذاره.",
                        Timestamp = "15:50",
                        IsModerator = true
                    }
                ]
            }
        ];
    }
}
