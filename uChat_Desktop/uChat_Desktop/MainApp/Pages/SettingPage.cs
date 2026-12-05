using AntdUI;
using uChat_Desktop.Service;

namespace uChat_Desktop.MainApp.Pages {
    public partial class SettingPage : UserControl {
        public SettingPage() {
            InitializeComponent();
        }

        private void SettingPage_Load(object sender, EventArgs e) {
            // nothing to do I think
        }

        private async void btnLogout_Click(object sender, EventArgs e) {
            // I didn't make question msg box prefab
            // TODO: make it
            var result = Modal
                .config(FormMain.instance, "uChat", "Sure to log out?", TType.Info)
                .SetOk("Log out")
                .SetCancel("Not now")
                .open();

            if (result != DialogResult.OK) return;

            await AccountService.Logout();

            FormBackground.Instance.RestartApp();
        }

        private void btnCloseThis_Click(object sender, EventArgs e) {
            FormMain.instance.CloseAppSetting();
        }
    }
}
