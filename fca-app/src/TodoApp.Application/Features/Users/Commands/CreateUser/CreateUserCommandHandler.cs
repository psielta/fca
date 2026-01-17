using MediatR;
using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Application.Features.Users.Commands.CreateUser;

public class CreateUserCommandHandler(IUserManagementService userService)
    : IRequestHandler<CreateUserCommand, CreateUserResponse>
{
    public async Task<CreateUserResponse> Handle(CreateUserCommand request, CancellationToken ct)
    {
        var userId = await userService.CreateUserAsync(
            request.Email,
            request.Password,
            request.FullName,
            ct);

        return new CreateUserResponse(userId, request.Email, request.FullName);
    }
}
