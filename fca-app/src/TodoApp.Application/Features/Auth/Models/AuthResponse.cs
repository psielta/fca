namespace TodoApp.Application.Features.Auth.Models;

public record AuthResponse(
    string Token,
    string Email,
    string FullName,
    DateTime ExpiresAt);
