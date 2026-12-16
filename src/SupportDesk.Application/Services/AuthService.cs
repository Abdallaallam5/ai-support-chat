using SupportDesk.Application.Abstractions;
using SupportDesk.Application.Common;
using SupportDesk.Application.DTOs;
using SupportDesk.Application.Mapping;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenGenerator _tokens;

    public AuthService(IUserRepository users, IUnitOfWork uow, IPasswordHasher hasher, IJwtTokenGenerator tokens)
    {
        _users = users;
        _uow = uow;
        _hasher = hasher;
        _tokens = tokens;
    }

    /// <summary>Public registration always creates a Customer. Admins are seeded / created by the system.</summary>
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = User.NormalizeEmail(request.Email);
        if (await _users.EmailExistsAsync(email, ct))
            throw new BadRequestException("An account with this email already exists.");

        var user = new User(request.FullName, email, _hasher.Hash(request.Password), UserRole.Customer);
        await _users.AddAsync(user, ct);
        await _uow.SaveChangesAsync(ct);

        return CreateResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await _users.GetByEmailAsync(User.NormalizeEmail(request.Email), ct);

        // Same message for "no user" and "wrong password" so emails cannot be enumerated.
        if (user is null || !_hasher.Verify(request.Password, user.PasswordHash))
            throw new AuthenticationFailedException("Invalid email or password.");

        return CreateResponse(user);
    }

    public async Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new NotFoundException("User not found.");
        return user.ToDto();
    }

    private AuthResponse CreateResponse(User user)
    {
        var (token, expiresAt) = _tokens.Generate(user);
        return new AuthResponse(token, expiresAt, user.ToDto());
    }
}
