using MediatR;
using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Application.Features.Users.Commands.DeleteUser;

public class DeleteUserCommandHandler(IUserManagementService userService)
    : IRequestHandler<DeleteUserCommand>
{
    public async Task Handle(DeleteUserCommand request, CancellationToken ct)
    {
        await userService.DeleteUserAsync(request.Id, ct);
    }
}
