using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Validation;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Services.MasterData;

/// <summary>
/// Service CRUD Master Data Timeline berbasis EF Core.
/// </summary>
public sealed class TimelineService(IDbContextFactory<AppDbContext> dbFactory) : ITimelineService
{
    private static readonly TimelineUpsertValidator Validator = new();

    public async Task<ApiResult<PagedResult<TimelineDto>>> GetTimelinesAsync(MasterDataQuery query, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var q = db.Timelines.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            q = q.Where(t => t.Question.ToLower().Contains(term));
        }

        if (query.IsActive.HasValue)
        {
            var active = query.IsActive.Value;
            q = q.Where(t => t.IsActive == active);
        }

        var projected = SelectDtos(q.OrderBy(t => t.Sequence).ThenBy(t => t.StartDate));

        return ApiResult<PagedResult<TimelineDto>>.Success(
            await MasterDataQueryHelper.ToPagedResultAsync(projected, query.Page, query.PageSize, ct));
    }

    public async Task<ApiResult<List<TimelineDto>>> GetActiveTimelinesAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var items = await SelectDtos(
                db.Timelines.AsNoTracking()
                    .Where(t => t.IsActive)
                    .OrderBy(t => t.Sequence)
                    .ThenBy(t => t.StartDate))
            .ToListAsync(ct);

        return ApiResult<List<TimelineDto>>.Success(items);
    }

    public async Task<ApiResult<TimelineDto>> GetTimelineByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var item = await SelectDtos(db.Timelines.AsNoTracking().Where(t => t.Id == id))
            .FirstOrDefaultAsync(ct);

        return item is null
            ? ApiResult<TimelineDto>.Failure(404, "Timeline tidak ditemukan.")
            : ApiResult<TimelineDto>.Success(item);
    }

    public async Task<ApiResult<TimelineDto>> CreateTimelineAsync(TimelineUpsertRequest request, CancellationToken ct = default)
    {
        var validation = Validator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<TimelineDto>.Failure(
                422,
                "Validasi timeline gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        if (await db.Timelines.AnyAsync(t => t.Sequence == request.Sequence, ct))
        {
            return ApiResult<TimelineDto>.Failure(
                409,
                $"Urutan (Sequence) {request.Sequence} sudah digunakan.");
        }

        var now = DateTime.UtcNow;
        var entity = new Timeline
        {
            Id = Guid.NewGuid(),
            Question = request.Question.Trim(),
            Sequence = request.Sequence,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Timelines.Add(entity);
        await db.SaveChangesAsync(ct);

        return ApiResult<TimelineDto>.Success(MapTimeline(entity), 201);
    }

    public async Task<ApiResult<TimelineDto>> UpdateTimelineAsync(Guid id, TimelineUpsertRequest request, CancellationToken ct = default)
    {
        var validation = Validator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<TimelineDto>.Failure(
                422,
                "Validasi timeline gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Timelines.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<TimelineDto>.Failure(404, "Timeline tidak ditemukan.");
        }

        if (await db.Timelines.AnyAsync(t => t.Id != id && t.Sequence == request.Sequence, ct))
        {
            return ApiResult<TimelineDto>.Failure(
                409,
                $"Urutan (Sequence) {request.Sequence} sudah digunakan.");
        }

        entity.Question = request.Question.Trim();
        entity.Sequence = request.Sequence;
        entity.StartDate = request.StartDate;
        entity.EndDate = request.EndDate;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return ApiResult<TimelineDto>.Success(MapTimeline(entity));
    }

    public async Task<ApiResult<bool>> DeleteTimelineAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Timelines.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<bool>.Failure(404, "Timeline tidak ditemukan.");
        }

        db.Timelines.Remove(entity);
        await db.SaveChangesAsync(ct);
        return ApiResult<bool>.Success(true);
    }

    public async Task<ApiResult<bool>> ReorderTimelinesAsync(IReadOnlyList<Guid> orderedIds, CancellationToken ct = default)
    {
        if (orderedIds.Count == 0)
        {
            return ApiResult<bool>.Success(true);
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var distinctIds = orderedIds.Distinct().ToList();
        var entities = await db.Timelines
            .Where(t => distinctIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, ct);

        if (entities.Count == 0)
        {
            return ApiResult<bool>.Failure(404, "Timeline tidak ditemukan.");
        }

        var now = DateTime.UtcNow;

        // 2-phase update agar tidak melanggar unique index Sequence di SQL Server saat tukar posisi.
        for (var i = 0; i < distinctIds.Count; i++)
        {
            if (entities.TryGetValue(distinctIds[i], out var entity))
            {
                entity.Sequence = -(i + 1);
                entity.UpdatedAt = now;
            }
        }
        await db.SaveChangesAsync(ct);

        for (var i = 0; i < distinctIds.Count; i++)
        {
            if (entities.TryGetValue(distinctIds[i], out var entity))
            {
                entity.Sequence = i + 1;
                entity.UpdatedAt = now;
            }
        }
        await db.SaveChangesAsync(ct);

        return ApiResult<bool>.Success(true);
    }

    private static IQueryable<TimelineDto> SelectDtos(IQueryable<Timeline> query)
        => query.Select(t => new TimelineDto(
            t.Id,
            t.Question,
            t.Sequence,
            t.StartDate,
            t.EndDate,
            t.IsActive,
            t.CreatedAt,
            t.UpdatedAt));

    private static TimelineDto MapTimeline(Timeline t)
        => new(
            t.Id,
            t.Question,
            t.Sequence,
            t.StartDate,
            t.EndDate,
            t.IsActive,
            t.CreatedAt,
            t.UpdatedAt);
}
