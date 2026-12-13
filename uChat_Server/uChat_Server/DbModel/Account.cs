using System.ComponentModel.DataAnnotations.Schema;

namespace uChat_Server.DbModel {
    public class Account {
        public Guid AccountId { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long AccountNo { get; set; }
        public string? Email { get; set; } // alr, it's totally abandoned
        public string Username { get; set; } // I don't think this can be empty str
        public string Password { get; set; } // I don't think this can be empty str, either
        public string? Nickname { get; set; } = string.Empty;
        public string? AccountBio { get; set; } = string.Empty;
        public byte GenderCode { get; set; }
        public DateTimeOffset CreateDateTime { get; set; }
        public DateTimeOffset? UpdateDateTime { get; set; }
        public DateTimeOffset? LastOnlineDateTime { get; set; }

        // foreign key
        public virtual StaffAccount? StaffAccount { get; set; }
    }

    public class AccountDTO {
        public Guid AccountId { get; set; }
        public long AccountNo { get; set; }
        public string Username { get; set; }
        public string? Nickname { get; set; }

        public AccountDTO(Account _acc) {
            AccountId = _acc.AccountId;
            AccountNo = _acc.AccountNo;
            Nickname = _acc.Nickname;
            Username = _acc.Username;
        }
    }
}
