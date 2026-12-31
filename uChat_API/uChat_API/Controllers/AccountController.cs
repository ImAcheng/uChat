using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
using uChat_API.DbModel;
using uChat_API.Helper;

namespace uChat_API.Controllers {
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase {

        private readonly UChatDbContext _db;
        private readonly IWebHostEnvironment _env;

        public AccountController(UChatDbContext db, IWebHostEnvironment env) {
            this._db = db;
            this._env = env;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest data) {
            string username = data.username.Trim().ToLower();
            string password = data.password;

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
                return BadRequest(new { success = false, message = AccountMessage.EmptyData });

            Account? _account;

            try {
                _account = await _db.Account
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Email == username || x.Username == username);
            }
            catch {
                return StatusCode(503, new { success = false, message = "DB_DIED" });
            }

            if (_account == null)
                return NotFound(new { success = false, message = AccountMessage.AccountNotFound });

            if (!BCrypt.Net.BCrypt.Verify(password, _account.Password))
                return BadRequest(new { success = false, message = AccountMessage.IncorrectPassword });

            var sid = await SessionHelper.CreateSession(_db, _account.AccountId);

            if (sid == null) {
                uPrint.Error(true, "Failed to generate session id");
            }

            var _accDto = new AccountDTO(_account);
            return Ok(new { success = true, message = AccountMessage.Success, account = _accDto, sessionID = sid });
        }

        [HttpPost("d-login")]
        public async Task<IActionResult> DirectLogin([FromBody] DirectLoginRequest data) {
            // this doesn't need to provide any message (except for DB_DIED)
            // because this is mostly in background work.
            // (technically)

            if (string.IsNullOrWhiteSpace(data.password))
                return BadRequest(new { success = false, message = AccountMessage.EmptyData });

            Account? _account;

            try {
                _account = await _db.Account
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.AccountId == data.accountId);
            }
            catch {
                return StatusCode(503, new { success = false, message = "DB_DIED" });
            }

            if (_account == null)
                return NotFound(new { success = false, message = AccountMessage.AccountNotFound });

            if (!BCrypt.Net.BCrypt.Verify(data.password, _account.Password))
                return BadRequest(new { success = false, message = AccountMessage.IncorrectPassword });

            var sid = await SessionHelper.CreateSession(_db, _account.AccountId);

            if (sid == null) {
                uPrint.Error(true, "Failed to generate session id");
            }

            var _accDto = new AccountDTO(_account);
            return Ok(new { success = true, message = AccountMessage.Success, account = _accDto, sessionId = sid });
        }

        [HttpPost("create")]
        public async Task<IActionResult> CreateAccount([FromBody] CreateAccountRequest data) {
            Console.WriteLine($"[Debug] a client fetched account/create ({data.username})");

            string username = data.username.Trim().ToLower();
            string password = data.password;
            string? nickname = string.IsNullOrWhiteSpace(data.nickname) ? null : data.nickname;
            byte gender = data.genderCode;
            string usernamePattern = @"^[a-zA-Z0-9._]{2,}$";

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return BadRequest(new { success = false, message = AccountMessage.EmptyData });

            bool isExisted = await _db.Account
                .AsNoTracking()
                .AnyAsync(x => x.Username == username);

            if (isExisted)
                return BadRequest(new { success = false, message = AccountMessage.ExistedData });

            bool isUsernameValid = Regex.IsMatch(username, usernamePattern);
            if (!isUsernameValid)
                return BadRequest(new { success = false, message = AccountMessage.InvalidUsername });

            var newAcc = new Account() {
                AccountId = Guid.NewGuid(),
                Email = $"{username}@noemail.now",
                Username = username,
                Password = BCrypt.Net.BCrypt.HashPassword(password),
                Nickname = nickname,
                AccountBio = null,
                GenderCode = gender,
                CreateDateTime = DateTimeOffset.UtcNow
            };

            try {
                await _db.Database.BeginTransactionAsync();
                await _db.Account.AddAsync(newAcc);
                await _db.SaveChangesAsync();
            }
            catch (Exception ex) {
                await _db.Database.RollbackTransactionAsync();
                return BadRequest(new { success = false, message = $"Unexpected error occurred: {ex.Message}" });
            }

            await _db.Database.CommitTransactionAsync();

            var _accDto = new AccountDTO(newAcc);
            return Ok(new { success = true, message = AccountMessage.Success, account = _accDto });
        }

        /// <summary>
        /// An endpoint to check if one username is already existsed.
        /// </summary>
        [HttpPost("is-exists")]
        public async Task<IActionResult> CheckUsernameExisted([FromBody] string username) {
            bool isExisted = await _db.Account
                .AsNoTracking()
                .AnyAsync(x => x.Username == username);

            return Ok(isExisted);
        }

        [HttpGet("find/{keyword}/{self}")]
        public async Task<IActionResult> FindUsers([FromRoute] string keyword, [FromRoute] string self) {
            var _Result = await _db.Account
                .AsNoTracking()
                .Where(x => x.Username != self && x.Username.Contains(keyword.ToLowerInvariant()))
                .OrderByDescending(x => x.Username)
                .Select(x => new AccountDTO(x))
                .ToListAsync();

            return Ok(_Result);
        }
    }

    public class AccountMessage {
        public static string EmptyData = "EMPTY_DATA";
        public static string AccountNotFound = "ACC_NOT_FOUND";
        public static string IncorrectPassword = "PWD_FAIL";

        public static string InvalidEmail = "BAD_EMAIL";
        public static string ExistedData = "EXISTED_DATA";

        public static string Success = "OK";
        public static string InvalidUsername = "BAD_USERNAME";
    }

    public class LoginRequest {
        public string username { get; set; }
        public string password { get; set; }
    }

    public class CreateAccountRequest {
        public string username { get; set; }
        public string password { get; set; }
        public string? nickname { get; set; }
        public byte genderCode { get; set; }
    }

    public class DirectLoginRequest {
        public Guid accountId { get; set; }
        public string password { get; set; }
    }
}
