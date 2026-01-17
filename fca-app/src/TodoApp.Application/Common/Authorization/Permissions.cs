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

    public static IReadOnlyList<PermissionDefinition> AllDefinitions =>
    [
        new(TodoLists.View, "TodoLists", "View", "Visualizar listas de tarefas"),
        new(TodoLists.Create, "TodoLists", "Create", "Criar listas de tarefas"),
        new(TodoLists.Edit, "TodoLists", "Edit", "Editar listas de tarefas"),
        new(TodoLists.Delete, "TodoLists", "Delete", "Excluir listas de tarefas"),
        new(TodoItems.View, "TodoItems", "View", "Visualizar tarefas"),
        new(TodoItems.Create, "TodoItems", "Create", "Criar tarefas"),
        new(TodoItems.Edit, "TodoItems", "Edit", "Editar tarefas"),
        new(TodoItems.Delete, "TodoItems", "Delete", "Excluir tarefas"),
        new(TodoItems.Complete, "TodoItems", "Complete", "Marcar tarefas como concluídas"),
        new(Users.View, "Users", "View", "Visualizar usuários"),
        new(Users.Create, "Users", "Create", "Criar usuários"),
        new(Users.Edit, "Users", "Edit", "Editar usuários"),
        new(Users.Delete, "Users", "Delete", "Excluir usuários"),
        new(Users.ManageRoles, "Users", "ManageRoles", "Gerenciar roles de usuários"),
        new(Users.ManagePermissions, "Users", "ManagePermissions", "Gerenciar permissões de usuários")
    ];
}
