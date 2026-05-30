namespace COMCOWEBSHOP.Services;

public interface IJwtTokenService
{
    string GenerateToken(int userId, string email, string? name = null, string? userType = null, IEnumerable<System.Security.Claims.Claim>? additionalClaims = null);
}

