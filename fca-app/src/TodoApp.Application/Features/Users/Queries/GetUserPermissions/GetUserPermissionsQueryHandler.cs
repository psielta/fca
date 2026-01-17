using MediatR;
using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Application.Features.Users.Queries.GetUserPermissions;

public class GetUserPermissionsQueryHandler(IUserManagementService userService)
    : IRequestHandler<GetUserPermissionsQuery, IReadOnlyList<string>>
{
    public async Task<IReadOnlyList<string>> Handle(
        GetUserPermissionsQuery request,
        CancellationToken ct)
    {
        return await userService.GetUserPermissionsAsync(request.UserId, ct);
    }
}
