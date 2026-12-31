using AntdUI;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using uChat_Desktop.DataModel;
using uChat_Desktop.Lang;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using System.Net.WebSockets;
using uChat_Desktop.Extention;
using uChat_Desktop.Login;
using System.Security.Cryptography;

namespace uChat_Desktop.Service {
    public interface AccountService {
        public static AccountDTO? LoggedAccount = null;
        public static Guid? SessionId = null;

        private readonly static ISerializer _YamlSerializer =
                new SerializerBuilder()
                .WithNamingConvention(CamelCaseNamingConvention.Instance)
                .Build();

        private readonly static IDeserializer _YamlDeserializer = 
                new DeserializerBuilder()
                .WithNamingConvention(CamelCaseNamingConvention.Instance)
                .Build();

        /// <summary>
        ///     Check if there's a saved login.
        ///     Return false when no,
        ///     return true when yes and login works.
        ///     (Also processs login works.)
        /// </summary>
        public static async Task<bool> CheckSavedLogin() {
            string fp = FileService.MakePath("SavedLogin.yml");
            if (!FileService.ConfirmFile(fp)) {
                return false;
            }

            using var sr = new StreamReader(fp);
            string yaml = await sr.ReadToEndAsync();

            if (string.IsNullOrWhiteSpace(yaml))
                return false;

            var content = _YamlDeserializer.Deserialize<SavedAccount>(yaml);
            return await _DirectLogin(content);
        }

        public static async Task Logout() {
            LoggedAccount = null;
            string fp = FileService.GetPathOf(FileService.CommanPath.AccountConfig);

            if (File.Exists(fp)) {
                try {
                    using var sr = new StreamWriter(fp);
                    await sr.WriteAsync("");
                }
                catch (Exception ex) {
                    uDebugger.Print($"Exception(s) occurred while clearing account config.\n{ex.Message}");
                }
            }
        }

        public static string SHA256Hash(string rawString) {
            byte[] bytes = Encoding.UTF8.GetBytes(rawString);

            var strBuilder = new StringBuilder();
            using var sha256 = SHA256.Create();
            var data = sha256.ComputeHash(bytes);

            foreach (var b in data) {
                strBuilder.Append(b.ToString("x2"));
            }

            return strBuilder.ToString();
        }

        // APIs

        /// <summary>
        /// Try to login with username and password.
        /// This method checks almost any kinds of exception.
        /// return an AccountResult(bool success, string message, AccountDTO? account)
        /// </summary>
        public static async Task<AccountResult?> LoginTo(string username, string password) {
            password = SHA256Hash(password);

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)) {
                return new AccountResult() {
                    success = false,
                    message = Langs.uname_pwd_empty
                };
            }

            var rqContent = new {
                username,
                password
            };

            try {
                using var resp = await ApiService.ApiClient.PostAsJsonAsync("api/account/login", rqContent);

                var content = await resp.Content.ReadFromJsonAsync<AccountResult>();

                if (content == null || !content.success) {
                    Debug.WriteLine("[Debug] Login failed at data is null or not success.");
                    return new AccountResult() {
                        success = false,
                        message = _GetMessage(content?.message ?? null)
                    };
                }
                
                if (content.account == null) {
                    Debug.WriteLine("[Debug] Login failed at account is null.");

                    return new AccountResult() {
                        success = false,
                        message = Langs.data_failed
                    };
                }

                LoggedAccount = content.account;
                SessionId = content.SessionId;

                await _TrySaveAccount(new SavedAccount() { accountId = content.account.AccountId, password = password });

                return new AccountResult() {
                    success = content.success,
                    message = _GetMessage(content.message),
                    account = content.account
                };
            }
            catch (JsonException) {
                return new AccountResult() {
                    success = false,
                    message = Langs.data_failed
                };
            }
            catch (HttpRequestException) {
                return new AccountResult() {
                    success = false,
                    message = Langs.network_problem
                };
            }
        }

        /// <summary>
        ///     Call api to login with saved config.
        ///     This should be called when program start.
        /// </summary>
        private static async Task<bool> _DirectLogin(SavedAccount account) {
            try {
                using var resp = await ApiService.ApiClient.PostAsJsonAsync("api/account/d-login", account);
                var content = await resp.Content.ReadFromJsonAsync<AccountResult>();

                if (content == null || !content.success) {
                    return false;
                }

                LoggedAccount = content.account;
                SessionId = content.SessionId;

                MessageBox.Show(SessionId.ToString());

                return true;
            }
            catch (JsonException) {
                Debug.WriteLine("[Debug] Json failed");
                return false;
            }
            catch (HttpRequestException) {
                Debug.WriteLine("[Debug] Connection failed.");
                return false;
            }
        }

        /// <summary>
        ///     Call api to create an account.
        /// </summary>
        public static async Task<AccountResult?> CreateAccount(CreateAccountRequest rq) {
            try {
                using var resp = await ApiService.ApiClient.PostAsJsonAsync("api/account/create", rq);

                var content = await resp.Content.ReadFromJsonAsync<AccountResult>();

                if (content == null) return null;

                content.message = _GetMessage(content.message);
                return content;
            }
            catch (HttpRequestException) {
                uMessageBox.Show(
                    FormCreateAccount.Instance,
                    Langs.network_problem,
                    TType.Error);
                return null;
            }
        }

        /// <summary>
        /// Connect to api ws end point and update account's online status.
        /// Connection failed means internet problems occurred.
        /// </summary>
        public static async Task<bool> UpdateAccountOnlineStatus() {
            if (LoggedAccount == null || ApiService.AccountWebSocket == null) {
                return true;
            }

            var request = new AccountWSRequest() {
                AccountId = LoggedAccount.AccountId,
                SessionId = (Guid)SessionId!,
                RequestType = "online_update",
                RequestTime = DateTimeOffset.Now,
            };

            var json = JsonSerializer.Serialize(request);
            var bytes = Encoding.UTF8.GetBytes(json);

            try {
                await ApiService.AccountWebSocket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    true, CancellationToken.None
                );
            }
            catch (Exception ex) {
                uDebugger.Print($"Exception occurred at UpdateAccountOnlineStatus: {ex.Message}");
                return false;
            }

            return true;
        }

        public static async Task<List<AccountDTO>?> FindUsers(string keyword) {
            try {
                var resp = await ApiService.ApiClient.GetFromJsonAsync<List<AccountDTO>>($"api/account/find/{keyword.Trim()}/{LoggedAccount.Username}");
                return resp;
            }
            catch (HttpRequestException) {
                uMessageBox.Show(
                    FormCreateAccount.Instance,
                    Langs.network_problem,
                    TType.Error);
                return null;
            }
        }

        /// <summary>
        /// return a string gets from Langs.resx
        /// return the key itself when not found
        /// </summary>
        private static Dictionary<string, string> dict = new Dictionary<string, string>() {
            { "EMPTY_DATA", Langs.uname_pwd_empty },
            { "ACC_NOT_FOUND", Langs.acc_not_found },
            { "PWD_FAIL", Langs.pwd_failed },
            { "BAD_EMAIL", Langs.bad_email },
            { "EXISTED_DATA", Langs.acc_existed },
            { "OK", "OK" },
            { "BAD_USERNAME", Langs.bad_username }
        };

        private static string _GetMessage(string? key) {

            if (dict.TryGetValue(key, out var val))
                return val;

            return key;
        }

        private static async Task<bool> _TrySaveAccount(SavedAccount account) {
            if (account == null) return false;

            string yaml = _YamlSerializer.Serialize(account);

            string fp = FileService.MakePath("SavedLogin.yml");
            bool fileCheck = FileService.ConfirmFile(fp);

            if (!fileCheck) {
                Console.WriteLine("[Debug] Account config file was not existed. Auto created one.");
            }

            await File.WriteAllTextAsync(fp, yaml, Encoding.UTF8);

            return true;
        }
    }

    public class AccountResult {
        public bool success { get; set; }
        public string message { get; set; } = string.Empty;
        public AccountDTO? account { get; set; }
        public Guid? SessionId { get; set; }
    }

    public class CreateAccountRequest {
        public string username { get; set; }
        public string password { get; set; }
        public string? nickname { get; set; }
        public byte genderCode { get; set; }
    }

    public class SavedAccount {
        public Guid accountId { get; set; }
        public string password { get; set; } = string.Empty;
    }

    public class AccountWSRequest {
        public Guid AccountId { get; set; }
        public Guid SessionId { get; set; }
        public string RequestType { get; set; } = string.Empty;

        // use data below depends on what clients request
        public DateTimeOffset? RequestTime { get; set; }
    }
}
