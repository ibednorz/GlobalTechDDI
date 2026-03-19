using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Auth;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly JwtService _jwt;

    public AuthController(AppDbContext db, JwtService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req)
    {
        if (await _db.Users.AnyAsync(u => u.Username == req.Username))
            return Conflict("Username already exists");

        var user = new AppUser
        {
            Username = req.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            DisplayName = req.DisplayName,
            Email = req.Email
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var token = _jwt.GenerateToken(user);
        return Ok(new AuthResponse(token, user.Username, user.DisplayName, Array.Empty<string>()));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == req.Username);
        if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized("Invalid credentials");

        if (!user.IsActive)
            return Unauthorized("Account is deactivated");

        user.LastLogin = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        // Load user's role names for JWT claims
        var roleNames = await _db.UserNodeRoles
            .Where(unr => unr.UserId == user.Id)
            .Select(unr => unr.Role.Name)
            .Distinct()
            .ToArrayAsync();

        var token = _jwt.GenerateToken(user, roleNames);
        return Ok(new AuthResponse(token, user.Username, user.DisplayName, roleNames));
    }

    [HttpGet("me")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<ActionResult> GetCurrentUser()
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (userIdClaim == null) return Unauthorized();

        var userId = int.Parse(userIdClaim.Value);
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return NotFound();

        var roleNames = await _db.UserNodeRoles
            .Where(unr => unr.UserId == userId)
            .Select(unr => unr.Role.Name)
            .Distinct()
            .ToArrayAsync();

        return Ok(new
        {
            user.Id,
            user.Username,
            user.DisplayName,
            user.Email,
            user.IsActive,
            Roles = roleNames
        });
    }
}
