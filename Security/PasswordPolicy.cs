using System.Security.Cryptography;

namespace VictoryHotelManagementSystem.Security
{
    public static class PasswordPolicy
    {
        public const string Hint =
            "At least 8 characters with an uppercase letter, a lowercase letter and a digit.";

        /// <summary>Returns an error message, or null when the password is acceptable.</summary>
        public static string? Validate(string? password, string? username)
        {
            if (string.IsNullOrEmpty(password)) return "Password is required.";
            if (password.Length < 8) return "Password must be at least 8 characters.";
            if (password.Length > 100) return "Password must be 100 characters or fewer.";
            if (!password.Any(char.IsUpper)) return "Password needs at least one uppercase letter.";
            if (!password.Any(char.IsLower)) return "Password needs at least one lowercase letter.";
            if (!password.Any(char.IsDigit)) return "Password needs at least one digit.";
            if (!string.IsNullOrEmpty(username) &&
                password.Contains(username, StringComparison.OrdinalIgnoreCase))
                return "Password must not contain the username.";
            return null;
        }

        /// <summary>Generates a random password that satisfies the policy.</summary>
        public static string Generate(int length = 12)
        {
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lower = "abcdefghijkmnpqrstuvwxyz";
            const string digits = "23456789";
            const string special = "@#$%&*";
            string all = upper + lower + digits + special;

            var chars = new List<char>
            {
                Pick(upper), Pick(lower), Pick(digits), Pick(special)
            };
            while (chars.Count < length) chars.Add(Pick(all));

            // Fisher-Yates shuffle with a cryptographic generator
            for (int i = chars.Count - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }
            return new string(chars.ToArray());
        }

        private static char Pick(string set) => set[RandomNumberGenerator.GetInt32(set.Length)];
    }
}