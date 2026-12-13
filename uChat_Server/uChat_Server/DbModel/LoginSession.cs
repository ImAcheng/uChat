namespace uChat_Server.DbModel {
    public class LoginSession {
        public Guid LoginSessionId { get; set; }
        public Guid AccountId { get; set; }
        public DateTimeOffset CreatedDateTime { get; set; }
        public DateTimeOffset LastRefreshTime { get; set; }

        public virtual Account Account { get; set; }
    }
}
