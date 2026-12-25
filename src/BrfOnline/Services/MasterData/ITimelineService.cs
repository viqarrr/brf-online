using BrfOnline.Dtos;

namespace BrfOnline.Services.MasterData;

public interface ITimelineService
{
    Task<ApiResult<PagedResult<TimelineDto>>> GetTimelinesAsync(MasterDataQuery query, CancellationToken ct = default);
    Task<ApiResult<List<TimelineDto>>> GetActiveTimelinesAsync(CancellationToken ct = default);
    Task<ApiResult<TimelineDto>> GetTimelineByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<TimelineDto>> CreateTimelineAsync(TimelineUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<TimelineDto>> UpdateTimelineAsync(Guid id, TimelineUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteTimelineAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<bool>> ReorderTimelinesAsync(IReadOnlyList<Guid> orderedIds, CancellationToken ct = default);
}
