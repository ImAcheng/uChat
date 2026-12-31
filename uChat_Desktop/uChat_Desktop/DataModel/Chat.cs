namespace uChat_Desktop.DataModel {
    public class GeneralChatRequest {
        public Guid Requester { get; set; }
        public Guid Target { get; set; }
        public Guid SessionId { get; set; }
    }

    public class ChatDisplayDTO {
        public Guid ChatId { get; set; }
        public Guid ChatMemberId { get; set; }
        public string? ChatName { get; set; }
    }

    public class ChatDTO {
        public Guid ChatId { get; set; }
        public Guid ChatMemberId { get; set; }
        public string? ChatName { get; set; }
        public byte ChatType { get; set; }
        public List<AccountDTO> Members { get; set; }
    }

    public class GeneralChatResult {
        public bool Success { get; set; }
        public string Message { get; set; }
        public ChatDTO? Chat { get; set; }
    }

    public class GetChatResult {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<ChatDisplayDTO>? Chat { get; set; }
    }

    public class MessageDTO {
        public Guid MessageId { get; set; }
        public Guid ChatId { get; set; }
        public Guid SenderId { get; set; }
        public string SenderName { get; set; }
        public string? TextContent { get; set; }
        public byte DataType { get; set; } = 0; // 0: default, 1: edit, 2: delete
        public DateTimeOffset CreateDateTime { get; set; }
        public DateTimeOffset? UpdateDateTime { get; set; }
    }

    public class MessageResult {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<MessageDTO>? MsgData { get; set; }
    }
}
