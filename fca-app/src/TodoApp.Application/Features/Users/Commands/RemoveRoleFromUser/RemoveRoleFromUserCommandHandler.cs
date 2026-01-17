using MediatR;
using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Application.Features.Users.Commands.RemoveRoleFromUser;

public class RemoveRoleFromUserCommandHandler(IUserManagementService userService)
    : IRequestHandler<RemoveRoleFromUserCommand>
{
    public async Task Handle(RemoveRoleFromUserCommand request, CancellationToken ct)
    {
        await userService.RemoveRoleFromUserAsync(request.UserId, request.RoleName, ct);
    }
}
