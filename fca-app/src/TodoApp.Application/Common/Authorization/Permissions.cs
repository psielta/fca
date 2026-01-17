namespace TodoApp.Application.Common.Authorization;

public static class Permissions
{
    public static class TodoLists
    {
        public const string View = "TodoLists.View";
        public const string Create = "TodoLists.Create";
        public const string Edit = "TodoLists.Edit";
        public const string Delete = "TodoLists.Delete";
    }

    public static class TodoItems
    {
        public const string View = "TodoItems.View";
        public const string Create = "TodoItems.Create";
        public const string Edit = "TodoItems.Edit";
        public const string Delete = "TodoItems.Delete";
        public const string Complete = "TodoItems.Complete";
    }

    public static class Users
    {
        public const string View = "Users.View";
        public const string Create = "Users.Create";
        public const string Edit = "Users.Edit";
        public const string Delete = "Users.Delete";
        public const string ManageRoles = "Users.ManageRoles";
        public const string ManagePermissions = "Users.ManagePermissions";
    }

    public static IReadOnlyList<string> All =>
    [
        TodoLists.View,
        TodoLists.Create,
        TodoLists.Edit,
        TodoLists.Delete,
        TodoItems.View,
        TodoItems.Create,
        TodoItems.Edit,
        TodoItems.Delete,
        TodoItems.Complete,
        Users.View,
        Users.Create,
        Users.Edit,
        Users.Delete,
        Users.ManageRoles,
        Users.ManagePermissions
    ];
}
