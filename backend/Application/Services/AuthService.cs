using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Application.DTOs.Auth;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Application.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken);
    Task<User?> GetCurrentUserAsync(Guid userId);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IConfiguration _config;
    private readonly ICacheService _cache;

    public AuthService(IUserRepository userRepo, IConfiguration config, ICacheService cache)
    {
        _userRepo = userRepo;
        _config = config;
        _cache = cache;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var existing = await _userRepo.GetByEmailAsync(request.Email);
        if (existing != null)
            throw new InvalidOperationException("Email already registered.");

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email.ToLower(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = request.Role,
            Phone = request.Phone
        };

        if (request.Role == "Doctor")
        {
            user.DoctorProfile = new DoctorProfile
            {
                Specialization = request.Specialization ?? string.Empty,
                Bio = request.Bio ?? string.Empty,
                ConsultationFee = request.ConsultationFee ?? 0
            };
        }

        var created = await _userRepo.CreateAsync(user);
        return await GenerateTokensAsync(created);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _userRepo.GetByEmailAsync(request.Email.ToLower())
            ?? throw new UnauthorizedAccessException("Invalid credentials.");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials.");

        return await GenerateTokensAsync(user);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)
    {
        var userId = await _cache.GetAsync<Guid?>($"refresh:{refreshToken}");
        if (userId == null)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var user = await _userRepo.GetByIdAsync(userId.Value)
            ?? throw new UnauthorizedAccessException("User not found.");

        await _cache.RemoveAsync($"refresh:{refreshToken}");
        return await GenerateTokensAsync(user);
    }

    public async Task<User?> GetCurrentUserAsync(Guid userId)
        => await _userRepo.GetByIdAsync(userId);

    private async Task<AuthResponse> GenerateTokensAsync(User user)
    {
        var accessToken = GenerateJwt(user);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        await _cache.SetAsync($"refresh:{refreshToken}", user.Id, TimeSpan.FromDays(7));
        await _cache.SetAsync($"user:token:{user.Id}", accessToken, TimeSpan.FromMinutes(15));

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            Role = user.Role,
            UserId = user.Id,
            FullName = user.FullName
        };
    }

    private string GenerateJwt(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Secret"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(ClaimTypes.Name, user.FullName)
        };
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(60),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}