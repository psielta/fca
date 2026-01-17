using MediatR;
using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Application.Features.Users.Commands.AddRoleToUser;

public class AddRoleToUserCommandHandler(IUserManagementService userService)
    : IRequestHandler<AddRoleToUserCommand>
{
    public async Task Handle(AddRoleToUserCommand request, CancellationToken ct)
    {
        await userService.AddRoleToUserAsync(request.UserId, request.RoleName, ct);
    }
}
