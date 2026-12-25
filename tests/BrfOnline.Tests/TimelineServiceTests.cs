using BrfOnline.Controllers;
using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Services.MasterData;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BrfOnline.Entities;

namespace BrfOnline.Tests;

public class TimelineServiceTests
{
    private sealed class TestDbContextFactory(DbContextOptions<AppDbContext> options)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
    }

    private static (AppDbContext Db, TimelineService Service, MasterDataController Controller) CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"TimelineTest_{Guid.NewGuid():N}")
            .Options;
        var factory = new TestDbContextFactory(options);
        var db = factory.CreateDbContext();
        var timelineService = new TimelineService(factory);
        var rolesService = new RolesService(factory);
        var departmentsService = new DepartmentsService(factory);
        var usersService = new UsersService(factory, new PasswordHasher<UsersAuth>());

        var controller = new MasterDataController(rolesService, departmentsService, usersService, timelineService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        return (db, timelineService, controller);
    }

    [Fact]
    public async Task TimelineCrud_EnforcesValidationUniqueSequenceAndOrdering()
    {
        var (db, service, _) = CreateContext();
        await using var _ = db;

        // Invalid input: empty question, sequence < 1, EndDate < StartDate (422)
        var invalid = await service.CreateTimelineAsync(new TimelineUpsertRequest
        {
            Question = "",
            Sequence = 0,
            StartDate = new DateOnly(2026, 6, 10),
            EndDate = new DateOnly(2026, 6, 1)
        });
        Assert.False(invalid.IsSuccess);
        Assert.Equal(422, invalid.StatusCode);
        Assert.NotEmpty(invalid.ValidationErrors);
        Assert.True(invalid.ValidationErrors.ContainsKey("Question"));
        Assert.True(invalid.ValidationErrors.ContainsKey("Sequence"));
        Assert.True(invalid.ValidationErrors.ContainsKey("EndDate"));

        // Create sequence 2 first (201)
        var step2 = await service.CreateTimelineAsync(new TimelineUpsertRequest
        {
            Question = "  Review Business Solution  ",
            Sequence = 2,
            StartDate = new DateOnly(2026, 6, 8),
            EndDate = new DateOnly(2026, 6, 14),
            IsActive = true
        });
        Assert.True(step2.IsSuccess);
        Assert.Equal(201, step2.StatusCode);
        Assert.Equal("Review Business Solution", step2.Data!.Question);

        // Create sequence 1 second (201)
        var step1 = await service.CreateTimelineAsync(new TimelineUpsertRequest
        {
            Question = "Pengajuan BRF",
            Sequence = 1,
            StartDate = new DateOnly(2026, 6, 1),
            EndDate = new DateOnly(2026, 6, 7),
            IsActive = true
        });
        Assert.True(step1.IsSuccess);

        // Create inactive step 3 (201)
        var step3 = await service.CreateTimelineAsync(new TimelineUpsertRequest
        {
            Question = "Arsip Tahapan",
            Sequence = 3,
            StartDate = new DateOnly(2026, 6, 15),
            EndDate = new DateOnly(2026, 6, 20),
            IsActive = false
        });
        Assert.True(step3.IsSuccess);

        // Duplicate sequence (409)
        var duplicate = await service.CreateTimelineAsync(new TimelineUpsertRequest
        {
            Question = "Duplikat Urutan",
            Sequence = 1,
            StartDate = new DateOnly(2026, 6, 1),
            EndDate = new DateOnly(2026, 6, 5)
        });
        Assert.False(duplicate.IsSuccess);
        Assert.Equal(409, duplicate.StatusCode);

        // Active timelines ordered by Sequence ascending
        var active = await service.GetActiveTimelinesAsync();
        Assert.True(active.IsSuccess);
        Assert.Equal(2, active.Data!.Count);
        Assert.Equal([1, 2], active.Data.Select(x => x.Sequence).ToArray());

        // Search + status filter
        var filtered = await service.GetTimelinesAsync(new MasterDataQuery
        {
            Search = "review",
            IsActive = true
        });
        Assert.True(filtered.IsSuccess);
        Assert.Single(filtered.Data!.Items);
        Assert.Equal(step2.Data.Id, filtered.Data.Items[0].Id);

        // Update conflict on another item's sequence (409)
        var conflictUpdate = await service.UpdateTimelineAsync(step3.Data!.Id, new TimelineUpsertRequest
        {
            Question = "Arsip Tahapan",
            Sequence = 2,
            StartDate = new DateOnly(2026, 6, 15),
            EndDate = new DateOnly(2026, 6, 20),
            IsActive = true
        });
        Assert.False(conflictUpdate.IsSuccess);
        Assert.Equal(409, conflictUpdate.StatusCode);

        // Update keeping own sequence succeeds (200)
        var updated = await service.UpdateTimelineAsync(step3.Data.Id, new TimelineUpsertRequest
        {
            Question = "Penilaian & Ranking BRF",
            Sequence = 3,
            StartDate = new DateOnly(2026, 6, 15),
            EndDate = new DateOnly(2026, 6, 21),
            IsActive = true
        });
        Assert.True(updated.IsSuccess);
        Assert.Equal("Penilaian & Ranking BRF", updated.Data!.Question);
        Assert.True(updated.Data.IsActive);

        // Delete (200) and verify 404 afterwards
        var deleted = await service.DeleteTimelineAsync(step3.Data.Id);
        Assert.True(deleted.IsSuccess);
        var missing = await service.GetTimelineByIdAsync(step3.Data.Id);
        Assert.False(missing.IsSuccess);
        Assert.Equal(404, missing.StatusCode);
    }

    [Fact]
    public async Task MasterDataController_TimelineEndpoints_ReturnExpectedStatusCodes()
    {
        var (db, _, controller) = CreateContext();
        await using var _ = db;

        var createAction = await controller.CreateTimeline(new TimelineUpsertRequest
        {
            Question = "Kick-off Pengajuan BRF",
            Sequence = 1,
            StartDate = new DateOnly(2026, 7, 1),
            EndDate = new DateOnly(2026, 7, 10),
            IsActive = true
        }, CancellationToken.None);

        var createdObj = Assert.IsType<ObjectResult>(createAction);
        Assert.Equal(201, createdObj.StatusCode);
        var createdDto = Assert.IsType<TimelineDto>(createdObj.Value);

        var getAction = await controller.GetTimelineById(createdDto.Id, CancellationToken.None);
        var getObj = Assert.IsType<OkObjectResult>(getAction);
        Assert.Equal(200, getObj.StatusCode);

        var activeAction = await controller.GetActiveTimelines(CancellationToken.None);
        var activeObj = Assert.IsType<OkObjectResult>(activeAction);
        var activeList = Assert.IsType<List<TimelineDto>>(activeObj.Value);
        Assert.Single(activeList);

        var deleteAction = await controller.DeleteTimeline(createdDto.Id, CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteAction);
    }

    [Fact]
    public async Task ReorderTimelines_SwapsSequenceSafely()
    {
        var (db, service, _) = CreateContext();
        await using var _ = db;

        var t1 = (await service.CreateTimelineAsync(new TimelineUpsertRequest { Question = "Tahap 1", Sequence = 1, StartDate = new DateOnly(2026, 1, 1), EndDate = new DateOnly(2026, 1, 5) })).Data!;
        var t2 = (await service.CreateTimelineAsync(new TimelineUpsertRequest { Question = "Tahap 2", Sequence = 2, StartDate = new DateOnly(2026, 1, 6), EndDate = new DateOnly(2026, 1, 10) })).Data!;
        var t3 = (await service.CreateTimelineAsync(new TimelineUpsertRequest { Question = "Tahap 3", Sequence = 3, StartDate = new DateOnly(2026, 1, 11), EndDate = new DateOnly(2026, 1, 15) })).Data!;

        var reorder = await service.ReorderTimelinesAsync([t3.Id, t1.Id, t2.Id]);
        Assert.True(reorder.IsSuccess);

        var active = await service.GetActiveTimelinesAsync();
        Assert.Equal([t3.Id, t1.Id, t2.Id], active.Data!.Select(x => x.Id).ToArray());
        Assert.Equal([1, 2, 3], active.Data!.Select(x => x.Sequence).ToArray());
    }
}
