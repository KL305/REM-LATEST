using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace REM_System.Data
{
    internal sealed class UserRepository
    {
        //  CHECKS
        public bool UsernameExists(string username)
        {
            using (var connection = new SqlConnection(Database.ConnectionString))
            using (var command = new SqlCommand(
                "SELECT COUNT(1) FROM [dbo].[Users] WHERE [Username] = @Username",
                connection))
            {
                command.Parameters.Add("@Username", SqlDbType.NVarChar, 100).Value = username;
                connection.Open();
                var count = (int)command.ExecuteScalar();
                return count > 0;
            }
        }

        public bool EmailExists(string email)
        {
            using (var connection = new SqlConnection(Database.ConnectionString))
            using (var command = new SqlCommand(
                "SELECT COUNT(1) FROM [dbo].[Users] WHERE [Email] = @Email",
                connection))
            {
                command.Parameters.Add("@Email", SqlDbType.NVarChar, 256).Value = email;
                connection.Open();
                var count = (int)command.ExecuteScalar();
                return count > 0;
            }
        }
        //  CREATE USER
        public int CreateUser(string username, string password, string email, string userRole)
        {
            var hashed = PasswordHelper.HashPassword(password);

            using (var connection = new SqlConnection(Database.ConnectionString))
            using (var command = new SqlCommand(@"
                INSERT INTO [dbo].[Users]
                    ([Username], [Email], [UserRole], [Password_Hash], [Password_Salt])
                OUTPUT INSERTED.UserId
                VALUES (@Username, @Email, @UserRole, @Hash, @Salt);",
                connection))
            {
                command.Parameters.Add("@Username", SqlDbType.NVarChar, 100).Value = username;
                command.Parameters.Add("@Email", SqlDbType.NVarChar, 256).Value = email;
                command.Parameters.Add("@UserRole", SqlDbType.NVarChar, 50).Value =
                    string.IsNullOrWhiteSpace(userRole) ? "User" : userRole;
                command.Parameters.Add("@Hash", SqlDbType.NVarChar, 200).Value = hashed.Hash;
                command.Parameters.Add("@Salt", SqlDbType.NVarChar, 200).Value = hashed.Salt;

                connection.Open();
                object result = command.ExecuteScalar();
                if (result == null || result == DBNull.Value) return 0;
                return Convert.ToInt32(result);
            }
        }
        //  LOGIN
        public bool ValidateCredentials(
    string username,
    string password,
    out string userRole,
    out int userId)
        {
            userRole = string.Empty;
            userId = 0;

            using (var connection = new SqlConnection(Database.ConnectionString))
            using (var command = new SqlCommand(@"
        SELECT UserId, UserRole, Password_Hash, Password_Salt
        FROM   Users
        WHERE  Username = @Username;",
                connection))
            {
                command.Parameters.Add("@Username", SqlDbType.NVarChar, 100).Value = username;

                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                        return false;

                    string dbHash = reader["Password_Hash"].ToString();
                    string dbSalt = reader["Password_Salt"].ToString();

                    // DEBUG
                    System.Diagnostics.Debug.WriteLine("=== DEBUG LOGIN ===");
                    System.Diagnostics.Debug.WriteLine($"INPUT PASSWORD: {password}");
                    System.Diagnostics.Debug.WriteLine($"DB HASH: {dbHash}");
                    System.Diagnostics.Debug.WriteLine($"DB SALT: {dbSalt}");

                    bool verify = PasswordHelper.VerifyPassword(password, dbHash, dbSalt);
                    System.Diagnostics.Debug.WriteLine($"VERIFY RESULT: {verify}");

                    if (!verify)
                        return false;

                    userId = Convert.ToInt32(reader["UserId"]);
                    userRole = reader["UserRole"].ToString();

                    System.Diagnostics.Debug.WriteLine(
                        $"LOGIN DEBUG → role: {userRole}, userId: {userId}");

                    return true;
                }
            }
        }

        //  LIST ALL
        public List<UserViewModel> GetAllUsers()
        {
            var users = new List<UserViewModel>();

            try
            {
                var connectionString = Database.ConnectionString;
                if (string.IsNullOrEmpty(connectionString))
                    return users;

                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(@"
                    SELECT [UserId], [Username], [Email], [UserRole]
                    FROM   [dbo].[Users]
                    ORDER BY [UserRole], [Username];",
                    connection))
                {
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            users.Add(new UserViewModel
                            {
                                UserId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader[0]),
                                Username = reader.IsDBNull(1) ? string.Empty : Convert.ToString(reader[1]),
                                Email = reader.IsDBNull(2) ? string.Empty : Convert.ToString(reader[2]),
                                UserRole = reader.IsDBNull(3) ? string.Empty : Convert.ToString(reader[3])
                            });
                        }
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                if (sqlEx.Number == 208) // invalid object name
                    return users;
                throw;
            }

            return users;
        }
        //  UPDATE (Admin side)
        public bool UpdateUser(int userId, string username, string email, string userRole, string password = null)
        {
            try
            {
                using (var connection = new SqlConnection(Database.ConnectionString))
                {
                    string query;

                    if (!string.IsNullOrWhiteSpace(password))
                    {
                        query = @"
                            UPDATE [dbo].[Users]
                            SET [Username]      = @Username,
                                [Email]         = @Email,
                                [UserRole]      = @UserRole,
                                [Password_Hash] = @Hash,
                                [Password_Salt] = @Salt
                            WHERE [UserId] = @UserId;";
                    }
                    else
                    {
                        query = @"
                            UPDATE [dbo].[Users]
                            SET [Username] = @Username,
                                [Email]    = @Email,
                                [UserRole] = @UserRole
                            WHERE [UserId] = @UserId;";
                    }

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                        command.Parameters.Add("@Username", SqlDbType.NVarChar, 100).Value = username;
                        command.Parameters.Add("@Email", SqlDbType.NVarChar, 256).Value = email;
                        command.Parameters.Add("@UserRole", SqlDbType.NVarChar, 50).Value = userRole;

                        if (!string.IsNullOrWhiteSpace(password))
                        {
                            var hashed = PasswordHelper.HashPassword(password);
                            command.Parameters.Add("@Hash", SqlDbType.NVarChar, 200).Value = hashed.Hash;
                            command.Parameters.Add("@Salt", SqlDbType.NVarChar, 200).Value = hashed.Salt;
                        }

                        connection.Open();
                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error in UpdateUser: " + ex.Message);
                throw;
            }
        }

        //  DELETE / GET BY ID / USERNAME
        public bool DeleteUser(int userId)
        {
            try
            {
                using (var connection = new SqlConnection(Database.ConnectionString))
                using (var command = new SqlCommand(
                    "DELETE FROM [dbo].[Users] WHERE [UserId] = @UserId",
                    connection))
                {
                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    connection.Open();
                    return command.ExecuteNonQuery() > 0;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error in DeleteUser: " + ex.Message);
                throw;
            }
        }

        public UserViewModel GetUserById(int userId)
        {
            try
            {
                using (var connection = new SqlConnection(Database.ConnectionString))
                using (var command = new SqlCommand(@"
                    SELECT [UserId], [Username], [Email], [UserRole]
                    FROM [dbo].[Users]
                    WHERE [UserId] = @UserId;",
                    connection))
                {
                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new UserViewModel
                            {
                                UserId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader[0]),
                                Username = reader.IsDBNull(1) ? string.Empty : Convert.ToString(reader[1]),
                                Email = reader.IsDBNull(2) ? string.Empty : Convert.ToString(reader[2]),
                                UserRole = reader.IsDBNull(3) ? string.Empty : Convert.ToString(reader[3])
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error in GetUserById: " + ex.Message);
                throw;
            }

            return null;
        }

        public UserViewModel GetUserByUsername(string username)
        {
            try
            {
                using (var connection = new SqlConnection(Database.ConnectionString))
                using (var command = new SqlCommand(@"
                    SELECT [UserId], [Username], [Email], [UserRole]
                    FROM [dbo].[Users]
                    WHERE [Username] = @Username;",
                    connection))
                {
                    command.Parameters.Add("@Username", SqlDbType.NVarChar, 100).Value = username;
                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new UserViewModel
                            {
                                UserId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader[0]),
                                Username = reader.IsDBNull(1) ? string.Empty : Convert.ToString(reader[1]),
                                Email = reader.IsDBNull(2) ? string.Empty : Convert.ToString(reader[2]),
                                UserRole = reader.IsDBNull(3) ? string.Empty : Convert.ToString(reader[3])
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error in GetUserByUsername: " + ex.Message);
                throw;
            }

            return null;
        }

        //  VALIDATE CURRENT PASSWORD (self-update)
        public bool ValidateCurrentPassword(int userId, string currentPassword)
        {
            using (var connection = new SqlConnection(Database.ConnectionString))
            using (var command = new SqlCommand(@"
                SELECT Password_Hash, Password_Salt
                FROM   Users
                WHERE  UserId = @UserId;",
                connection))
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                connection.Open();

                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                        return false;

                    string dbHash = reader["Password_Hash"].ToString();
                    string dbSalt = reader["Password_Salt"].ToString();

                    return PasswordHelper.VerifyPassword(currentPassword, dbHash, dbSalt);
                }
            }
        }

        //  UPDATE CREDENTIALS (self-update)
        public bool UpdateUserCredentials(
            int userId,
            string username,
            string email,
            string newPassword = null,
            string currentPassword = null)
        {
            if (!string.IsNullOrWhiteSpace(newPassword) &&
                !string.IsNullOrWhiteSpace(currentPassword))
            {
                if (!ValidateCurrentPassword(userId, currentPassword))
                    return false;
            }

            try
            {
                using (var connection = new SqlConnection(Database.ConnectionString))
                {
                    string sql;

                    if (!string.IsNullOrWhiteSpace(newPassword))
                    {
                        sql = @"
                            UPDATE Users
                            SET Username      = @Username,
                                Email         = @Email,
                                Password_Hash = @Hash,
                                Password_Salt = @Salt
                            WHERE UserId = @UserId;";
                    }
                    else
                    {
                        sql = @"
                            UPDATE Users
                            SET Username = @Username,
                                Email    = @Email
                            WHERE UserId = @UserId;";
                    }

                    using (var cmd = new SqlCommand(sql, connection))
                    {
                        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                        cmd.Parameters.Add("@Username", SqlDbType.NVarChar, 100).Value = username;
                        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 256).Value = email;

                        if (!string.IsNullOrWhiteSpace(newPassword))
                        {
                            var hashed = PasswordHelper.HashPassword(newPassword);
                            cmd.Parameters.Add("@Hash", SqlDbType.NVarChar, 200).Value = hashed.Hash;
                            cmd.Parameters.Add("@Salt", SqlDbType.NVarChar, 200).Value = hashed.Salt;
                        }

                        connection.Open();
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error in UpdateUserCredentials: " + ex.Message);
                throw;
            }
        }
        //  BULK DELETE HELPERS
        public bool DeleteAllUsers()
        {
            try
            {
                using (var connection = new SqlConnection(Database.ConnectionString))
                using (var command = new SqlCommand("DELETE FROM [dbo].[Users];", connection))
                {
                    connection.Open();
                    command.ExecuteNonQuery();
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error in DeleteAllUsers: " + ex.Message);
                throw;
            }
        }

        public bool DeleteAllUsersExceptAdmin()
        {
            try
            {
                using (var connection = new SqlConnection(Database.ConnectionString))
                using (var command = new SqlCommand(
                    "DELETE FROM [dbo].[Users] WHERE UserRole <> 'Admin';",
                    connection))
                {
                    connection.Open();
                    command.ExecuteNonQuery();
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error in DeleteAllUsersExceptAdmin: " + ex.Message);
                throw;
            }
        }

        public bool DeleteAllUsersExceptFirst()
        {
            try
            {
                using (var connection = new SqlConnection(Database.ConnectionString))
                {
                    connection.Open();

                    int firstUserId = 0;
                    using (var getIdCmd = new SqlCommand(
                        "SELECT TOP 1 UserId FROM [dbo].[Users] ORDER BY UserId ASC;",
                        connection))
                    {
                        object result = getIdCmd.ExecuteScalar();
                        if (result != null && int.TryParse(result.ToString(), out var id))
                            firstUserId = id;
                    }

                    if (firstUserId == 0)
                        return false;

                    using (var deleteCmd = new SqlCommand(
                        "DELETE FROM [dbo].[Users] WHERE UserId <> @FirstUserId;",
                        connection))
                    {
                        deleteCmd.Parameters.Add("@FirstUserId", SqlDbType.Int).Value = firstUserId;
                        deleteCmd.ExecuteNonQuery();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error in DeleteAllUsersExceptFirst: " + ex.Message);
                throw;
            }
        }
    }
}
