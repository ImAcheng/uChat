namespace uChat_Desktop.MainApp.Components {
    partial class MessageAction {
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
            pnBack = new AntdUI.Panel();
            btnCpyID = new AntdUI.Button();
            btnDelete = new AntdUI.Button();
            btnEdit = new AntdUI.Button();
            btnReply = new AntdUI.Button();
            btnCopyText = new AntdUI.Button();
            pnBack.SuspendLayout();
            SuspendLayout();
            // 
            // pnBack
            // 
            pnBack.Back = Color.FromArgb(60, 60, 60);
            pnBack.BorderWidth = 1F;
            pnBack.Controls.Add(btnCpyID);
            pnBack.Controls.Add(btnCopyText);
            pnBack.Controls.Add(btnDelete);
            pnBack.Controls.Add(btnEdit);
            pnBack.Controls.Add(btnReply);
            pnBack.Dock = DockStyle.Fill;
            pnBack.Location = new Point(0, 0);
            pnBack.Name = "pnBack";
            pnBack.Padding = new Padding(5);
            pnBack.ShadowColor = Color.Black;
            pnBack.Size = new Size(200, 350);
            pnBack.TabIndex = 0;
            // 
            // btnCpyID
            // 
            btnCpyID.DefaultBack = Color.FromArgb(60, 60, 60);
            btnCpyID.Dock = DockStyle.Top;
            btnCpyID.Font = new Font("Microsoft JhengHei UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 136);
            btnCpyID.ForeColor = Color.White;
            btnCpyID.IconSvg = "InfoCircleOutlined";
            btnCpyID.Location = new Point(6, 206);
            btnCpyID.Name = "btnCpyID";
            btnCpyID.Size = new Size(188, 50);
            btnCpyID.TabIndex = 3;
            btnCpyID.Text = "Copy Message ID";
            btnCpyID.Click += btnCpyID_Click;
            // 
            // btnDelete
            // 
            btnDelete.DefaultBack = Color.FromArgb(60, 60, 60);
            btnDelete.Dock = DockStyle.Top;
            btnDelete.Font = new Font("Microsoft JhengHei UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 136);
            btnDelete.ForeColor = Color.Red;
            btnDelete.IconSvg = "DeleteOutlined";
            btnDelete.Location = new Point(6, 106);
            btnDelete.Name = "btnDelete";
            btnDelete.Size = new Size(188, 50);
            btnDelete.TabIndex = 2;
            btnDelete.Text = "Delete";
            btnDelete.Click += btnDelete_Click;
            // 
            // btnEdit
            // 
            btnEdit.DefaultBack = Color.FromArgb(60, 60, 60);
            btnEdit.Dock = DockStyle.Top;
            btnEdit.Font = new Font("Microsoft JhengHei UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 136);
            btnEdit.ForeColor = Color.White;
            btnEdit.IconSvg = "EditOutlined";
            btnEdit.Location = new Point(6, 56);
            btnEdit.Name = "btnEdit";
            btnEdit.Size = new Size(188, 50);
            btnEdit.TabIndex = 1;
            btnEdit.Text = "Edit";
            btnEdit.Click += btnEdit_Click;
            // 
            // btnReply
            // 
            btnReply.DefaultBack = Color.FromArgb(60, 60, 60);
            btnReply.Dock = DockStyle.Top;
            btnReply.Font = new Font("Microsoft JhengHei UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 136);
            btnReply.ForeColor = Color.White;
            btnReply.IconSvg = "SwapRightOutlined";
            btnReply.Location = new Point(6, 6);
            btnReply.Name = "btnReply";
            btnReply.Size = new Size(188, 50);
            btnReply.TabIndex = 0;
            btnReply.Text = "Reply";
            btnReply.Click += btnReply_Click;
            // 
            // btnCopyText
            // 
            btnCopyText.DefaultBack = Color.FromArgb(60, 60, 60);
            btnCopyText.Dock = DockStyle.Top;
            btnCopyText.Font = new Font("Microsoft JhengHei UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 136);
            btnCopyText.ForeColor = Color.White;
            btnCopyText.IconSvg = "CopyOutlined";
            btnCopyText.Location = new Point(6, 156);
            btnCopyText.Name = "btnCopyText";
            btnCopyText.Size = new Size(188, 50);
            btnCopyText.TabIndex = 4;
            btnCopyText.Text = "Copy Text";
            btnCopyText.Click += btnCopyText_Click;
            // 
            // MessageAction
            // 
            AutoScaleDimensions = new SizeF(10F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.Transparent;
            Controls.Add(pnBack);
            Name = "MessageAction";
            Size = new Size(200, 350);
            Load += MessageAction_Load;
            pnBack.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private AntdUI.Panel pnBack;
        private AntdUI.Button btnReply;
        private AntdUI.Button btnEdit;
        private AntdUI.Button btnDelete;
        private AntdUI.Button btnCpyID;
        private AntdUI.Button btnCopyText;
    }
}
