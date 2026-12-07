using AntdUI;
using uChat_Desktop.Extention;
using uChat_Desktop.MainApp.Components;
using uChat_Desktop.Service;

namespace uChat_Desktop.MainApp.Grid {
    public partial class ChatDisplay : UserControl {
        public readonly Guid ChatId;
        private readonly Guid _CurMemberId;
        private readonly string _Name;  // represent the chat name

        private List<MessageDisplayer> MessageList = new();
        private Dictionary<Guid, MessageDisplayer> MessageDict = new();
        private System.Windows.Forms.Timer _RenderTimer = new() { Interval = 16, Enabled = true };
        private System.Windows.Forms.Timer _UpdateTimer = new() { Interval = 500, Enabled = true };

        public static ChatDisplay Instance;

        public ChatDisplay(Guid chatId, Guid memberId, string name) {
            InitializeComponent();
            ChatId = chatId;
            _CurMemberId = memberId;
            _Name = name;
        }

        private async void ChatDisplay_Load(object sender, EventArgs e) {
            Instance = this;
            lbName.Text = _Name;
            tbMessage.Multiline = true;
            StopEditMessage();

            // load history
            var history = await ChatService.LoadHistory(ChatId);
            panelMessages.SuspendLayout();
            foreach (var x in history?.Data ?? []) {
                AddMessage(x.MessageId, x.SenderId, x.SenderName, x.CreateDateTime, x.TextContent, useSuspend: false);
            }
            panelMessages.ScrollControlIntoView(_PrevAddedMsg);
            panelMessages.ResumeLayout(true);


            // event
            _RenderTimer.Tick += (_, _) => {
                bool defaultSet = false, highLightSet = false;
                foreach (MessageDisplayer item in panelMessages.Controls.OfType<MessageDisplayer>()) {
                    if (item.IsDisposed) break;
                    if (item.ClientRectangle.Contains(item.PointToClient(Cursor.Position))) {
                        item.SetHighlight();
                        highLightSet = true;
                    }
                    else if (item.HighLighted) {
                        item.SetDefault();
                        defaultSet = true;
                    }

                    if (defaultSet & highLightSet) break;
                }
            };

            _UpdateTimer.Tick += _UpdateTimer_Tick;
            _AddEvent(this.Controls);
        }

        #region functions
        public void FullDispose() {
            this.Dispose();
            MessageDict.Clear();
            panelMessages.Controls.Clear();
            _RenderTimer.Dispose();
            _UpdateTimer.Dispose();
        }

        private DateTime _StartSendingTime = DateTime.Now;
        private int _SendingTime = 0;
        private async Task _SendMsg() {
            if (_TextLenTooLong) {
                uMessageBox.Show(FormMain.instance, "Oops! Your text is too long!", TType.Warn);
                return;
            }

            // Force stop when users send too fast
            if (DateTime.Now - _StartSendingTime >= TimeSpan.FromSeconds(2)) {
                _StartSendingTime = DateTime.Now;
                _SendingTime = 0;
            }
            else {
                if (_SendingTime++ >= 5) {
                    uMessageBox.Show(FormMain.instance, "You're sending too fast!\nTake a rest!",
                        AntdUI.TType.Warn);
                    tbMessage.Clear();
                    return;
                }
            }

            // create data & add to screen
            Guid msgId = Guid.NewGuid();
            string text = tbMessage.Text.TrimStart().TrimEnd();

            AddMessage(msgId, _CurMemberId, AccountService.LoggedAccount!.Username,
                        DateTimeOffset.Now, text, inBuffer: true, bringToFront: true);
            panelMessages.ScrollControlIntoView(_PrevAddedMsg);
            tbMessage.Clear();

            // this will firstly return if the message could be sent to server
            var result = await ChatService.SendMessage(ChatId, _CurMemberId, msgId, text);

            MessageDict.TryGetValue(msgId, out var msgObj);
            if (result == null || !result.Success)
                msgObj?.SetSendingStatus(false);
            else
                msgObj?.SetSendingStatus(true);
        }

        private async Task _SaveMessage(Guid msgId) {
            if (_TextLenTooLong) {
                uMessageBox.Show(FormMain.instance, "Oops! Your text is too long!", TType.Warn);
                return;
            }

            string text = tbMessage.Text.TrimStart().TrimEnd();
            StopEditMessage();

            MessageDict.TryGetValue(msgId, out var msg);

            if (string.IsNullOrWhiteSpace(text)) return;

            msg?.UpdateText(text);
            msg?.SetSendingStatus(false, true);

            StopEditMessage();
            bool result = await ChatService.EditMessage(ChatId, msgId, _CurMemberId, text);

            msg?.SetSendingStatus(result);
        }

        MessageDisplayer? _PrevAddedMsg = null;
        public void AddMessage(Guid msgId, Guid senderId, string senderName, DateTimeOffset sendTime,
                               string? text, bool inBuffer = false,
                               bool useSuspend = true, bool bringToFront = false) {
            if (MessageDict.ContainsKey(msgId)) return;

            if (useSuspend) panelMessages.SuspendLayout();

            if (string.IsNullOrWhiteSpace(text)) {
                if (useSuspend) panelMessages.ResumeLayout(true);
                return;
            }

            // check if this message is created by same user & sent in same minute
            // I know it looks dumb, but at least I don't use AI generated slop.
            bool useContinue = _PrevAddedMsg?.SenderId == senderId &&
                                sendTime - _PrevAddedMsg.SendTime < TimeSpan.FromSeconds(60) &&
                                sendTime.Minute == _PrevAddedMsg?.SendTime.Minute;
            // it shouldn't be null when program reaches here, yeah, probably

            // if not continue generate a gap to make visual better
            if (!useContinue) {
                if (_PrevAddedMsg != null) {
                    var space = new System.Windows.Forms.Panel() { Height = 10, Dock = DockStyle.Top };
                    panelMessages.Add(space);
                    space.BringToFront();
                }
            }

            // create & add msg object
            var msgDisp = new MessageDisplayer(msgId, senderId,
                        senderName, sendTime, useContinue,
                        _PrevAddedMsg?.ObjectIndex + 1 ?? 0, text: text, inBuffer: inBuffer) {
                Dock = DockStyle.Top
            };

            MessageList.Add(msgDisp);
            MessageDict.Add(msgId, msgDisp);
            _PrevAddedMsg = msgDisp;

            panelMessages.Add(msgDisp);
            msgDisp.BringToFront();

            if (useSuspend)
                panelMessages.ResumeLayout(true);
        }

        #region Message Action
        MessageAction? _msgAct;
        public void ShowMessageAction(Guid msgID, Guid senderId) {
            _msgAct?.Dispose();

            var pos = this.PointToClient(Cursor.Position);

            _msgAct = new(msgID, senderId, senderId == _CurMemberId) {
                Parent = this
            };

            int posX = pos.X + _msgAct.Width >= this.Right ?
                    this.Right - _msgAct.Width : pos.X;
            int posY = pos.Y + _msgAct.Height >= this.Bottom ?
                    this.Bottom - _msgAct.Height : pos.Y;

            _msgAct.Location = new Point(posX, posY);

            _msgAct.Show();
            _msgAct.BringToFront();
        }

        public void CloseMessageAction() {
            if (_msgAct == null) return;
            _msgAct?.Dispose();
        }

        public void RemoveMessageFromScreen(Guid msgId) {
            uDebugger.Print($"Try to remove {msgId}");

            MessageDict.TryGetValue(msgId, out var msg);
            if (msg == null) return;
            int idx = msg.MakeInvisible();

            bool fnd = true;
            panelMessages.SuspendLayout();
            if (!msg.UseContinue && idx < MessageList.Count - 1) {
                while (!MessageList[++idx].Visible && idx < MessageList.Count - 1) {
                    if (MessageList[idx].SenderId != msg.SenderId) {
                        fnd = false;
                        break;
                    }
                }

                if (fnd) {
                    var nextMsg = MessageList[idx];
                    nextMsg?.SetContinueTo(false);
                }
            }

            panelMessages.ResumeLayout(true);
        }

        private Guid? _CurEditingMsgId;
        public void StartEditMessage(Guid msgId) {
            uDebugger.Print("Start editing message.");

            MessageDict.TryGetValue(msgId, out var msg);
            if (msg == null) return;

            _CurEditingMsgId = msgId;
            tbMessage.Text = msg.Text ?? string.Empty;

            foreach (Control item in pnEditHint.Controls) {
                item.Show();
            }
        }

        public void StopEditMessage() {
            _CurEditingMsgId = null;
            tbMessage.Text = string.Empty;

            foreach (Control item in pnEditHint.Controls) {
                item.Hide();
            }
        }

        public void CopyMessageText(Guid msgId) {
            MessageDict.TryGetValue(msgId, out var msg);
            Clipboard.SetText(msg?.Text ?? string.Empty);
        }
        #endregion
        #endregion

        private async void _UpdateTimer_Tick(object? sender, EventArgs e) {
            // deal with new messages
            var newData = await ChatService.GetMessages(ChatId, _CurMemberId);
            newData?.Data?.ForEach(x => {
                AddMessage(x.MessageId, x.SenderId, x.SenderName, x.CreateDateTime, x.TextContent, bringToFront: true);

                if (IsScrollAtBottom()) {
                    panelMessages.ScrollControlIntoView(_PrevAddedMsg);
                }
            });

            // deal with updated data
            var updatedData = await ChatService.GetMessageUpdates(ChatId, _CurMemberId);
            updatedData?.Data?.ForEach(x => {
                if (x.DataType == 2)
                    RemoveMessageFromScreen(x.MessageId);
                else if (x.DataType == 1) {
                    MessageDict.TryGetValue(x.MessageId, out var msg);
                    msg?.UpdateText(x.TextContent ?? string.Empty);
                }
            });
        }

        // check if the chat panel is at bottom (user view)
        private bool IsScrollAtBottom() {
            if (panelMessages.Controls.Count == 0)
                return true;

            if (panelMessages.Controls[0].Parent is not ScrollableControl parent)
                return true;

            var scroll = parent.VerticalScroll;

            return scroll.Value >= scroll.Maximum - scroll.LargeChange + 1 - (_PrevAddedMsg?.Height ?? 0) - 20;
        }

        private void _AddEvent(ControlCollection controls) {
            foreach (Control ctrl in controls) {
                ctrl.Click += (_, _) => {
                    CloseMessageAction();
                };

                _AddEvent(ctrl.Controls);
            }
        }

        #region send & edit msg actions
        private async void btnSendMsg_Click(object sender, EventArgs e) {
            if (_CurEditingMsgId == null) await _SendMsg();
            else await _SaveMessage((Guid)_CurEditingMsgId);
        }

        private async void tbMessage_KeyDown(object sender, KeyEventArgs e) {
            if (e.KeyCode == Keys.Enter && !e.Shift) {
                tbMessage.Text = tbMessage.Text.TrimEnd('\n');
                if (_CurEditingMsgId == null) await _SendMsg();
                else await _SaveMessage((Guid)_CurEditingMsgId);
            }
        }
        #endregion

        #region window process
        public void SuspenMessagePanel() {
            panelMessages.SuspendLayout();
        }

        public void ResumeMessagePanel() {
            panelMessages.ResumeLayout(true);
        }
        #endregion

        private void llbCancelEdit_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
            StopEditMessage();
        }

        private const int _WarnMessageLen = 950, _MaxMessageLen = 1000;
        private bool _TextLenTooLong = false;
        private void tbMessage_TextChanged(object sender, EventArgs e) {
            int len = tbMessage.Text.Length;

            if (len >= _WarnMessageLen && len < _MaxMessageLen) {
                tbMessage.Status = TType.Warn;
                btnSendMsg.Enabled = true;
                _TextLenTooLong = false;
            }
            else if (len >= _MaxMessageLen) {
                tbMessage.Status = TType.Error;
                btnSendMsg.Enabled = false;
                _TextLenTooLong = true;
            }
            else {
                tbMessage.Status = TType.None;
                btnSendMsg.Enabled = true;
                _TextLenTooLong = false;
            }
        }
    }
}