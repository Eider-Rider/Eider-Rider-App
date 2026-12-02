using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Core.Users.Queries;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Eider_Rider.Tests.Users;

public sealed class GetUserByIdQueryHandlerTests
{
    [Fact]
    public async Task GetUserById_ReturnsUserProfile()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var user = CoreTestData.User("rider");
        dbContext.Add(user);
        await dbContext.SaveChangesAsync();
        var handler = new GetUserByIdQueryHandler(dbContext);

        var result = await handler.Handle(new GetUserByIdQuery { UserId = user.Id }, CancellationToken.None);

        Assert.Equal("rider", result.Username);
        Assert.Equal("user@example.test", result.Email);
        Assert.Equal("123456789", result.PhoneNumber);
    }

    [Fact]
    public async Task GetUserById_ThrowsWhenUserDoesNotExist()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new GetUserByIdQueryHandler(dbContext);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => handler.Handle(
            new GetUserByIdQuery { UserId = Guid.NewGuid() }, CancellationToken.None));
    }
}
