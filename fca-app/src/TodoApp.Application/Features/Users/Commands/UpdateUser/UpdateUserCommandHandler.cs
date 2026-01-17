using MediatR;
using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Application.Features.Users.Commands.UpdateUser;

public class UpdateUserCommandHandler(IUserManagementService userService)
    : IRequestHandler<UpdateUserCommand>
{
    public async Task Handle(UpdateUserCommand request, CancellationToken ct)
    {
        await userService.UpdateUserAsync(request.Id, request.FullName, ct);
    }
}
