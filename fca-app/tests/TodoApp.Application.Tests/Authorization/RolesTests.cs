using FluentAssertions;
using TodoApp.Application.Common.Authorization;

namespace TodoApp.Application.Tests.Authorization;

public class RolesTests
{
    [Fact]
    public void Roles_ShouldHaveCorrectValues()
    {
        // Assert
        Roles.Administrator.Should().Be("Administrator");
        Roles.User.Should().Be("User");
    }

    [Fact]
    public void All_ShouldContainAllRoles()
    {
        // Act
        var allRoles = Roles.All;

        // Assert
        allRoles.Should().HaveCount(2);
        allRoles.Should().Contain(Roles.Administrator);
        allRoles.Should().Contain(Roles.User);
    }

    [Fact]
    public void All_ShouldBeReadOnly()
    {
        // Act
        var allRoles = Roles.All;

        // Assert
        allRoles.Should().BeAssignableTo<IReadOnlyList<string>>();
    }

    [Fact]
    public void GetDefaultPermissions_ForAdministrator_ShouldReturnEmptyList()
    {
        // Act
        var permissions = Roles.GetDefaultPermissions(Roles.Administrator);

        // Assert
        permissions.Should().BeEmpty();
    }

    [Fact]
    public void GetDefaultPermissions_ForUser_ShouldReturnUserPermissions()
    {
        // Act
        var permissions = Roles.GetDefaultPermissions(Roles.User);

        // Assert - User role gets all permissions except User management permissions
        permissions.Should().HaveCount(10);
        permissions.Should().Contain(Permissions.TodoLists.View);
        permissions.Should().Contain(Permissions.TodoLists.Create);
        permissions.Should().Contain(Permissions.TodoLists.Edit);
        permissions.Should().Contain(Permissions.TodoLists.Delete);
        permissions.Should().Contain(Permissions.TodoItems.View);
        permissions.Should().Contain(Permissions.TodoItems.Create);
        permissions.Should().Contain(Permissions.TodoItems.Edit);
        permissions.Should().Contain(Permissions.TodoItems.Delete);
        permissions.Should().Contain(Permissions.TodoItems.Complete);
        permissions.Should().Contain(Permissions.Users.View);
        // User management permissions should not be included
        permissions.Should().NotContain(Permissions.Users.Create);
        permissions.Should().NotContain(Permissions.Users.Edit);
        permissions.Should().NotContain(Permissions.Users.Delete);
        permissions.Should().NotContain(Permissions.Users.ManageRoles);
        permissions.Should().NotContain(Permissions.Users.ManagePermissions);
    }

    [Fact]
    public void GetDefaultPermissions_ForUnknownRole_ShouldReturnEmptyList()
    {
        // Act
        var permissions = Roles.GetDefaultPermissions("UnknownRole");

        // Assert
        permissions.Should().BeEmpty();
    }

    [Fact]
    public void GetDefaultPermissions_ForUserRole_ShouldIncludeTodoListsPermissions()
    {
        // Act
        var permissions = Roles.GetDefaultPermissions(Roles.User);

        // Assert
        permissions.Should().Contain(Permissions.TodoLists.View);
        permissions.Should().Contain(Permissions.TodoLists.Create);
        permissions.Should().Contain(Permissions.TodoLists.Edit);
        permissions.Should().Contain(Permissions.TodoLists.Delete);
    }

    [Fact]
    public void GetDefaultPermissions_ForUserRole_ShouldIncludeTodoItemsPermissions()
    {
        // Act
        var permissions = Roles.GetDefaultPermissions(Roles.User);

        // Assert
        permissions.Should().Contain(Permissions.TodoItems.View);
        permissions.Should().Contain(Permissions.TodoItems.Create);
        permissions.Should().Contain(Permissions.TodoItems.Edit);
        permissions.Should().Contain(Permissions.TodoItems.Delete);
        permissions.Should().Contain(Permissions.TodoItems.Complete);
    }

    [Fact]
    public void GetDefaultPermissions_ForUserRole_ShouldIncludeUsersViewPermission()
    {
        // Act
        var permissions = Roles.GetDefaultPermissions(Roles.User);

        // Assert - Users can only view users, not manage them
        permissions.Should().Contain(Permissions.Users.View);
    }
}
