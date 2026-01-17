using FluentAssertions;
using TodoApp.Application.Common.Authorization;

namespace TodoApp.Application.Tests.Authorization;

public class PermissionsTests
{
    [Fact]
    public void TodoLists_ShouldHaveCorrectPermissions()
    {
        // Assert
        Permissions.TodoLists.View.Should().Be("TodoLists.View");
        Permissions.TodoLists.Create.Should().Be("TodoLists.Create");
        Permissions.TodoLists.Edit.Should().Be("TodoLists.Edit");
        Permissions.TodoLists.Delete.Should().Be("TodoLists.Delete");
    }

    [Fact]
    public void TodoItems_ShouldHaveCorrectPermissions()
    {
        // Assert
        Permissions.TodoItems.View.Should().Be("TodoItems.View");
        Permissions.TodoItems.Create.Should().Be("TodoItems.Create");
        Permissions.TodoItems.Edit.Should().Be("TodoItems.Edit");
        Permissions.TodoItems.Delete.Should().Be("TodoItems.Delete");
        Permissions.TodoItems.Complete.Should().Be("TodoItems.Complete");
    }

    [Fact]
    public void Users_ShouldHaveCorrectPermissions()
    {
        // Assert
        Permissions.Users.View.Should().Be("Users.View");
        Permissions.Users.Create.Should().Be("Users.Create");
        Permissions.Users.Edit.Should().Be("Users.Edit");
        Permissions.Users.Delete.Should().Be("Users.Delete");
        Permissions.Users.ManageRoles.Should().Be("Users.ManageRoles");
        Permissions.Users.ManagePermissions.Should().Be("Users.ManagePermissions");
    }

    [Fact]
    public void All_ShouldContainAllPermissions()
    {
        // Act
        var allPermissions = Permissions.All;

        // Assert
        allPermissions.Should().HaveCount(15);
        // TodoLists permissions
        allPermissions.Should().Contain(Permissions.TodoLists.View);
        allPermissions.Should().Contain(Permissions.TodoLists.Create);
        allPermissions.Should().Contain(Permissions.TodoLists.Edit);
        allPermissions.Should().Contain(Permissions.TodoLists.Delete);
        // TodoItems permissions
        allPermissions.Should().Contain(Permissions.TodoItems.View);
        allPermissions.Should().Contain(Permissions.TodoItems.Create);
        allPermissions.Should().Contain(Permissions.TodoItems.Edit);
        allPermissions.Should().Contain(Permissions.TodoItems.Delete);
        allPermissions.Should().Contain(Permissions.TodoItems.Complete);
        // Users permissions
        allPermissions.Should().Contain(Permissions.Users.View);
        allPermissions.Should().Contain(Permissions.Users.Create);
        allPermissions.Should().Contain(Permissions.Users.Edit);
        allPermissions.Should().Contain(Permissions.Users.Delete);
        allPermissions.Should().Contain(Permissions.Users.ManageRoles);
        allPermissions.Should().Contain(Permissions.Users.ManagePermissions);
    }

    [Fact]
    public void All_ShouldBeReadOnly()
    {
        // Act
        var allPermissions = Permissions.All;

        // Assert
        allPermissions.Should().BeAssignableTo<IReadOnlyList<string>>();
    }

    [Fact]
    public void Permissions_ShouldFollowNamingConvention()
    {
        // Assert - All permissions should follow Module.Action format
        foreach (var permission in Permissions.All)
        {
            permission.Should().MatchRegex(@"^[A-Za-z]+\.[A-Za-z]+$",
                $"Permission '{permission}' should follow 'Module.Action' naming convention");
        }
    }
}
