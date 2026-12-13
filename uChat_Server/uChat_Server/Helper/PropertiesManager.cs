namespace uChat_Server.Helper {
    public class PropertiesManager {
        public string FilePath = string.Empty;
        public Dictionary<string, string> Properties = new();

        public PropertiesManager(string filePath) {
            FilePath = filePath;
        }

        // properties data
        private readonly HashSet<(string Key, string Value)> _DefaultContext = new HashSet<(string, string)>() {
            ( "targetIp", "0.0.0.0" ),
            ( "port", "1213" ),
            ( "dbDataSource", "." ),
            ( "dbIntegratedSecurity", "True" ),
            ( "dbEncrypt", "True" ),
            ( "dbTrustServerCertificate", "True" ),
            ( "dbName", "uChat" )
        };

        /// <summary>
        /// Check if the target file is in correct format.
        /// </summary>
        /// <returns></returns>
        public async Task<PropertiesManagerResult> Verify() {
            try {
                if (!File.Exists(FilePath)) {
                    var _cdr = await CreateDefault();

                    if (!_cdr.Success) {
                        return new(false, _cdr.Message);
                    }
                }

                using var sr = new StreamReader(FilePath);
                var ctx = await sr.ReadToEndAsync();
                var data = ctx.Split('\n')
                    .Select(x => x.TrimEnd('\r'))
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x.Split('=', 2))
                    .ToDictionary(x => x[0], x => x[1]);

                // check if both side's len & key matched
                bool vrfy = data.Keys.Count == _DefaultContext.Count && 
                    _DefaultContext.Select(x => x.Key).ToHashSet().SetEquals(data.Keys);

                if (vrfy) {
                    Properties = data;
                    return new(true);
                }
                else {
                    var cdResult = await CreateDefault();
                    return new(cdResult.Success, cdResult.Message);
                }
            }
            catch (IOException) {
                return new(false, "Cannot read target file");
            }
            catch (Exception ex) {
                return new(false, $"Unexpected error occurred: {ex.Message}");
            }
        }

        private async Task<PropertiesManagerResult> CreateDefault() {
            try {
                var parent = Path.GetDirectoryName(FilePath);
                if (!Directory.Exists(parent)) {
                    Directory.CreateDirectory(parent!);
                }

                File.Create(FilePath).Close();
                using var sw = new StreamWriter(FilePath);

                var ctx = string.Join("\n", _DefaultContext.Select(x => $"{x.Key}={x.Value}"));

                await sw.WriteAsync(ctx);

                Properties = _DefaultContext.ToDictionary();

                return new(true);
            }
            catch (Exception ex) {
                return new(false, $"Failed to create properties file: {ex.Message}");
            }
        }

        public string? Get(string key) {
            Properties.TryGetValue(key, out var val);
            return val;
        }
    }

    public class PropertiesManagerResult {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;

        public PropertiesManagerResult(bool success, string message = "") {
            Success = success;
            Message = message;
        }
    }
}
