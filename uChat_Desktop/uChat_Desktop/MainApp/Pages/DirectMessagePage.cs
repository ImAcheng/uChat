using AntdUI;
using uChat_Desktop.DataModel;
using uChat_Desktop.MainApp.Components;
using uChat_Desktop.MainApp.Grid;
using uChat_Desktop.Service;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace uChat_Desktop.MainApp.Pages {
    public partial class DirectMessagePage : UserControl {
        private readonly AccountDTO _Account;

        public DirectMessagePage(AccountDTO account) {
            InitializeComponent();
            _Account = account;
        }

        public static DirectMessagePage Instance;
        private FriendAndSearch? _FrdSrcGrid;
        public ChatDisplay? _ChatPage;

        private Guid? _CurChatId = null;
        private Dictionary<Guid, ChatLinkButton> CLBtnDict = new();

        private System.Windows.Forms.Timer RenderTimer = new() {
            Interval = 16,
            Enabled = true
        };

        private System.Windows.Forms.Timer UpdateTimer = new() {
            Interval = 1000,
            Enabled = true
        };

        private async void DirectMessagePage_Load(object sender, EventArgs e) {
            Instance = this;
            _FrdSrcGrid = new FriendAndSearch {
                Parent = panelMainContainer,
                Dock = DockStyle.Fill
            };
            _FrdSrcGrid.Show();

            var chats = await ChatService.GetChats();
            panelActualChats.SuspendLayout();
            if (chats != null) {
                chats.Chat!.ForEach(x => {
                    AddUserRow(x, false);
                });
            }
            panelActualChats.ResumeLayout(true);

            // chat link buttons hover detect
            RenderTimer.Tick += (_, _) => {
                bool defaultSet = false, hoverSet = false;
                foreach (var item in panelActualChats.Controls.OfType<ChatLinkButton>()) {
                    if (item.ClientRectangle.Contains(item.PointToClient(Cursor.Position))) {
                        item.SetHighlight();
                        hoverSet = true;
                    }
                    else if (item.IsHover) {
                        item.SetDefault();
                        defaultSet = true;
                    }

                    if (defaultSet & hoverSet) break;
                }
            };

            UpdateTimer.Tick += UpdateTimer_Tick;
        }

        private async void UpdateTimer_Tick(object? sender, EventArgs e) {
            var data = await ChatService.GetChatUpdate();

            panelActualChats.SuspendLayout();
            data?.ChatData?.ForEach(x => {
                AddUserRow(x, false);
            });
            panelActualChats.ResumeLayout(true);
        }

        /// <summary>
        /// This is designed to add user rows to the panel correctly.
        /// This function detects if there's an exists one first.
        /// </summary>
        public void AddUserRow(ChatLinkButton row, bool useSuspend = true) {
            if (CLBtnDict.ContainsKey(row.ChatId)) {
                row.Dispose();
                CLBtnDict[row.ChatId].SendToBack();
                Notification.info(FormMain.instance, "dev", $"An already-exist CLB found ({row.ChatId})");
                return;
            }

            if (useSuspend)
                panelActualChats.SuspendLayout();

            row.Parent = panelActualChats;
            row.Dock = DockStyle.Top;
            row.BringToFront();

            CLBtnDict.Add(row.ChatId, row);

            if (useSuspend)
                panelActualChats.ResumeLayout(true);
        }

        public void AddUserRow(ChatDisplayDTO data, bool useSuspend = true) {
            if (CLBtnDict.ContainsKey(data.ChatId)) {
                CLBtnDict[data.ChatId].SendToBack();
                // Notification.info(FormMain.instance, "dev", $"An already-exist CLB found ({data.ChatId})");
                return;
            }

            if (useSuspend)
                panelActualChats.SuspendLayout();

            var row = new ChatLinkButton(data.ChatId, data.ChatMemberId, data.ChatName ?? "Chat") {
                Parent = panelActualChats,
                Dock = DockStyle.Top
            };

            row.SendToBack();

            CLBtnDict.Add(data.ChatId, row);

            if (useSuspend)
                panelActualChats.ResumeLayout(true);
        }

        public async void SwitchToMessage(Guid chatId, Guid memberId, string name) {
            if (chatId == _CurChatId) return;

            _CurChatId = chatId;

            _ChatPage?.FullDispose();
            _ChatPage = new ChatDisplay(chatId, memberId, name) {
                Parent = panelMainContainer,
                Dock = DockStyle.Fill
            };
            _ChatPage.BringToFront();

            _FrdSrcGrid?.Dispose();
            _FrdSrcGrid = null;
        }

        private void btnFndUsers_Click(object sender, EventArgs e) {
            if (_FrdSrcGrid != null) return;
            _FrdSrcGrid = new FriendAndSearch() {
                Parent = panelMainContainer,
                Dock = DockStyle.Fill
            };
            _FrdSrcGrid.BringToFront();

            _ChatPage?.Dispose();
            _ChatPage = null;
            _CurChatId = null;
        }

        private void btnFriends_Click(object sender, EventArgs e) {

        }
    }
}
