using MediatR;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.Users.Models;

namespace TodoApp.Application.Features.Users.Queries.GetUsers;

public class GetUsersQueryHandler(IUserManagementService userService)
    : IRequestHandler<GetUsersQuery, IReadOnlyList<UserSummaryDto>>
{
    public async Task<IReadOnlyList<UserSummaryDto>> Handle(
        GetUsersQuery request,
        CancellationToken ct)
    {
        return await userService.GetAllUsersAsync(ct);
    }
}
