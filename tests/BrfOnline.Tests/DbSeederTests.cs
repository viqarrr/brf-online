using BrfOnline.Auth;
using BrfOnline.Data;
using BrfOnline.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Tests;

public class DbSeederTests
{
    [Fact]
    public async Task SeedAsync_SeedsAllModelsIdempotently()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"DbSeederTest_{Guid.NewGuid():N}")
            .Options;

        await using var db = new AppDbContext(options);
        var hasher = new PasswordHasher<UsersAuth>();

        await DbSeeder.SeedAsync(db, hasher);

        Assert.Equal(3, await db.Roles.CountAsync());
        Assert.Equal(6, await db.Departements.CountAsync());
        Assert.Equal(MockUsers.All.Count, await db.Users.CountAsync());
        Assert.Equal(MockUsers.All.Count, await db.UsersAuth.CountAsync());
        Assert.Equal(5, await db.Brfs.CountAsync());
        Assert.Equal(5, await db.QuestionRatePriorities.CountAsync());
        Assert.Equal(5, await db.RatePriorities.CountAsync());
        Assert.Equal(2, await db.Announcements.CountAsync());
        Assert.Equal(3, await db.Timelines.CountAsync());
        Assert.Equal(6, await db.IBCDQuestions.CountAsync());
        Assert.Equal(3, await db.IBCDQuestionOptions.CountAsync());

        // Total PriorityPercentage = 100%
        var totalPercentage = await db.QuestionRatePriorities.SumAsync(q => q.PriorityPercentage);
        Assert.Equal(100, totalPercentage);

        // Password verification works for seeded user (including custom admin account)
        var hanifAuth = await db.UsersAuth.FirstOrDefaultAsync(a => a.Email == "hafizcurup@gmail.com");
        Assert.NotNull(hanifAuth);
        var verify = hasher.VerifyHashedPassword(hanifAuth, hanifAuth.PasswordHash, DbSeeder.DefaultSeedPassword);
        Assert.NotEqual(PasswordVerificationResult.Failed, verify);

        // Re-running SeedAsync does not create duplicates
        await DbSeeder.SeedAsync(db, hasher);

        Assert.Equal(3, await db.Roles.CountAsync());
        Assert.Equal(6, await db.Departements.CountAsync());
        Assert.Equal(MockUsers.All.Count, await db.Users.CountAsync());
        Assert.Equal(MockUsers.All.Count, await db.UsersAuth.CountAsync());
        Assert.Equal(5, await db.Brfs.CountAsync());
        Assert.Equal(5, await db.QuestionRatePriorities.CountAsync());
        Assert.Equal(5, await db.RatePriorities.CountAsync());
        Assert.Equal(2, await db.Announcements.CountAsync());
        Assert.Equal(3, await db.Timelines.CountAsync());
        Assert.Equal(6, await db.IBCDQuestions.CountAsync());
        Assert.Equal(3, await db.IBCDQuestionOptions.CountAsync());
    }
}
