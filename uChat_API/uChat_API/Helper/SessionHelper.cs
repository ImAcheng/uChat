using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using uChat_API.DbModel;

namespace uChat_API.Helper {
    public static class SessionHelper {
        /// <summary>
        /// Call this when login.
        /// It creates session for login.
        /// Return the session id if success, null if failed.
        /// </summary>
        public static async Task<Guid?> CreateSession(UChatDbContext db, Guid accountId) {
            LoginSession session = new() {
                LoginSessionId = Guid.NewGuid(),
                AccountId = accountId,
                CreatedDateTime = DateTimeOffset.UtcNow,
                LastRefreshTime = DateTimeOffset.UtcNow
            };

            try {
                await db.LoginSession.AddAsync(session);
                await db.SaveChangesAsync();
            }
            catch {
                return null;
            }

            return session.LoginSessionId;
        }

        /// <summary>
        /// Call this to check if target session is still available.
        /// </summary>
        public static async Task<bool> CheckSession(UChatDbContext db, Guid sessionId) {
            var session = await db.LoginSession
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.LoginSessionId == sessionId);

            if (session == null) {
                uPrint.Info(true, "Session not found");
                return false;
            }

            if (session.LastRefreshTime.AddMinutes(15) > DateTimeOffset.UtcNow &&
                session.CreatedDateTime.AddDays(1) > DateTimeOffset.UtcNow) return true;

            else {
                uPrint.Info(true, "Session expired");
                return false;
            }
        }

        /// <summary>
        /// Call this to refresh current session.
        /// </summary>
        public static async Task<bool> RefreshSession(UChatDbContext db, Guid sessionId) {
            var session = await db.LoginSession
                    .FirstOrDefaultAsync(x => x.LoginSessionId == sessionId);

            if (session == null) return false;

            bool chk = await CheckSession(db, sessionId);
            if (!chk) return false;

            try {
                session.LastRefreshTime = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
            }
            catch { return false; }

            return true;
        }
    }
}
