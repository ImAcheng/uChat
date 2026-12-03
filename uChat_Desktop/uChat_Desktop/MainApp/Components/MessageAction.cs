using uChat_Desktop.MainApp.Grid;
using uChat_Desktop.Service;

namespace uChat_Desktop.MainApp.Components {
    public partial class MessageAction : UserControl {
        public Guid TargetId;
        private Guid _SenderId;
        private bool _Owned;

        public MessageAction(Guid msgId, Guid senderId, bool isOwnedByUser) {
            InitializeComponent();

            TargetId = msgId;
            _SenderId = senderId;
            _Owned = isOwnedByUser;
        }

        private void MessageAction_Load(object sender, EventArgs e) {
            btnReply.Hide();

            if (!_Owned) {
                btnEdit.Hide();
                btnDelete.Hide();
            }

            this.Height = this.Padding.Top + this.Padding.Bottom +
                          pnBack.Padding.Top + pnBack.Padding.Bottom +
                          pnBack.Controls.OfType<Control>().Count(x => x.Visible) * 50 + 5;
        }

        private void btnReply_Click(object sender, EventArgs e) {
            ChatDisplay.Instance.CloseMessageAction();
        }

        private void btnEdit_Click(object sender, EventArgs e) {
            ChatDisplay.Instance.StartEditMessage(TargetId);
            ChatDisplay.Instance.CloseMessageAction();
        }

        private async void btnDelete_Click(object sender, EventArgs e) {
            await ChatService.DeleteMessage(ChatDisplay.Instance.ChatId, TargetId, _SenderId);
            ChatDisplay.Instance.CloseMessageAction();
            ChatDisplay.Instance.RemoveMessageFromScreen(TargetId);
        }

        private void btnCpyID_Click(object sender, EventArgs e) {
            Clipboard.SetText(TargetId.ToString());
            ChatDisplay.Instance.CloseMessageAction();
        }

        private void btnCopyText_Click(object sender, EventArgs e) {
            ChatDisplay.Instance.CopyMessageText(TargetId);
            ChatDisplay.Instance.CloseMessageAction();
        }
    }
}
