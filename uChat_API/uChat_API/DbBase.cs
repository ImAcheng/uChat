using Microsoft.Data.SqlClient;
using uChat_API.Helper;

namespace uChat_API {
    // I create this file bcuz I don't know what user will do to my program :D
    internal static class DbBase {

        private readonly static string _TableDataCmd =
            """
            create table Account (
                AccountId uniqueidentifier not null primary key,
                AccountNo bigint identity(1, 1) not null,
                Email nvarchar(255) not null unique,
                Username nvarchar(63) not null unique,
                Password nvarchar(511) not null,
                Nickname nvarchar(127) null,
                AccountBio nvarchar(255) null,
                GenderCode tinyint not null,
                CreateDateTime datetimeoffset not null,
                UpdateDateTime datetimeoffset null,
                LastOnlineDateTime datetimeoffset null,
                constraint CK_EmailFormat
                check (Email <> N'' and 
                    Email collate Latin1_General_100_BIN2 like N'%_@_%._%' and
                    Email is not null),
                constraint CK_GenderCode
                check (GenderCode in (0, 1, 2, 3))
            );

            create table StaffAccount (
                StaffAccountId uniqueidentifier not null primary key,
                AccountId uniqueidentifier not null foreign key references Account(AccountId),
                PermissionLevel tinyint not null check (PermissionLevel in (0, 1, 2, 3)),
                CreateDateTime datetimeoffset not null,
                UpdateDateTime datetimeoffset null
            );

            create table FileData (
                FileDataId uniqueidentifier not null primary key,
                FileType tinyint not null,
                FileName nvarchar(255) not null default N'untitled',
                FileExtention nvarchar(63) null,
                MimeType nvarchar(63) null,
                CreateDateTime datetimeoffset not null,
                UpdateDateTime datetimeoffset
            );

            create table ServerGroup (
                ServerGroupId uniqueidentifier not null primary key,
                ServerGroupNo bigint not null identity(1, 1),
                ServerName nvarchar(63) not null,
                ServerAvatarId uniqueidentifier foreign key references FileData(FileDataId),
                CreateDateTime datetimeoffset not null,
                UpdateDateTime datetimeoffset
            );

            create table ChatRoom (
                ChatRoomId uniqueidentifier not null primary key,
                ChatRoomType tinyint not null,	-- 0: one-to-one chat, 1: normal group chat, 2: server-affiliated chat
                ServerGroupId uniqueidentifier foreign key references ServerGroup(ServerGroupId),
                ChatName nvarchar(63),
                CreateDateTime datetimeoffset not null,
                UpdateDateTime datetimeoffset
            );

            create table ChatRoomMember (
                ChatRoomMemberId uniqueidentifier not null primary key,
                AccountId uniqueidentifier not null foreign key references Account(AccountId),
                ChatRoomId uniqueidentifier not null foreign key references ChatRoom(ChatRoomId),
                Nickname nvarchar(63),
                CreateDateTime datetimeoffset not null,
                UpdateDateTime datetimeoffset,
                unique (AccountId, ChatRoomId)
            );

            create table ServerMember (
                ServerMemberId uniqueidentifier not null primary key,
                AccountId uniqueidentifier not null foreign key references Account(AccountId),
                ServerGroupId uniqueidentifier not null foreign key references ServerGroup(ServerGroupId),
                Nickname nvarchar(63),
                CreateDateTime datetimeoffset not null,
                UpdateDateTime datetimeoffset,
                unique (AccountId, ServerGroupId)
            );

            create table ChatMessage (
                ChatMessageId uniqueidentifier not null primary key,
                ChatMessageNo bigint not null identity(1, 1),
                AffiliatedType tinyint not null,
                ChatRoomId uniqueidentifier not null foreign key references ChatRoom(ChatRoomId),
                ServerGroupId uniqueidentifier foreign key references ServerGroup(ServerGroupId),
                ServerMemberId uniqueidentifier foreign key references ServerMember(ServerMemberId),
                ChatRoomMemberId uniqueidentifier foreign key references ChatRoomMember(ChatRoomMemberId),
                TextContent nvarchar(1001) null,
                ModifyStatus tinyint not null default 0,
                RepliedMessageId uniqueidentifier null foreign key references ChatMessage(ChatMessageId),
                CreateDateTime datetimeoffset not null,
                UpdateDateTime datetimeoffset
            );

            create table ChatMessageAttachment (
                ChatMessageAttachmentId uniqueidentifier not null primary key,
                FileDataId uniqueidentifier not null foreign key references FileData(FileDataId),
                ChatMessageId uniqueidentifier not null foreign key references ChatMessage(ChatMessageId),
                ModifyStatus tinyint not null default 0,
                CreateDateTime datetimeoffset not null,
                UpdateDateTime datetimeoffset
            );

            create table Friend (
                FriendId uniqueidentifier not null primary key,
                AccountId uniqueidentifier not null foreign key references Account(AccountId),
                FriendAccountId uniqueidentifier not null foreign key references Account(AccountId),
                Type tinyint not null default 0,
                Status tinyint not null default 0,
                CreateDateTime datetimeoffset not null,
                UpdateDateTime datetimeoffset
            );

            create table LoginSession (
            	LoginSessionId uniqueidentifier not null primary key default NEWID(),
            	AccountId uniqueidentifier not null foreign key references Account(AccountId),
            	CreatedDateTime datetimeoffset not null,
            	LastRefreshTime datetimeoffset not null
            )
            """;

        private static readonly List<string> _AllTables = new() {
            "Account",
            "StaffAccount",
            "FileData",
            "ServerGroup",
            "ChatRoom",
            "ChatRoomMember",
            "ServerMember",
            "ChatMessage",
            "ChatMessageAttachment",
            "Friend",
            "LoginSession"
        };

        private static readonly List<TableColumns> _AllColumns = new() {
            // Account
            new("Account", "AccountId", "uniqueidentifier not null primary key"),
            new("Account", "AccountNo", "bigint identity(1, 1) not null"),
            new("Account", "Email", "nvarchar(255) not null unique"),
            new("Account", "Username", "nvarchar(63) not null unique"),
            new("Account", "Password", "nvarchar(511) not null"),
            new("Account", "Nickname", "nvarchar(127) null"),
            new("Account", "AccountBio", "nvarchar(255) null"),
            new("Account", "GenderCode", "tinyint not null"),
            new("Account", "CreateDateTime", "datetimeoffset not null"),
            new("Account", "UpdateDateTime", "datetimeoffset null"),
            new("Account", "LastOnlineDateTime", "datetimeoffset null"),

            // StaffAccount
            new("StaffAccount", "StaffAccountId", "uniqueidentifier not null primary key"),
            new("StaffAccount", "AccountId", "uniqueidentifier not null foreign key references Account(AccountId)"),
            new("StaffAccount", "PermissionLevel", "tinyint not null check (PermissionLevel in (0, 1, 2, 3))"),
            new("StaffAccount", "CreateDateTime", "datetimeoffset not null"),
            new("StaffAccount", "UpdateDateTime", "datetimeoffset null"),

            // FileData
            new("FileData", "FileDataId", "uniqueidentifier not null primary key"),
            new("FileData", "FileType", "tinyint not null"),
            new("FileData", "FileName", "nvarchar(255) not null default N'untitled'"),
            new("FileData", "FileExtention", "nvarchar(63) null"),
            new("FileData", "MimeType", "nvarchar(63) null"),
            new("FileData", "CreateDateTime", "datetimeoffset not null"),
            new("FileData", "UpdateDateTime", "datetimeoffset null"),

            // ServerGroup
            new("ServerGroup", "ServerGroupId", "uniqueidentifier not null primary key"),
            new("ServerGroup", "ServerGroupNo", "bigint not null identity(1, 1)"),
            new("ServerGroup", "ServerName", "nvarchar(63) not null"),
            new("ServerGroup", "ServerAvatarId", "uniqueidentifier null foreign key references FileData(FileDataId)"),
            new("ServerGroup", "CreateDateTime", "datetimeoffset not null"),
            new("ServerGroup", "UpdateDateTime", "datetimeoffset null"),

            // ChatRoom
            new("ChatRoom", "ChatRoomId", "uniqueidentifier not null primary key"),
            new("ChatRoom", "ChatRoomType", "tinyint not null"),
            new("ChatRoom", "ServerGroupId", "uniqueidentifier null foreign key references ServerGroup(ServerGroupId)"),
            new("ChatRoom", "ChatName", "nvarchar(63) null"),
            new("ChatRoom", "CreateDateTime", "datetimeoffset not null"),
            new("ChatRoom", "UpdateDateTime", "datetimeoffset null"),

            // ChatRoomMember
            new("ChatRoomMember", "ChatRoomMemberId", "uniqueidentifier not null primary key"),
            new("ChatRoomMember", "AccountId", "uniqueidentifier not null foreign key references Account(AccountId)"),
            new("ChatRoomMember", "ChatRoomId", "uniqueidentifier not null foreign key references ChatRoom(ChatRoomId)"),
            new("ChatRoomMember", "Nickname", "nvarchar(63) null"),
            new("ChatRoomMember", "CreateDateTime", "datetimeoffset not null"),
            new("ChatRoomMember", "UpdateDateTime", "datetimeoffset null"),

            // ServerMember
            new("ServerMember", "ServerMemberId", "uniqueidentifier not null primary key"),
            new("ServerMember", "AccountId", "uniqueidentifier not null foreign key references Account(AccountId)"),
            new("ServerMember", "ServerGroupId", "uniqueidentifier not null foreign key references ServerGroup(ServerGroupId)"),
            new("ServerMember", "Nickname", "nvarchar(63) null"),
            new("ServerMember", "CreateDateTime", "datetimeoffset not null"),
            new("ServerMember", "UpdateDateTime", "datetimeoffset null"),

            // ChatMessage
            new("ChatMessage", "ChatMessageId", "uniqueidentifier not null primary key"),
            new("ChatMessage", "ChatMessageNo", "bigint not null identity(1, 1)"),
            new("ChatMessage", "AffiliatedType", "tinyint not null"),
            new("ChatMessage", "ChatRoomId", "uniqueidentifier not null foreign key references ChatRoom(ChatRoomId)"),
            new("ChatMessage", "ServerGroupId", "uniqueidentifier null foreign key references ServerGroup(ServerGroupId)"),
            new("ChatMessage", "ServerMemberId", "uniqueidentifier null foreign key references ServerMember(ServerMemberId)"),
            new("ChatMessage", "ChatRoomMemberId", "uniqueidentifier null foreign key references ChatRoomMember(ChatRoomMemberId)"),
            new("ChatMessage", "TextContent", "nvarchar(1001) null"),
            new("ChatMessage", "ModifyStatus", "tinyint not null default 0"),
            new("ChatMessage", "RepliedMessageId", "uniqueidentifier null foreign key references ChatMessage(ChatMessageId)"),
            new("ChatMessage", "CreateDateTime", "datetimeoffset not null"),
            new("ChatMessage", "UpdateDateTime", "datetimeoffset null"),

            // ChatMessageAttachment
            new("ChatMessageAttachment", "ChatMessageAttachmentId", "uniqueidentifier not null primary key"),
            new("ChatMessageAttachment", "FileDataId", "uniqueidentifier not null foreign key references FileData(FileDataId)"),
            new("ChatMessageAttachment", "ChatMessageId", "uniqueidentifier not null foreign key references ChatMessage(ChatMessageId)"),
            new("ChatMessageAttachment", "ModifyStatus", "tinyint not null default 0"),
            new("ChatMessageAttachment", "CreateDateTime", "datetimeoffset not null"),
            new("ChatMessageAttachment", "UpdateDateTime", "datetimeoffset null"),

            // Friend
            new("Friend", "FriendId", "uniqueidentifier not null primary key"),
            new("Friend", "AccountId", "uniqueidentifier not null foreign key references Account(AccountId)"),
            new("Friend", "FriendAccountId", "uniqueidentifier not null foreign key references Account(AccountId)"),
            new("Friend", "Type", "tinyint not null default 0"),
            new("Friend", "Status", "tinyint not null default 0"),
            new("Friend", "CreateDateTime", "datetimeoffset not null"),
            new("Friend", "UpdateDateTime", "datetimeoffset null"),

            // LoginSession
            new TableColumns("LoginSession", "LoginSessionId", "uniqueidentifier not null primary key default NEWID()"),
            new TableColumns("LoginSession", "AccountId", "uniqueidentifier not null foreign key references Account(AccountId)"),
            new TableColumns("LoginSession", "CreatedDateTime", "datetimeoffset not null"),
            new TableColumns("LoginSession", "LastRefreshTime", "datetimeoffset not null")
        };

        private static readonly List<TableConstraints> _AllConstraints = new() {
            new("Account", "CK_EmailFormat", """
                check (
                    Email <> N'' and
                    Email collate Latin1_General_100_BIN2 like N'%_@_%._%' and
                    Email is not null
                )
                """),

            new("Account", "CK_GenderCode",
                "check (GenderCode in (0, 1, 2, 3))"),

            new("ChatRoomMember", "UQ_ChatRoomMember_AccountId_ChatRoomId",
                "unique (AccountId, ChatRoomId)"),

            new("ServerMember", "UQ_ServerMember_AccountId_ServerGroupId",
                "unique (AccountId, ServerGroupId)")
        };

        /// <summary>
        /// Old verification which only create database.
        /// </summary>
        public static bool TryCreateDb(string connStr, string dbName) {
            try {
                using var sqlConn = new SqlConnection(connStr);
                sqlConn.Open();

                string acutalCmd = $"create database {dbName};" + 
                                   $"use {dbName};" + 
                                   _TableDataCmd;

                foreach (string cmd in acutalCmd.Split(";")) {
                    if (string.IsNullOrWhiteSpace(cmd)) continue;
                    using var sqlCmd = new SqlCommand(cmd, sqlConn);
                    sqlCmd.ExecuteNonQuery();
                }

                sqlConn.Close();
            }
            catch (Exception ex) {
                uPrint.Error(true, ex.Message);
                return false; 
            }

            return true;
        }

        /// <summary>
        /// Automatically verify if the current database contained all tables / columns.
        /// If lost, auto create / add them.
        /// </summary>
        public static bool VerifyDatabase(string connStr, string dbName) {
            string stage = "Initialization";

            try {
                var builder = new SqlConnectionStringBuilder(connStr);

                // Escape database identifier
                string dbIdentifier = $"[{dbName.Replace("]", "]]")}]";

                // Connect to master
                builder.InitialCatalog = "master";

                stage = "Checking database";

                using (var masterConn = new SqlConnection(builder.ConnectionString)) {
                    masterConn.Open();

                    using var cmd = new SqlCommand(
                        "SELECT DB_ID(@dbName)", masterConn);

                    cmd.Parameters.AddWithValue("@dbName", dbName);

                    var result = cmd.ExecuteScalar();

                    if (result == null || result == DBNull.Value) {
                        stage = "Creating database";

                        using var createCmd = new SqlCommand(
                            $"CREATE DATABASE {dbIdentifier}", masterConn);

                        createCmd.ExecuteNonQuery();

                        uPrint.Info(true, "Database created successfully.");
                    }
                    else {
                        uPrint.Info(true, "Database exists. Verifying content.");
                    }
                }

                // Connect to target database
                builder.InitialCatalog = dbName;

                stage = "Opening database connection";

                using var sqlConn = new SqlConnection(builder.ConnectionString);
                sqlConn.Open();

                using var transaction = sqlConn.BeginTransaction();

                // Execute SQL within transaction
                void Execute(string sql) {
                    using var cmd = new SqlCommand(sql, sqlConn, transaction);

                    try {
                        cmd.ExecuteNonQuery();
                    }
                    catch (SqlException) {
                        uPrint.Error(true, $"Failed to execute SQL:\n{sql}");
                        throw;
                    }
                }

                // Verify tables
                foreach (var table in _AllTables) {
                    stage = $"Verifying table: {table}";

                    var columns = _AllColumns
                        .Where(x => x.Table == table)
                        .Select(x => $"[{x.Column}] {x.Definition}");

                    string definition = string.Join(",\n", columns);

                    Execute($"""
                        IF OBJECT_ID(N'dbo.{table}', N'U') IS NULL
                        BEGIN
                            CREATE TABLE [dbo].[{table}] (
                                {definition}
                            );
                        END;
                        """);
                }

                // Verify columns
                foreach (var data in _AllColumns) {
                    stage = $"Verifying column: {data.Table}.{data.Column}";

                    Execute($"""
                        IF COL_LENGTH(N'dbo.{data.Table}', N'{data.Column}') IS NULL
                        BEGIN
                            ALTER TABLE [dbo].[{data.Table}]
                            ADD [{data.Column}] {data.Definition};
                        END;
                        """);
                }

                // Verify constraints
                foreach (var cst in _AllConstraints) {
                    stage = $"Verifying constraint: {cst.Name}";

                    Execute($"""
                        IF NOT EXISTS (
                            SELECT 1
                            FROM sys.objects
                            WHERE name = N'{cst.Name}'
                                AND parent_object_id =
                                    OBJECT_ID(N'dbo.{cst.Table}', N'U')
                                AND type IN ('C', 'UQ', 'PK', 'F', 'D')
                        )
                        BEGIN
                            ALTER TABLE [dbo].[{cst.Table}]
                            ADD CONSTRAINT [{cst.Name}] {cst.Definition};
                        END;
                        """);
                }

                stage = "Committing changes";
                transaction.Commit();

                uPrint.Info(true, "Database verification completed.");
                return true;
            }
            catch (Exception ex) {
                uPrint.Error(true, $"""
                    Exception occurred while verifying the database.
                    Stage: {stage}
                    {ex}
                    """);

                return false;
            }
        }
    }

    public struct TableColumns {
        public string Table, Column, Definition;

        public TableColumns(string table, string column, string definition) {
            Table = table;
            Column = column;
            Definition = definition;
        }
    }

    public struct TableConstraints {
        public string Table, Name, Definition;

        public TableConstraints(string table, string name, string definition) {
            Table = table;
            Name = name;
            Definition = definition;
        }
    }
}
