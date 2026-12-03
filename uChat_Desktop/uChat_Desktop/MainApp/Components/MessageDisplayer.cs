using uChat_Desktop.Extention;
using uChat_Desktop.MainApp.Grid;
using uChat_Desktop.Service;

namespace uChat_Desktop.MainApp.Components {
    public partial class MessageDisplayer : UserControl {
        public Guid MessageId;
        public Guid SenderId;
        public string Username;
        public DateTimeOffset SendTime;
        public bool UseContinue;             // to represent it's the first text in one message section or not
        public string? Text;
        public List<Bitmap>? Images;
        private bool _InBuffer;
        public readonly int ObjectIndex;    // represent it's index listed in view

        #region color board
        private static readonly Color _NormalColor = Color.White;
        private static readonly Color _InBufColor = Color.Gray;
        private static readonly Color _FailedColor = Color.Red;
        private static readonly Color _HoverBack = Color.FromArgb(72, 72, 72);
        private static readonly Color _DefaultBack = Color.FromArgb(64, 64, 64);
        #endregion

        public MessageDisplayer(Guid messageId, Guid senderId, string username, DateTimeOffset sendTime,
                                bool useContinue, int objIndex, string? text = null, List<Bitmap>? images = null,
                                bool inBuffer = false) {

            InitializeComponent();

            MessageId = messageId;
            SenderId = senderId;
            Username = username;
            SendTime = sendTime;
            UseContinue = useContinue;
            Text = text;
            // _Image = images;
            _InBuffer = inBuffer;

            ObjectIndex = objIndex;
        }

        private void MessageDisplayer_Load(object sender, EventArgs e) {
            try {
                lbUsername.Text = Username;
                lbMessage.Text = Text;
                lbTime.Text = SendTime.ToFormat();
            }
            catch {
                UpdateText("Unable to load this message");
                SetSendingStatus(false);
            }

            if (_InBuffer) lbMessage.ForeColor = _InBufColor;
            SetContinueTo(UseContinue);

            // events
            this.MouseUp += (e, v) => {
                if (v.Button == MouseButtons.Right)
                    ChatDisplay.Instance.ShowMessageAction(MessageId!, SenderId);

                if (v.Button == MouseButtons.Left)
                    ChatDisplay.Instance.CloseMessageAction();
            };

            _AddEvent(this.Controls);
        }

        public void SetContinueTo(bool? useContinue = null) {
            UseContinue = useContinue == null ? !UseContinue : (bool)useContinue;

            panelNameTime.Visible = !UseContinue;
            imgAvatar.Visible = !UseContinue;

            UpdateHeight();
        }

        public void UpdateText(string text) {
            Text = text;
            lbMessage.Text = text;
            UpdateHeight();
        }

        public int MakeInvisible() {
            this.Hide();
            return ObjectIndex;
        }

        public void SetSendingStatus(bool isSuccess, bool inBuffer = false) {
            _InBuffer = inBuffer;
            lbMessage.ForeColor = inBuffer ? _InBufColor : 
                                  isSuccess ? _NormalColor : _FailedColor;
        }

        bool isUpdatingHeight = false;
        public void UpdateHeight() {
            UpdateControlHeight();
        }

        private void UpdateControlHeight() {
            int padding = Padding.Top + Padding.Bottom;
            int usernameHeight = lbUsername.PreferredHeight;
            int textHeight = CalculateTextBoxHeight(lbMessage);
            int totalHeight = textHeight;
            if (!UseContinue) totalHeight += usernameHeight;
            Height = UseContinue ? totalHeight + padding : Math.Max(totalHeight + padding, this.Height);
        }

        private int CalculateTextBoxHeight(Label textBox) {
            int width = textBox.ClientSize.Width;

            if (width <= 0)
                return textBox.Height;

            TextFormatFlags flags =
                TextFormatFlags.WordBreak |
                TextFormatFlags.TextBoxControl |
                TextFormatFlags.NoPadding;

            Size textSize = TextRenderer.MeasureText(
                textBox.Text.Length == 0 ? " " : textBox.Text,
                textBox.Font,
                new Size(width, int.MaxValue),
                flags
            );

            return textSize.Height;
        }

        private void MessageDisplayer_SizeChanged(object sender, EventArgs e) {
            if (isUpdatingHeight) return;
            UpdateHeight();
            isUpdatingHeight = false;
        }

        public bool HighLighted = false;
        public void SetHighlight() {
            HighLighted = true;
            this.BackColor = _HoverBack;
            lbMessage.BackColor = _HoverBack;
        }

        public void SetDefault() {
            HighLighted = false;
            this.BackColor = _DefaultBack;
            lbMessage.BackColor = _DefaultBack;
        }

        private void _AddEvent(ControlCollection controls) {
            foreach (Control ctrl in controls) {
                ctrl.MouseUp += (e, v) => {
                    if (v.Button == MouseButtons.Right)
                        ChatDisplay.Instance.ShowMessageAction(MessageId!, SenderId);

                    if (v.Button == MouseButtons.Left)
                        ChatDisplay.Instance.CloseMessageAction();
                };

                _AddEvent(ctrl.Controls);
            }
        }
    }
}
