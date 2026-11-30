namespace uChat_Desktop.MainApp.Pages {
    partial class SettingPage {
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
            lbAccountSection = new Label();
            panel1 = new AntdUI.Panel();
            pnAccSection = new Panel();
            btnLogout = new AntdUI.Button();
            pnTopSection = new Panel();
            lbTitle = new Label();
            btnCloseThis = new AntdUI.Button();
            panel1.SuspendLayout();
            pnAccSection.SuspendLayout();
            pnTopSection.SuspendLayout();
            SuspendLayout();
            // 
            // lbAccountSection
            // 
            lbAccountSection.Dock = DockStyle.Top;
            lbAccountSection.Font = new Font("Microsoft JhengHei UI", 14.25F, FontStyle.Bold, GraphicsUnit.Point, 136);
            lbAccountSection.Location = new Point(0, 63);
            lbAccountSection.Name = "lbAccountSection";
            lbAccountSection.Padding = new Padding(5, 2, 5, 2);
            lbAccountSection.Size = new Size(550, 40);
            lbAccountSection.TabIndex = 1;
            lbAccountSection.Text = "Account";
            lbAccountSection.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // panel1
            // 
            panel1.AutoScroll = true;
            panel1.Back = Color.FromArgb(68, 68, 68);
            panel1.Controls.Add(pnAccSection);
            panel1.Controls.Add(lbAccountSection);
            panel1.Controls.Add(pnTopSection);
            panel1.Dock = DockStyle.Fill;
            panel1.Location = new Point(150, 0);
            panel1.Name = "panel1";
            panel1.Size = new Size(550, 495);
            panel1.TabIndex = 1;
            panel1.Text = "panel1";
            // 
            // pnAccSection
            // 
            pnAccSection.Controls.Add(btnLogout);
            pnAccSection.Dock = DockStyle.Top;
            pnAccSection.Location = new Point(0, 103);
            pnAccSection.Name = "pnAccSection";
            pnAccSection.Padding = new Padding(10, 0, 10, 0);
            pnAccSection.Size = new Size(550, 100);
            pnAccSection.TabIndex = 2;
            // 
            // btnLogout
            // 
            btnLogout.DefaultBack = Color.Red;
            btnLogout.ForeColor = Color.White;
            btnLogout.Location = new Point(13, 3);
            btnLogout.Name = "btnLogout";
            btnLogout.Size = new Size(150, 50);
            btnLogout.TabIndex = 0;
            btnLogout.Text = "Logout";
            btnLogout.Click += btnLogout_Click;
            // 
            // pnTopSection
            // 
            pnTopSection.Controls.Add(lbTitle);
            pnTopSection.Dock = DockStyle.Top;
            pnTopSection.Location = new Point(0, 0);
            pnTopSection.Name = "pnTopSection";
            pnTopSection.Size = new Size(550, 63);
            pnTopSection.TabIndex = 3;
            // 
            // lbTitle
            // 
            lbTitle.Dock = DockStyle.Left;
            lbTitle.Font = new Font("Microsoft JhengHei UI", 15.75F, FontStyle.Bold, GraphicsUnit.Point, 136);
            lbTitle.Location = new Point(0, 0);
            lbTitle.Name = "lbTitle";
            lbTitle.Padding = new Padding(0, 0, 0, 5);
            lbTitle.Size = new Size(550, 63);
            lbTitle.TabIndex = 1;
            lbTitle.Text = "Settings";
            lbTitle.TextAlign = ContentAlignment.BottomLeft;
            // 
            // btnCloseThis
            // 
            btnCloseThis.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnCloseThis.DefaultBack = Color.FromArgb(68, 68, 68);
            btnCloseThis.ForeColor = Color.White;
            btnCloseThis.IconSvg = "CloseOutlined";
            btnCloseThis.Location = new Point(797, 3);
            btnCloseThis.Name = "btnCloseThis";
            btnCloseThis.Size = new Size(50, 50);
            btnCloseThis.TabIndex = 2;
            btnCloseThis.Click += btnCloseThis_Click;
            // 
            // SettingPage
            // 
            AutoScaleDimensions = new SizeF(10F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(68, 68, 68);
            Controls.Add(btnCloseThis);
            Controls.Add(panel1);
            ForeColor = Color.White;
            Name = "SettingPage";
            Padding = new Padding(150, 0, 150, 20);
            Size = new Size(850, 515);
            Load += SettingPage_Load;
            panel1.ResumeLayout(false);
            pnAccSection.ResumeLayout(false);
            pnTopSection.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion
        private Label lbAccountSection;
        private AntdUI.Panel panel1;
        private Panel pnAccSection;
        private AntdUI.Button btnLogout;
        private Panel pnTopSection;
        private Label lbTitle;
        private AntdUI.Button btnCloseThis;
    }
}
