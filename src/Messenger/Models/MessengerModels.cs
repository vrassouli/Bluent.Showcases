namespace Bluent.Messenger.Models;

public enum PresenceStatus
{
    Available,
    Busy,
    Away,
    Offline
}

public enum ChatKind
{
    Direct,
    Group,
    Channel
}

public enum MessageKind
{
    Text,
    File,
    System
}

public enum RoomCategory
{
    Technology,
    Design,
    PersianCafe,
    Lounge,
    Gaming
}

public sealed record ContactModel(
    string Id,
    string NameEn,
    string NameFa,
    string Handle,
    string RoleEn,
    string RoleFa,
    string DepartmentEn,
    string DepartmentFa,
    string LocationEn,
    string LocationFa,
    string Email,
    PresenceStatus Status,
    string StatusNoteEn,
    string StatusNoteFa,
    bool IsVerified = false);

public sealed class MessageReaction
{
    public string Emoji { get; set; } = string.Empty;
    public int Count { get; set; }
    public bool ReactedByMe { get; set; }
}

public sealed class ChatAttachment
{
    public string FileName { get; set; } = string.Empty;
    public string SizeLabel { get; set; } = string.Empty;
    public string Kind { get; set; } = "DOC";
}

public sealed class ChatMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string SenderId { get; set; } = string.Empty;
    public string SenderNameEn { get; set; } = string.Empty;
    public string SenderNameFa { get; set; } = string.Empty;
    public string TextEn { get; set; } = string.Empty;
    public string TextFa { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
    public string DateGroupEn { get; set; } = "Today";
    public string DateGroupFa { get; set; } = "امروز";
    public bool IsMine { get; set; }
    public bool IsRead { get; set; } = true;
    public bool IsPinned { get; set; }
    public bool IsModerator { get; set; }
    public MessageKind Kind { get; set; } = MessageKind.Text;
    public ChatAttachment? Attachment { get; set; }
    public List<MessageReaction> Reactions { get; set; } = [];
}

public sealed class SharedMediaItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string FileName { get; set; } = string.Empty;
    public string MetaEn { get; set; } = string.Empty;
    public string MetaFa { get; set; } = string.Empty;
    public string Kind { get; set; } = "PDF";
}

public sealed class ChatConversation
{
    public string Id { get; set; } = string.Empty;
    public ChatKind Kind { get; set; }
    public string TitleEn { get; set; } = string.Empty;
    public string TitleFa { get; set; } = string.Empty;
    public string SubtitleEn { get; set; } = string.Empty;
    public string SubtitleFa { get; set; } = string.Empty;
    public string? ContactId { get; set; }
    public int MemberCount { get; set; } = 2;
    public int UnreadCount { get; set; }
    public bool IsPinned { get; set; }
    public bool IsMuted { get; set; }
    public bool IsTyping { get; set; }
    public PresenceStatus Presence { get; set; } = PresenceStatus.Available;
    public List<string> MemberIds { get; set; } = [];
    public List<ChatMessage> Messages { get; set; } = [];
    public List<SharedMediaItem> SharedFiles { get; set; } = [];
}

public sealed class ChatRoomParticipant
{
    public string Id { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameFa { get; set; } = string.Empty;
    public string Handle { get; set; } = string.Empty;
    public PresenceStatus Status { get; set; } = PresenceStatus.Available;
    public bool IsModerator { get; set; }
    public string? ContactId { get; set; }
}

public sealed class ChatRoom
{
    public string Id { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameFa { get; set; } = string.Empty;
    public RoomCategory Category { get; set; }
    public string TopicEn { get; set; } = string.Empty;
    public string TopicFa { get; set; } = string.Empty;
    public string LanguageBadge { get; set; } = "EN";
    public int OnlineCount { get; set; }
    public bool IsJoined { get; set; }
    public List<ChatRoomParticipant> Participants { get; set; } = [];
    public List<ChatMessage> Messages { get; set; } = [];
}
