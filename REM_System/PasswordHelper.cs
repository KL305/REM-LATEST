using System;
using System.Security.Cryptography;
using System.Text;

namespace REM_System.Data
{
    public static class PasswordHelper
    {
        private const int SaltSize = 16;      // 128-bit salt
        private const int KeySize = 32;       // 256-bit hash
        private const int Iterations = 100000;

        // HASH PASSWORD
        public static HashResult HashPassword(string password)
        {
            using (var rng = new RNGCryptoServiceProvider())
            {
                byte[] salt = new byte[SaltSize];
                rng.GetBytes(salt);

                using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations))
                {
                    byte[] hash = pbkdf2.GetBytes(KeySize);

                    return new HashResult
                    {
                        Hash = Convert.ToBase64String(hash),
                        Salt = Convert.ToBase64String(salt)
                    };
                }
            }
        }

        // VERIFY PASSWORD
        public static bool VerifyPassword(string password, string hashBase64, string saltBase64)
        {
            try
            {
                byte[] saltBytes = Convert.FromBase64String(saltBase64);
                byte[] storedHashBytes = Convert.FromBase64String(hashBase64);

                using (var pbkdf2 = new Rfc2898DeriveBytes(password, saltBytes, Iterations))
                {
                    byte[] computedHash = pbkdf2.GetBytes(KeySize);

                    // Compare manually (no CryptographicOperations on .NET Framework)
                    return SlowEquals(storedHashBytes, computedHash);
                }
            }
            catch
            {
                return false;
            }
        }

        // Constant-time compare (secure)
        private static bool SlowEquals(byte[] a, byte[] b)
        {
            uint diff = (uint)a.Length ^ (uint)b.Length;

            for (int i = 0; i < a.Length && i < b.Length; i++)
            {
                diff |= (uint)(a[i] ^ b[i]);
            }

            return diff == 0;
        }
    }

    public class HashResult
    {
        public string Hash { get; set; }
        public string Salt { get; set; }
    }
}
