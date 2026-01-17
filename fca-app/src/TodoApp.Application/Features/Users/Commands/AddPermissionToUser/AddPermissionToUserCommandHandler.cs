using MediatR;
using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Application.Features.Users.Commands.AddPermissionToUser;

public class AddPermissionToUserCommandHandler(IUserManagementService userService)
    : IRequestHandler<AddPermissionToUserCommand>
{
    public async Task Handle(AddPermissionToUserCommand request, CancellationToken ct)
    {
        await userService.AddPermissionToUserAsync(request.UserId, request.Permission, ct);
    }
}
