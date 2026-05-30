using Microsoft.AspNetCore.Identity;
using DAL.Interfaces;

namespace LOGIC.SettingsLogic
{
    public class PasswordService : IPasswordService
    {
        private readonly PasswordHasher<object> _hasher = new();

        public string Hash(string plainPassword)
        {
            if (string.IsNullOrWhiteSpace(plainPassword))
                throw new Exception("Password is required");

            return _hasher.HashPassword(null!, plainPassword);
        }

        public bool Verify(string hashedPassword, string plainPassword)
        {
            if (string.IsNullOrWhiteSpace(hashedPassword)) return false;

            var result = _hasher.VerifyHashedPassword(null!, hashedPassword, plainPassword);
            return result == PasswordVerificationResult.Success ||
                   result == PasswordVerificationResult.SuccessRehashNeeded;
        }
    }
}
