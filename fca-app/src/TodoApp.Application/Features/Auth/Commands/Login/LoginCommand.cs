using MediatR;
using TodoApp.Application.Features.Auth.Models;

namespace TodoApp.Application.Features.Auth.Commands.Login;

public record LoginCommand(
    string Email,
    string Password) : IRequest<AuthResponse>;
