using MediatR;
using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Application.Features.Users.Commands.RemovePermissionFromUser;

public class RemovePermissionFromUserCommandHandler(IUserManagementService userService)
    : IRequestHandler<RemovePermissionFromUserCommand>
{
    public async Task Handle(RemovePermissionFromUserCommand request, CancellationToken ct)
    {
        await userService.RemovePermissionFromUserAsync(request.UserId, request.Permission, ct);
    }
}
