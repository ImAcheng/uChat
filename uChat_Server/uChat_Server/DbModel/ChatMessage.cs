using System.ComponentModel.DataAnnotations.Schema;

namespace uChat_Server.DbModel {
    public class ChatMessage {
        public Guid ChatMessageId { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long ChatMessageNo { get; set; }

        /// <summary>
        /// 0: One-to-One Chat
        /// 1: Normal Group Chat
        /// 2: Server-Affiliated Chat
        /// </summary>
        public byte AffiliatedType { get; set; }

        public Guid ChatRoomId { get; set; }

        public Guid? ServerGroupId { get; set; }

        public Guid? ServerMemberId { get; set; }

        public Guid? ChatRoomMemberId { get; set; }

        public string? TextContent { get; set; }

        /// <summary>
        /// 0: Normal
        /// 1: Edited
        /// 2: Removed
        /// </summary>
        public byte ModifyStatus { get; set; }
        public Guid? RepliedMessageId { get; set; }

        public DateTimeOffset CreateDateTime { get; set; }

        public DateTimeOffset? UpdateDateTime { get; set; }

        public virtual ChatRoom ChatRoom { get; set; }
        public virtual ChatRoomMember? ChatRoomMember { get; set; }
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

        public MessageDTO(ChatMessage msg, string sender) {
            MessageId = msg.ChatMessageId;
            ChatId = msg.ChatRoomId;
            SenderId = (Guid)(msg.ChatRoomMemberId ?? msg.ServerMemberId!);
            TextContent = msg.TextContent;
            DataType = msg.ModifyStatus;
            CreateDateTime = msg.CreateDateTime;
            UpdateDateTime = msg.UpdateDateTime;
            SenderName = sender;
        }
    }
}
