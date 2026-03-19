namespace GlobalTechDDI.Api.Auth;

public record LoginRequest(string Username, string Password);
public record RegisterRequest(string Username, string Password, string? DisplayName, string? Email);
public record AuthResponse(string Token, string Username, string? DisplayName, string[] Roles);
