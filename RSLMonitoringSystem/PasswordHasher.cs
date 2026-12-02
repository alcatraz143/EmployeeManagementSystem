using System;
using System.Security.Cryptography;

namespace RSLMonitoringSystem
{
    public static class PasswordHasher
    {
        private const int SaltSize = 16;        // random "extra" added to every password
        private const int HashSize = 32;        // size of the scrambled result
        private const int Iterations = 600000;  // more rounds = harder to crack

        // Turns a password into safe text like "600000.salt.hash" that you can store
        public static string Hash(string password)
        {
            byte[] salt = new byte[SaltSize];
            using (var rng = new RNGCryptoServiceProvider())
                rng.GetBytes(salt);

            byte[] hash;
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                hash = pbkdf2.GetBytes(HashSize);

            return Iterations + "." + Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);
        }

        // Checks a typed password against the stored text
        public static bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(stored)) return false;

            try
            {
                string[] parts = stored.Split('.');
                if (parts.Length != 3) return false;

                int iterations = int.Parse(parts[0]);
                byte[] salt = Convert.FromBase64String(parts[1]);
                byte[] expected = Convert.FromBase64String(parts[2]);

                byte[] actual;
                using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                    actual = pbkdf2.GetBytes(expected.Length);

                // compare every byte, never stop at the first difference
                int diff = 0;
                for (int i = 0; i < expected.Length; i++)
                    diff |= expected[i] ^ actual[i];

                return diff == 0;
            }
            catch
            {
                return false;   // damaged or unexpected stored text
            }
        }
    }
}