namespace TodoApp.Application.Common.Authorization;

public static class Roles
{
    public const string Administrator = "Administrator";
    public const string User = "User";

    public static IReadOnlyList<string> All => [Administrator, User];

    public static IReadOnlyList<string> GetDefaultPermissions(string role)
    {
        return role switch
        {
            Administrator => [], // Administrator bypasses permission checks
            User =>
            [
                // TodoLists permissions
                Permissions.TodoLists.View,
                Permissions.TodoLists.Create,
                Permissions.TodoLists.Edit,
                Permissions.TodoLists.Delete,
                // TodoItems permissions
                Permissions.TodoItems.View,
                Permissions.TodoItems.Create,
                Permissions.TodoItems.Edit,
                Permissions.TodoItems.Delete,
                Permissions.TodoItems.Complete,
                // Users permissions (only view for regular users)
                Permissions.Users.View
            ],
            _ => []
        };
    }
}
