using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Tests;

internal static class TestDbContextFactory
{
    public static EiderRiderDbContext Create()
    {
        var options = new DbContextOptionsBuilder<EiderRiderDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new EiderRiderDbContext(options);
    }
}
