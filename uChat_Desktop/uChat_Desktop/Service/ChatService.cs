using AntdUI;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using uChat_Desktop.DataModel;
using uChat_Desktop.Extention;
using uChat_Desktop.Lang;
using uChat_Desktop.MainApp;

namespace uChat_Desktop.Service {
    public interface ChatService {
        public static async Task<GetChatResult?> GetChats() {
            try {
                if (AccountService.LoggedAccount == null || AccountService.SessionId == null) {
                    return null;
                }

                GetChatRequest rqData = new() {
                    AccountId = AccountService.LoggedAccount.AccountId,
                    SessionId = (Guid)AccountService.SessionId,
                };

                var rq = await ApiService.ApiClient
                    .PostAsJsonAsync($"api/chat/get-chats", rqData);

                return await rq.Content.ReadFromJsonAsync<GetChatResult>();
            }
            catch (HttpRequestException) {
                uMessageBox.Show(
                    FormMain.instance,
                    Langs.network_problem,
                    TType.Error);
                return null;
            }
            catch (Exception ex) {
                uMessageBox.Show(
                    FormMain.instance,
                    Langs.unknown_problem + ex.Message,
                    TType.Error);
                return null;
            }
        }

        /// <summary>
        /// Return GeneralChatResult when api & internet are working. Otherwise, null.
        /// </summary>
        public static async Task<GeneralChatResult?> OpenChatFromUser(Guid target) {
            try {
                var resp = await ApiService.ApiClient.PostAsJsonAsync("api/chat/open-by-user",
                    new GeneralChatRequest() {
                        Requester = AccountService.LoggedAccount!.AccountId,
                        Target = target,
                        SessionId = (Guid)AccountService.SessionId!
                    }
                );

                MessageBox.Show(await resp.Content.ReadAsStringAsync());

                return await resp.Content.ReadFromJsonAsync<GeneralChatResult>();
            }
            catch (HttpRequestException) {
                uMessageBox.Show(
                    FormMain.instance,
                    Langs.network_problem,
                    TType.Error);
                return null;
            }
            catch (Exception ex) {
                uMessageBox.Show(FormMain.instance, "Unknown problem occurred. Please report it to use.\n" +
                    $"Exception: {ex.Message}", TType.Error);
                return null;
            }
        }

        private static readonly SemaphoreSlim _wsLock = new(1, 1);
        private static TaskCompletionSource<ChatWSResult?>? _pendingResponse;

        // this should only be called once when connected
        public static void StartChatReceiveLoop() {
            var ws = ApiService.ChatWebSocket;

            if (ws == null || ws.State != WebSocketState.Open)
                return;

            _ = ReceiveLoop(ws);
        }

        private static async Task ReceiveLoop(ClientWebSocket ws) {
            try {
                while (ws.State == WebSocketState.Open) {
                    var buffer = new byte[8192];
                    using var ms = new MemoryStream();

                    WebSocketReceiveResult result;
                    bool isText = true;

                    do {
                        result = await ws.ReceiveAsync(
                            new ArraySegment<byte>(buffer),
                            CancellationToken.None
                        );

                        if (result.MessageType == WebSocketMessageType.Close)
                            return;

                        if (result.MessageType != WebSocketMessageType.Text)
                            isText = false;
                        else if (isText)
                            ms.Write(buffer, 0, result.Count);

                    } while (!result.EndOfMessage);

                    if (!isText)
                        continue;

                    var response = JsonSerializer.Deserialize<ChatWSResult>(
                        ms.ToArray()
                    );

                    _pendingResponse?.TrySetResult(response);
                }
            }
            catch (Exception ex) {
                uDebugger.Print(ex.Message);
            }
            finally {
                _pendingResponse?.TrySetResult(null);
            }
        }

        /// <summary>
        /// Send request to api's chat websocket.
        /// This method works with lock, which avoids data problems.
        /// </summary>
        private static async Task<ChatWSResult?> SendRequest(ChatWSRequest request) {
            request.SessionId = (Guid)AccountService.SessionId!;

            await _wsLock.WaitAsync();

            TaskCompletionSource<ChatWSResult?>? tcs = null;

            try {
                var ws = ApiService.ChatWebSocket;

                if (ws == null || ws.State != WebSocketState.Open)
                    return null;

                tcs = new TaskCompletionSource<ChatWSResult?>(
                    TaskCreationOptions.RunContinuationsAsynchronously
                );

                _pendingResponse = tcs;

                var bytes = Encoding.UTF8.GetBytes(
                    JsonSerializer.Serialize(request)
                );

                await ws.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None
                );

                return await tcs.Task.WaitAsync(
                    TimeSpan.FromSeconds(15)
                );
            }
            catch (Exception ex) {
                uDebugger.Print(ex.Message);
                return null;
            }
            finally {
                if (ReferenceEquals(_pendingResponse, tcs))
                    _pendingResponse = null;

                _wsLock.Release();
            }
        }

        public static Task<ChatWSResult?> LoadHistory(Guid chatId) {
            if (AccountService.LoggedAccount == null) return null;

            return SendRequest(new ChatWSRequest {
                AccountId = AccountService.LoggedAccount.AccountId,
                ChatId = chatId,
                RequestType = "open_chat"
            });
        }

        public static Task<ChatWSResult?> SendMessage(Guid chatId, Guid memberId, Guid messageId, string textContent) {
            if (AccountService.LoggedAccount == null) return null;

            return SendRequest(new ChatWSRequest {
                AccountId = AccountService.LoggedAccount.AccountId,
                ChatId = chatId,
                ChatMemberId = memberId,
                MessageId = messageId,
                RequestType = "send_message",
                MessageContext = textContent
            });
        }

        private static DateTimeOffset _PrevNewMsgTime = DateTimeOffset.Now;
        public static async Task<ChatWSResult?> GetMessages(Guid? chatId, Guid? memberId) {
            if (AccountService.LoggedAccount == null) return null;

            var resp = await SendRequest(new ChatWSRequest {
                AccountId = AccountService.LoggedAccount.AccountId,
                ChatId = chatId,
                ChatMemberId = memberId,
                RequestType = "get_new",
                LastReadTime = _PrevNewMsgTime
            });

            if (resp?.Success ?? false)
                _PrevNewMsgTime = DateTimeOffset.Now;

            return resp;
        }

        public static async Task DeleteMessage(Guid chatId, Guid msgId, Guid senderId) {
            if (AccountService.LoggedAccount == null) return;

            var resp = await SendRequest(new ChatWSRequest() {
                AccountId = AccountService.LoggedAccount!.AccountId,
                ChatId = chatId,
                MessageId = msgId,
                ChatMemberId = senderId,
                RequestType = "del_message"
            });
        }

        public static async Task<bool> EditMessage(Guid chatId, Guid msgId, Guid senderId, string text) {
            if (AccountService.LoggedAccount == null) return false;

            var resp = await SendRequest(new ChatWSRequest() {
                AccountId = AccountService.LoggedAccount.AccountId,
                ChatId = chatId,
                MessageId = msgId,
                ChatMemberId = senderId,
                RequestType = "edit_message",
                MessageContext = text
            });

            if (!resp?.Success ?? true) {
                uDebugger.Print($"Cannot save message {msgId}");
                return false;
            }

            return true;
        }

        private static DateTimeOffset _PrevMsgUpdTime = DateTimeOffset.Now;
        public static async Task<ChatWSResult?> GetMessageUpdates(Guid chatId, Guid memberId) {
            if (AccountService.LoggedAccount == null) return null;

            var resp = await SendRequest(new ChatWSRequest() {
                AccountId = AccountService.LoggedAccount.AccountId,
                ChatId = chatId,
                ChatMemberId = memberId,
                RequestType = "get_update",
                LastReadTime = _PrevMsgUpdTime
            });

            if (resp?.Success ?? false && resp?.Data.Count != 0)
                _PrevMsgUpdTime = DateTimeOffset.Now;

            return resp;
        }

        private static DateTimeOffset _PrevChatUpdTime = DateTimeOffset.Now;
        public static async Task<ChatWSResult?> GetChatUpdate() {
            if (AccountService.LoggedAccount == null) return null;

            var resp = await SendRequest(new() {
                AccountId = AccountService.LoggedAccount.AccountId,
                RequestType = "get_chat_update",
                LastReadTime = _PrevChatUpdTime
            });

            if (resp?.Success ?? false && resp.ChatData.Count != 0)
                _PrevChatUpdTime = DateTimeOffset.Now;

            return resp;
        }
    }

    public class GetChatRequest {
        public Guid AccountId { get; set; }
        public Guid SessionId { get; set; }
    }

    public class ChatWSRequest {
        public Guid AccountId { get; set; }
        public Guid SessionId { get; set; }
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

    public enum ChatWSActionType {
        SendMessage,
        NewMessages,
        UpdateMessages,
        DeleteMessages
    }
}
