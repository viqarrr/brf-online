using BrfOnline.Auth;
using BrfOnline.Dtos;
using BrfOnline.Routing;
using BrfOnline.Services.IBCD;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiIbcd)]
[Authorize]
public sealed class IBCDController(IIBCDService ibcdService) : ApiControllerBase
{
    [HttpGet("questions")]
    public async Task<IActionResult> GetQuestions([FromQuery] IBCDQuestionQuery query, CancellationToken ct)
        => ToActionResult(await ibcdService.GetQuestionsTreeAsync(query, ct));

    [HttpGet("questions/{id:guid}")]
    public async Task<IActionResult> GetQuestionById(Guid id, CancellationToken ct)
        => ToActionResult(await ibcdService.GetQuestionByIdAsync(id, ct));

    [HttpPost("questions")]
    [Authorize(Policy = Permissions.MasterDataAccess)]
    public async Task<IActionResult> CreateQuestion([FromBody] IBCDQuestionUpsertRequest request, CancellationToken ct)
        => ToActionResult(await ibcdService.CreateQuestionAsync(request, ct));

    [HttpPut("questions/{id:guid}")]
    [Authorize(Policy = Permissions.MasterDataAccess)]
    public async Task<IActionResult> UpdateQuestion(Guid id, [FromBody] IBCDQuestionUpsertRequest request, CancellationToken ct)
        => ToActionResult(await ibcdService.UpdateQuestionAsync(id, request, ct));

    [HttpDelete("questions/{id:guid}")]
    [Authorize(Policy = Permissions.MasterDataAccess)]
    public async Task<IActionResult> DeleteQuestion(Guid id, CancellationToken ct)
    {
        var result = await ibcdService.DeleteQuestionAsync(id, ct);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }

    [HttpPost("questions/reorder")]
    [Authorize(Policy = Permissions.MasterDataAccess)]
    public async Task<IActionResult> ReorderQuestions([FromBody] List<Guid> orderedIds, CancellationToken ct)
        => ToActionResult(await ibcdService.ReorderQuestionsAsync(orderedIds, ct));

    [HttpGet("responses/{formResponseId:guid}/answers")]
    public async Task<IActionResult> GetAnswers(Guid formResponseId, CancellationToken ct)
        => ToActionResult(await ibcdService.GetAnswersAsync(formResponseId, ct));

    [HttpPut("answers")]
    public async Task<IActionResult> SaveAnswers([FromBody] IBCDSaveAnswersRequest request, CancellationToken ct)
        => ToActionResult(await ibcdService.SaveAnswersAsync(request, ct));
}
