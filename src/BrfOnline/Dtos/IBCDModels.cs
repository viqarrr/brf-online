using BrfOnline.Entities;

namespace BrfOnline.Dtos;

public static class IBCDDefaults
{
    public static readonly Guid DefaultFormTemplateId = Guid.Parse("66666666-6666-6666-6666-666666660001");
}

public sealed record IBCDQuestionOptionDto(
    Guid Id,
    Guid IBCDQuestionId,
    string Label,
    int OrderIndex,
    bool IsActive);

public sealed record IBCDQuestionDto(
    Guid Id,
    Guid FormTemplateId,
    Guid? ParentQuestionId,
    string Label,
    string? Description,
    IBCDQuestionType Type,
    int OrderIndex,
    bool IsRequired,
    bool IsActive,
    List<IBCDQuestionOptionDto> Options,
    List<IBCDQuestionDto> SubQuestions,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class IBCDQuestionOptionUpsertRequest
{
    public Guid? Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class IBCDQuestionUpsertRequest
{
    public Guid FormTemplateId { get; set; } = IBCDDefaults.DefaultFormTemplateId;
    public Guid? ParentQuestionId { get; set; }
    public string Label { get; set; } = string.Empty;
    public string? Description { get; set; }
    public IBCDQuestionType Type { get; set; } = IBCDQuestionType.LongText;
    public int OrderIndex { get; set; } = 1;
    public bool IsRequired { get; set; }
    public bool IsActive { get; set; } = true;
    public List<IBCDQuestionOptionUpsertRequest> Options { get; set; } = [];
}

public sealed class IBCDQuestionQuery
{
    public Guid? FormTemplateId { get; set; }
    public bool IncludeInactive { get; set; }
    public string? Search { get; set; }
}

public sealed class IBCDAnswerItemRequest
{
    public Guid IBCDQuestionId { get; set; }
    public string? TextValue { get; set; }
    public List<Guid> SelectedOptionIds { get; set; } = [];
}

public sealed class IBCDSaveAnswersRequest
{
    public Guid FormResponseId { get; set; }
    public List<IBCDAnswerItemRequest> Answers { get; set; } = [];
}

public sealed record IBCDAnswerDto(
    Guid Id,
    Guid FormResponseId,
    Guid IBCDQuestionId,
    string? TextValue,
    Guid? SelectedOptionId,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
