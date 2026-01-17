using MediatR;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.Users.Models;

namespace TodoApp.Application.Features.Users.Queries.GetUserById;

public class GetUserByIdQueryHandler(IUserManagementService userService)
    : IRequestHandler<GetUserByIdQuery, UserDto>
{
    public async Task<UserDto> Handle(GetUserByIdQuery request, CancellationToken ct)
    {
        var user = await userService.GetUserByIdAsync(request.UserId, ct);
        return user ?? throw new NotFoundException("User", request.UserId);
    }
}
