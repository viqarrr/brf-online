using BrfOnline.Dtos;

namespace BrfOnline.Services.IBCD;

public interface IIBCDService
{
    Task<ApiResult<List<IBCDQuestionDto>>> GetQuestionsTreeAsync(IBCDQuestionQuery query, CancellationToken ct = default);
    Task<ApiResult<IBCDQuestionDto>> GetQuestionByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<IBCDQuestionDto>> CreateQuestionAsync(IBCDQuestionUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<IBCDQuestionDto>> UpdateQuestionAsync(Guid id, IBCDQuestionUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteQuestionAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<bool>> ReorderQuestionsAsync(IReadOnlyList<Guid> orderedIds, CancellationToken ct = default);

    Task<ApiResult<List<IBCDAnswerDto>>> GetAnswersAsync(Guid formResponseId, CancellationToken ct = default);
    Task<ApiResult<List<IBCDAnswerDto>>> SaveAnswersAsync(IBCDSaveAnswersRequest request, CancellationToken ct = default);
}
