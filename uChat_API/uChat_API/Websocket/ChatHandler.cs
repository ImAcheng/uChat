using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using uChat_API.Controllers;
using uChat_API.DbModel;
using Microsoft.EntityFrameworkCore;
using uChat_API.Helper;

namespace uChat_API.Websocket {
    public class ChatHandler {
        private readonly IServiceScopeFactory _scopeFactory;

        public ChatHandler(IServiceScopeFactory scope) {
            _scopeFactory = scope;
        }

        public async Task HandleAsync(HttpContext context) {
            if (!context.WebSockets.IsWebSocketRequest) {
                context.Response.StatusCode = 400;
                await context.Response.WriteAsync("CONN_TYPE_WRONG: Must be websocket.");
                return;
            }

            using var websocket = await context.WebSockets.AcceptWebSocketAsync();

            var buffer = new byte[1024 * 8];

            uPrint.Info(true, "A client connected to Chat Websocket");

            try {
                while (websocket.State == WebSocketState.Open) {
                    var result = await websocket.ReceiveAsync(buffer, CancellationToken.None);

                    if (result.MessageType == WebSocketMessageType.Close) {
                        await websocket.CloseAsync(
                                WebSocketCloseStatus.NormalClosure,
                                "CONN_CLOSED",
                                CancellationToken.None
                        );

                        uPrint.Info(true, "A client disconnected from Chat Websocket.");

                        break;
                    }

                    if (result.MessageType != WebSocketMessageType.Text) continue;

                    var json = Encoding.UTF8.GetString(buffer, 0, result.Count);

                    await ProcessTask(websocket, json);
                }
            }
            catch (WebSocketException) {
                uPrint.Info(true, "A client disconnected from Chat Websocket (Forced).");
            }
            catch (OperationCanceledException) {
                uPrint.Info(true, "A client disconnected from Chat Websocket (Forced).");
            }
        }

        private async Task ProcessTask(WebSocket ws, string json) {
            // define request as null to prevent intellisence from annoying :D
            ChatWSRequest? request = null;

            try {
                request = JsonSerializer.Deserialize<ChatWSRequest>(json);

                if (request == null || string.IsNullOrWhiteSpace(request.RequestType))
                    throw new JsonException();
            }
            catch (JsonException) {
                await SendDataBack(ws, new { success = false, message = "DATA_FAIL" });
                return;
            }
            catch (Exception ex) {
                await SendDataBack(ws, new { success = false, message = $"UNKNOWN:{ex.Message}" });
                return;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<UChatDbContext>();

            var acc = await db.Account.FirstOrDefaultAsync(u => u.AccountId == request.AccountId);

            if (acc == null) {
                await SendDataBack(ws, new { success = false, message = AccountMessage.AccountNotFound });
                return;
            }

            switch (request.RequestType) {
                case "open_chat":
                    await ReadHistory(ws, db, request);
                    break;

                case "get_new":
                    await GetNewMessage(ws, db, request);
                    break;

                case "get_update":
                    await GetMessageUpdates(ws, db, request);
                    break;

                case "get_olds":
                    // this is planned
                    // which means, the api return the whole chat at once now :D
                    // 12/2 log: uh, we need to deal with this
                    break;

                case "send_message":
                    await SendMessage(ws, db, request);
                    break;

                case "del_message":
                    await DeleteMessage(ws, db, request);
                    break;

                case "edit_message":
                    break;

                case "get_chat_update":
                    await GetChatUpdate(ws, db, request);
                    break;

                default:
                    await SendDataBack(ws, new ChatWSResult() {
                        Success = false,
                        Message = "UNKNOWN_CHAT_WS_TASK",
                        Action = ChatWSActionType.PreProcessing
                    });
                    break;
            }
        }

        /// <summary>
        ///     Send data back to client.
        /// </summary>
        private static async Task SendDataBack(WebSocket ws, object data) {
            var json = JsonSerializer.Serialize(data);
            var bytes = Encoding.UTF8.GetBytes(json);

            await ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
        }

        #region Functions
        private async Task ReadHistory(WebSocket ws, UChatDbContext db, ChatWSRequest data) {
            var result = await db.ChatMessage
                            .AsNoTracking()
                            .Where(x => x.ChatRoomId == data.ChatId && x.ModifyStatus != 2)
                            .OrderByDescending(x => x.ChatMessageNo)
                            // .Take(20)
                            .OrderBy(x => x.ChatMessageNo)
                            .Select(x => new MessageDTO(x, (x.ChatRoomMember != null ?
                                    x.ChatRoomMember.Account.Username : "User")))
                            .ToListAsync();

            await SendDataBack(ws, new ChatWSResult() {
                Success = true,
                Data = result
            });
        }

        private async Task SendMessage(WebSocket ws, UChatDbContext db, ChatWSRequest data) {
            var msg = new ChatMessage() {
                ChatMessageId = (Guid)data.MessageId!,
                ChatRoomMemberId = data.ChatMemberId,
                AffiliatedType = 0,
                ChatRoomId = (Guid)data.ChatId!,
                TextContent = data.MessageContext,
                CreateDateTime = DateTimeOffset.Now
            };

            try {
                await using var trans = await db.Database.BeginTransactionAsync();

                await db.ChatMessage.AddAsync(msg);
                await db.SaveChangesAsync();

                // update the chatroom's updatetime so we can know there's new message
                await db.ChatRoom
                    .Where(x => x.ChatRoomId == msg.ChatRoomId)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(x => x.UpdateDateTime, DateTimeOffset.Now));

                await db.SaveChangesAsync();
                await trans.CommitAsync();
            }
            catch {
                await db.Database.RollbackTransactionAsync();

                await SendDataBack(ws, new ChatWSResult() {
                    Success = false,
                    Message = "DB_SAVE_FAILED",
                    Action = ChatWSActionType.SendMessage
                });

                return;
            }

            var sender = msg.ChatRoomMember?.Account.Username ?? "DATA_LOST";

            try {
                await SendDataBack(ws, new ChatWSResult() {
                    Success = true,
                    Action = ChatWSActionType.SendMessage
                });
            }
            catch {
                await SendDataBack(ws, new ChatWSResult() {
                    Success = false,
                    Message = "SEND_FAILED",
                    Action = ChatWSActionType.SendMessage
                });
            }
        }

        private async Task GetNewMessage(WebSocket ws, UChatDbContext db, ChatWSRequest data) {
            var chatId = data.ChatId;
            var memberId = data.ChatMemberId;
            var lastTime = data.LastReadTime;

            var result = await db.ChatMessage
                    .AsNoTracking()
                    .Where(x => x.ChatRoomId == chatId &&
                                x.ChatRoom.ChatRoomMembers.Any(m => m.ChatRoomMemberId == memberId) &&
                                x.CreateDateTime >= lastTime)
                    .OrderBy(x => x.CreateDateTime)
                    .Select(x => new MessageDTO(x, x.ChatRoomMember!.Account.Username))
                    .ToListAsync();

            await SendDataBack(ws, new ChatWSResult() {
                Success = true,
                Action = ChatWSActionType.NewMessages,
                Data = result
            });

            #region old logic
            // when ChatID & ChatMemberId is null
            // it means user is not in a chat (technically)
            // so we only return new message data
            // otherwise we return all stuff
            // 
            // var newMessages = await db.ChatMessage
            //         .AsNoTracking()
            //         .Where(x =>
            //             x.ChatRoom.ChatRoomMembers.Any(m =>
            //                 m.AccountId == data.AccountId) &&
            //             x.CreateDateTime >= data.LastReadTime)
            //         .OrderBy(x => x.CreateDateTime)
            //         .Select(x => new MessageDTO(
            //             x,
            //             (x.ChatRoomMember != null ?
            //                 x.ChatRoomMember.Account.Username : "Server Member")
            //         ))
            //         .ToListAsync();
            // 
            // await SendDataBack(ws, new ChatWSResult() {
            //     Success = true,
            //     Action = ChatWSActionType.NewMessages,
            //     Data = newMessages
            // });
            // 
            // if (data.ChatId == null) return;
            // 
            // var newUpdates = await db.ChatMessage
            //     .AsNoTracking()
            //     .Where(x =>
            //             x.ChatRoomId == data.ChatId &&
            //             x.UpdateDateTime > data.LastReadTime &&
            //             x.ModifyStatus != 0)
            //     .Select(x => new MessageDTO(x, x.ChatRoomMember.Nickname ?? x.ChatRoomMember.Account.Username))
            //     .ToListAsync();
            // 
            // await SendDataBack(ws, new ChatWSResult() {
            //     Success = true,
            //     Action = ChatWSActionType.UpdateMessages,
            //     Data = newUpdates
            // });
            #endregion
        }

        private async Task GetMessageUpdates(WebSocket ws, UChatDbContext db, ChatWSRequest data) {
            var chatId = data.ChatId;
            var memberId = data.ChatMemberId;
            var lastTime = data.LastReadTime;

            var result = await db.ChatMessage
                    .AsNoTracking()
                    .Where(x => x.ChatRoomId == chatId &&
                                x.ChatRoom.ChatRoomMembers.Any(x => x.ChatRoomMemberId == memberId) &&
                                x.UpdateDateTime >= lastTime)
                    .Select(x => new MessageDTO(x, x.ChatRoomMember!.Account.Username))
                    .ToListAsync();

            await SendDataBack(ws, new ChatWSResult() {
                Success = true,
                Action = ChatWSActionType.UpdateMessages,
                Data = result
            });
        }

        /// <summary>
        /// This is to get if there any new / updated (including new msg) chatrooms
        /// </summary>
        private async Task GetChatUpdate(WebSocket ws, UChatDbContext db, ChatWSRequest data) {
            var accId = data.AccountId;
            var lastTime = data.LastReadTime;

            var result = await (from u in db.Account
                                where u.AccountId == accId
                                join m in db.ChatRoomMember on u.AccountId equals m.AccountId
                                select new { m.ChatRoom, m.ChatRoomMemberId })
                                .Where(x => x.ChatRoom.UpdateDateTime >= lastTime || x.ChatRoom.CreateDateTime >= lastTime)
                                .OrderBy(x => x.ChatRoom.UpdateDateTime)
                                .ThenBy(x => x.ChatRoom.CreateDateTime)
                                .Select(x => new ChatDisplayDTO() {
                                   ChatId = x.ChatRoom.ChatRoomId,
                                   ChatMemberId = x.ChatRoomMemberId,
                                   ChatName = string.Join(",", x.ChatRoom.ChatRoomMembers.Where(x => x.AccountId != accId))
                                })
                                .ToListAsync();
        }

        private async Task DeleteMessage(WebSocket ws, UChatDbContext db, ChatWSRequest data) {
            var chatId = data.ChatId;
            var memberId = data.ChatMemberId;
            var msgId = data.MessageId;

            var target = await db.ChatMessage
                    .FirstOrDefaultAsync(x => x.ChatMessageId == msgId && 
                        x.ChatRoomId == chatId && 
                        x.ChatRoomMemberId == memberId);

            if (target == null) {
                await SendDataBack(ws, new ChatWSResult() {
                    Success = false,
                    Action = ChatWSActionType.UpdateMessages,
                    Message = "NO_ACCESS"
                });

                return;
            }

            try {
                target.ModifyStatus = 2;
                target.UpdateDateTime = DateTimeOffset.Now;
                await db.SaveChangesAsync();
            }
            catch {
                await SendDataBack(ws, new ChatWSResult() {
                    Success = false,
                    Action = ChatWSActionType.UpdateMessages,
                    Message = "DB_SAVE_FAILED"
                });
            }

            await SendDataBack(ws, new ChatWSResult() {
                Success = true,
                Action = ChatWSActionType.UpdateMessages
            });
        }
        #endregion
    }

    public class ChatWSRequest {
        public Guid AccountId { get; set; }
        public Guid? ChatId { get; set; }
        public Guid? ChatMemberId { get; set; }
        public Guid? MessageId { get; set; }
        public string RequestType { get; set; } = string.Empty;

        public string? MessageContext { get; set; }
        public DateTimeOffset? LastReadTime { get; set; }
    }

    public class ChatWSResult {
        public bool Success { get; set; }
        public string Message { get; set; } = "OK";
        public ChatWSActionType Action { get; set; }
        public List<MessageDTO>? Data { get; set; }
        public List<ChatDisplayDTO>? ChatData { get; set; }
    }

    // Dec. 2nd, 2026 Dev log:
    // Uh, this should be abandoned since we don't need it anymore
    // I use lock to avoid ws data problems
    // but, I'm lazy
    // I do it some days 
    public enum ChatWSActionType {
        SendMessage,
        NewMessages,
        UpdateMessages,
        PreProcessing
    }
}
