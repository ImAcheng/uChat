namespace uChat_Desktop.MainApp.Components {
    partial class MessageDisplayer {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing) {
            if (disposing && (components != null)) {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent() {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MessageDisplayer));
            panel1 = new Panel();
            panel2 = new Panel();
            imgAvatar = new PictureBox();
            lbMessage = new Label();
            panelNameTime = new Panel();
            lbTime = new Label();
            lbUsername = new Label();
            panel2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)imgAvatar).BeginInit();
            panelNameTime.SuspendLayout();
            SuspendLayout();
            // 
            // panel1
            // 
            panel1.Dock = DockStyle.Left;
            panel1.Location = new Point(45, 5);
            panel1.Name = "panel1";
            panel1.Size = new Size(2, 40);
            panel1.TabIndex = 2;
            // 
            // panel2
            // 
            panel2.Controls.Add(imgAvatar);
            panel2.Dock = DockStyle.Left;
            panel2.Location = new Point(5, 5);
            panel2.Name = "panel2";
            panel2.Size = new Size(40, 40);
            panel2.TabIndex = 4;
            // 
            // imgAvatar
            // 
            imgAvatar.Dock = DockStyle.Top;
            imgAvatar.Image = (Image)resources.GetObject("imgAvatar.Image");
            imgAvatar.Location = new Point(0, 0);
            imgAvatar.Name = "imgAvatar";
            imgAvatar.Size = new Size(40, 40);
            imgAvatar.SizeMode = PictureBoxSizeMode.Zoom;
            imgAvatar.TabIndex = 1;
            imgAvatar.TabStop = false;
            // 
            // lbMessage
            // 
            lbMessage.Dock = DockStyle.Fill;
            lbMessage.Location = new Point(47, 25);
            lbMessage.Name = "lbMessage";
            lbMessage.Size = new Size(548, 20);
            lbMessage.TabIndex = 5;
            lbMessage.Text = "Messages";
            lbMessage.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // panelNameTime
            // 
            panelNameTime.Controls.Add(lbTime);
            panelNameTime.Controls.Add(lbUsername);
            panelNameTime.Dock = DockStyle.Top;
            panelNameTime.Location = new Point(47, 5);
            panelNameTime.Name = "panelNameTime";
            panelNameTime.Size = new Size(548, 20);
            panelNameTime.TabIndex = 6;
            // 
            // lbTime
            // 
            lbTime.Dock = DockStyle.Fill;
            lbTime.Font = new Font("Microsoft JhengHei UI", 8.25F, FontStyle.Bold, GraphicsUnit.Point, 136);
            lbTime.ForeColor = Color.Silver;
            lbTime.Location = new Point(87, 0);
            lbTime.Margin = new Padding(5);
            lbTime.Name = "lbTime";
            lbTime.Size = new Size(461, 20);
            lbTime.TabIndex = 3;
            lbTime.Text = "2026-11-30 10:00";
            lbTime.TextAlign = ContentAlignment.BottomLeft;
            // 
            // lbUsername
            // 
            lbUsername.AutoSize = true;
            lbUsername.Dock = DockStyle.Left;
            lbUsername.Font = new Font("Microsoft JhengHei UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 136);
            lbUsername.ForeColor = Color.White;
            lbUsername.Location = new Point(0, 0);
            lbUsername.Margin = new Padding(5);
            lbUsername.Name = "lbUsername";
            lbUsername.Size = new Size(87, 20);
            lbUsername.TabIndex = 2;
            lbUsername.Text = "Username";
            // 
            // MessageDisplayer
            // 
            AutoScaleDimensions = new SizeF(10F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(64, 64, 64);
            Controls.Add(lbMessage);
            Controls.Add(panelNameTime);
            Controls.Add(panel1);
            Controls.Add(panel2);
            ForeColor = Color.White;
            Margin = new Padding(3, 30, 3, 30);
            Name = "MessageDisplayer";
            Padding = new Padding(5);
            Size = new Size(600, 50);
            Load += MessageDisplayer_Load;
            SizeChanged += MessageDisplayer_SizeChanged;
            panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)imgAvatar).EndInit();
            panelNameTime.ResumeLayout(false);
            panelNameTime.PerformLayout();
            ResumeLayout(false);
        }

        #endregion
        private Panel panel1;
        private Panel panel2;
        private PictureBox imgAvatar;
        private Label lbMessage;
        private Panel panelNameTime;
        private Label lbTime;
        private Label lbUsername;
    }
}
