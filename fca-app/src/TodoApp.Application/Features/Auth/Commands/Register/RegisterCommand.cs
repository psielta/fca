using MediatR;
using TodoApp.Application.Features.Auth.Models;

namespace TodoApp.Application.Features.Auth.Commands.Register;

public record RegisterCommand(
    string Email,
    string Password,
    string FullName) : IRequest<AuthResponse>;
