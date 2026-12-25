using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Validation;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Services.IBCD;

/// <summary>
/// Service CRUD pertanyaan dinamis IBCD (long text, checkbox, sub-pertanyaan group a/b/c)
/// serta penyimpanan jawaban berbasis EF Core.
/// </summary>
public sealed class IBCDService(IDbContextFactory<AppDbContext> dbFactory) : IIBCDService
{
    private static readonly IBCDQuestionUpsertValidator QuestionValidator = new();
    private static readonly IBCDSaveAnswersValidator AnswersValidator = new();

    public async Task<ApiResult<List<IBCDQuestionDto>>> GetQuestionsTreeAsync(
        IBCDQuestionQuery query,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var q = db.IBCDQuestions
            .AsNoTracking()
            .Include(x => x.Options)
            .AsQueryable();

        if (query.FormTemplateId.HasValue && query.FormTemplateId.Value != Guid.Empty)
        {
            var templateId = query.FormTemplateId.Value;
            q = q.Where(x => x.FormTemplateId == templateId);
        }

        if (!query.IncludeInactive)
        {
            q = q.Where(x => x.IsActive);
        }

        var all = await q
            .OrderBy(x => x.OrderIndex)
            .ThenBy(x => x.CreatedAt)
            .ToListAsync(ct);

        var term = string.IsNullOrWhiteSpace(query.Search)
            ? null
            : query.Search.Trim().ToLowerInvariant();

        var childrenByParent = all
            .Where(x => x.ParentQuestionId.HasValue)
            .GroupBy(x => x.ParentQuestionId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(c => c.OrderIndex).ThenBy(c => c.CreatedAt).ToList());

        var roots = all
            .Where(x => !x.ParentQuestionId.HasValue)
            .OrderBy(x => x.OrderIndex)
            .ThenBy(x => x.CreatedAt)
            .Select(r => MapTree(r, childrenByParent, query.IncludeInactive, term))
            .Where(dto => dto is not null)
            .Cast<IBCDQuestionDto>()
            .ToList();

        return ApiResult<List<IBCDQuestionDto>>.Success(roots);
    }

    public async Task<ApiResult<IBCDQuestionDto>> GetQuestionByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.IBCDQuestions
            .AsNoTracking()
            .Include(x => x.Options)
            .Include(x => x.SubQuestions)
                .ThenInclude(s => s.Options)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        return entity is null
            ? ApiResult<IBCDQuestionDto>.Failure(404, "Pertanyaan IBCD tidak ditemukan.")
            : ApiResult<IBCDQuestionDto>.Success(MapSingle(entity));
    }

    public async Task<ApiResult<IBCDQuestionDto>> CreateQuestionAsync(
        IBCDQuestionUpsertRequest request,
        CancellationToken ct = default)
    {
        var validation = QuestionValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<IBCDQuestionDto>.Failure(
                422,
                "Validasi pertanyaan IBCD gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);

        if (request.ParentQuestionId.HasValue)
        {
            var parentError = await ValidateParentAsync(db, null, request.ParentQuestionId.Value, request.FormTemplateId, ct);
            if (parentError is not null)
            {
                return parentError;
            }
        }

        var now = DateTime.UtcNow;
        var entity = new IBCDQuestion
        {
            Id = Guid.NewGuid(),
            FormTemplateId = request.FormTemplateId,
            ParentQuestionId = request.ParentQuestionId,
            Label = request.Label.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Type = request.Type,
            OrderIndex = request.OrderIndex,
            IsRequired = request.Type != IBCDQuestionType.Group && request.IsRequired,
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        if (request.Type == IBCDQuestionType.Checkbox)
        {
            foreach (var opt in request.Options.OrderBy(o => o.OrderIndex))
            {
                entity.Options.Add(new IBCDQuestionOption
                {
                    Id = Guid.NewGuid(),
                    IBCDQuestionId = entity.Id,
                    Label = opt.Label.Trim(),
                    OrderIndex = opt.OrderIndex,
                    IsActive = opt.IsActive,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
        }

        db.IBCDQuestions.Add(entity);
        await db.SaveChangesAsync(ct);

        return ApiResult<IBCDQuestionDto>.Success(MapSingle(entity), 201);
    }

    public async Task<ApiResult<IBCDQuestionDto>> UpdateQuestionAsync(
        Guid id,
        IBCDQuestionUpsertRequest request,
        CancellationToken ct = default)
    {
        var validation = QuestionValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<IBCDQuestionDto>.Failure(
                422,
                "Validasi pertanyaan IBCD gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.IBCDQuestions
            .Include(x => x.Options)
            .Include(x => x.SubQuestions)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (entity is null)
        {
            return ApiResult<IBCDQuestionDto>.Failure(404, "Pertanyaan IBCD tidak ditemukan.");
        }

        if (request.ParentQuestionId.HasValue)
        {
            var parentError = await ValidateParentAsync(db, id, request.ParentQuestionId.Value, request.FormTemplateId, ct);
            if (parentError is not null)
            {
                return parentError;
            }
        }

        if (request.Type != IBCDQuestionType.Group && entity.SubQuestions.Count > 0)
        {
            return ApiResult<IBCDQuestionDto>.Failure(
                409,
                "Pertanyaan yang memiliki sub-pertanyaan harus tetap bertipe Group.");
        }

        var now = DateTime.UtcNow;
        entity.FormTemplateId = request.FormTemplateId;
        entity.ParentQuestionId = request.ParentQuestionId;
        entity.Label = request.Label.Trim();
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        entity.Type = request.Type;
        entity.OrderIndex = request.OrderIndex;
        entity.IsRequired = request.Type != IBCDQuestionType.Group && request.IsRequired;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = now;

        if (request.Type == IBCDQuestionType.Checkbox)
        {
            await ReconcileOptionsAsync(db, entity, request.Options, now, ct);
        }
        else if (entity.Options.Count > 0)
        {
            var optionIds = entity.Options.Select(o => o.Id).ToList();
            var usedOptionIds = await db.IBCDAnswers
                .Where(a => a.SelectedOptionId.HasValue && optionIds.Contains(a.SelectedOptionId.Value))
                .Select(a => a.SelectedOptionId!.Value)
                .Distinct()
                .ToListAsync(ct);
            var usedSet = usedOptionIds.ToHashSet();

            foreach (var opt in entity.Options.ToList())
            {
                if (usedSet.Contains(opt.Id))
                {
                    opt.IsActive = false;
                    opt.UpdatedAt = now;
                }
                else
                {
                    db.IBCDQuestionOptions.Remove(opt);
                }
            }
        }

        await db.SaveChangesAsync(ct);
        return ApiResult<IBCDQuestionDto>.Success(MapSingle(entity));
    }

    public async Task<ApiResult<bool>> DeleteQuestionAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.IBCDQuestions
            .Include(x => x.Options)
            .Include(x => x.SubQuestions)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (entity is null)
        {
            return ApiResult<bool>.Failure(404, "Pertanyaan IBCD tidak ditemukan.");
        }

        var subIds = entity.SubQuestions.Select(s => s.Id).ToList();
        var allIds = new List<Guid>(subIds) { entity.Id };

        var hasAnswers = await db.IBCDAnswers.AnyAsync(a => allIds.Contains(a.IBCDQuestionId), ct);
        if (hasAnswers || subIds.Count > 0)
        {
            // Soft delete agar data historis jawaban & struktur sub-pertanyaan tetap aman.
            var now = DateTime.UtcNow;
            entity.IsActive = false;
            entity.UpdatedAt = now;
            foreach (var sub in entity.SubQuestions)
            {
                sub.IsActive = false;
                sub.UpdatedAt = now;
            }

            await db.SaveChangesAsync(ct);
            return ApiResult<bool>.Success(true);
        }

        db.IBCDQuestions.Remove(entity);
        await db.SaveChangesAsync(ct);
        return ApiResult<bool>.Success(true);
    }

    public async Task<ApiResult<bool>> ReorderQuestionsAsync(IReadOnlyList<Guid> orderedIds, CancellationToken ct = default)
    {
        if (orderedIds.Count == 0)
        {
            return ApiResult<bool>.Success(true);
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var distinctIds = orderedIds.Distinct().ToList();
        var entities = await db.IBCDQuestions
            .Where(x => distinctIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);

        if (entities.Count == 0)
        {
            return ApiResult<bool>.Failure(404, "Pertanyaan IBCD tidak ditemukan.");
        }

        var now = DateTime.UtcNow;
        for (var i = 0; i < distinctIds.Count; i++)
        {
            if (entities.TryGetValue(distinctIds[i], out var entity))
            {
                entity.OrderIndex = i + 1;
                entity.UpdatedAt = now;
            }
        }

        await db.SaveChangesAsync(ct);
        return ApiResult<bool>.Success(true);
    }

    public async Task<ApiResult<List<IBCDAnswerDto>>> GetAnswersAsync(Guid formResponseId, CancellationToken ct = default)
    {
        if (formResponseId == Guid.Empty)
        {
            return ApiResult<List<IBCDAnswerDto>>.Failure(422, "FormResponseId wajib diisi.");
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var items = await db.IBCDAnswers
            .AsNoTracking()
            .Where(a => a.FormResponseId == formResponseId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => new IBCDAnswerDto(
                a.Id,
                a.FormResponseId,
                a.IBCDQuestionId,
                a.TextValue,
                a.SelectedOptionId,
                a.CreatedAt,
                a.UpdatedAt))
            .ToListAsync(ct);

        return ApiResult<List<IBCDAnswerDto>>.Success(items);
    }

    public async Task<ApiResult<List<IBCDAnswerDto>>> SaveAnswersAsync(
        IBCDSaveAnswersRequest request,
        CancellationToken ct = default)
    {
        var validation = AnswersValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<List<IBCDAnswerDto>>.Failure(
                422,
                "Validasi jawaban IBCD gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var questionIds = request.Answers.Select(a => a.IBCDQuestionId).Distinct().ToList();

        var questions = await db.IBCDQuestions
            .AsNoTracking()
            .Include(q => q.Options)
            .Where(q => questionIds.Contains(q.Id))
            .ToDictionaryAsync(q => q.Id, ct);

        foreach (var item in request.Answers)
        {
            if (!questions.TryGetValue(item.IBCDQuestionId, out var question))
            {
                return ApiResult<List<IBCDAnswerDto>>.Failure(
                    404,
                    $"Pertanyaan IBCD dengan ID {item.IBCDQuestionId} tidak ditemukan.");
            }

            if (question.Type == IBCDQuestionType.Group)
            {
                return ApiResult<List<IBCDAnswerDto>>.Failure(
                    422,
                    $"Pertanyaan \"{question.Label}\" bertipe Group dan tidak menerima jawaban langsung.");
            }

            if (question.IsRequired && question.IsActive)
            {
                var hasValue = question.Type switch
                {
                    IBCDQuestionType.LongText => !string.IsNullOrWhiteSpace(item.TextValue),
                    IBCDQuestionType.Checkbox => item.SelectedOptionIds.Count > 0,
                    _ => true
                };

                if (!hasValue)
                {
                    return ApiResult<List<IBCDAnswerDto>>.Failure(
                        422,
                        $"Pertanyaan wajib \"{question.Label}\" belum dijawab.");
                }
            }

            if (question.Type == IBCDQuestionType.Checkbox)
            {
                var validOptionIds = question.Options.Select(o => o.Id).ToHashSet();
                var invalidOpt = item.SelectedOptionIds.FirstOrDefault(oid => !validOptionIds.Contains(oid));
                if (invalidOpt != Guid.Empty)
                {
                    return ApiResult<List<IBCDAnswerDto>>.Failure(
                        422,
                        $"Opsi {invalidOpt} bukan milik pertanyaan \"{question.Label}\".");
                }
            }
        }

        var existingAnswers = await db.IBCDAnswers
            .Where(a => a.FormResponseId == request.FormResponseId && questionIds.Contains(a.IBCDQuestionId))
            .ToListAsync(ct);

        db.IBCDAnswers.RemoveRange(existingAnswers);

        var now = DateTime.UtcNow;
        var created = new List<IBCDAnswer>();

        foreach (var item in request.Answers)
        {
            var question = questions[item.IBCDQuestionId];

            if (question.Type == IBCDQuestionType.LongText)
            {
                var text = string.IsNullOrWhiteSpace(item.TextValue) ? null : item.TextValue.Trim();
                if (text is null)
                {
                    continue;
                }

                created.Add(new IBCDAnswer
                {
                    Id = Guid.NewGuid(),
                    FormResponseId = request.FormResponseId,
                    IBCDQuestionId = question.Id,
                    TextValue = text,
                    SelectedOptionId = null,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
            else if (question.Type == IBCDQuestionType.Checkbox)
            {
                foreach (var optionId in item.SelectedOptionIds.Distinct())
                {
                    created.Add(new IBCDAnswer
                    {
                        Id = Guid.NewGuid(),
                        FormResponseId = request.FormResponseId,
                        IBCDQuestionId = question.Id,
                        TextValue = null,
                        SelectedOptionId = optionId,
                        CreatedAt = now,
                        UpdatedAt = now
                    });
                }
            }
        }

        if (created.Count > 0)
        {
            db.IBCDAnswers.AddRange(created);
        }

        await db.SaveChangesAsync(ct);

        var dtos = created
            .Select(a => new IBCDAnswerDto(
                a.Id,
                a.FormResponseId,
                a.IBCDQuestionId,
                a.TextValue,
                a.SelectedOptionId,
                a.CreatedAt,
                a.UpdatedAt))
            .ToList();

        return ApiResult<List<IBCDAnswerDto>>.Success(dtos);
    }

    private static async Task<ApiResult<IBCDQuestionDto>?> ValidateParentAsync(
        AppDbContext db,
        Guid? selfId,
        Guid parentId,
        Guid formTemplateId,
        CancellationToken ct)
    {
        if (selfId.HasValue && selfId.Value == parentId)
        {
            return ApiResult<IBCDQuestionDto>.Failure(422, "Pertanyaan tidak boleh menjadi induk bagi dirinya sendiri.");
        }

        var parent = await db.IBCDQuestions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == parentId, ct);
        if (parent is null)
        {
            return ApiResult<IBCDQuestionDto>.Failure(404, "Pertanyaan induk (ParentQuestion) tidak ditemukan.");
        }

        if (parent.FormTemplateId != formTemplateId)
        {
            return ApiResult<IBCDQuestionDto>.Failure(422, "Pertanyaan induk harus berasal dari FormTemplate yang sama.");
        }

        if (parent.Type != IBCDQuestionType.Group)
        {
            return ApiResult<IBCDQuestionDto>.Failure(422, "Pertanyaan induk harus bertipe Group.");
        }

        return null;
    }

    private static async Task ReconcileOptionsAsync(
        AppDbContext db,
        IBCDQuestion entity,
        List<IBCDQuestionOptionUpsertRequest> incoming,
        DateTime now,
        CancellationToken ct)
    {
        var existingById = entity.Options.ToDictionary(o => o.Id);
        var keptIds = new HashSet<Guid>();

        foreach (var optReq in incoming.OrderBy(o => o.OrderIndex))
        {
            if (optReq.Id.HasValue && existingById.TryGetValue(optReq.Id.Value, out var existing))
            {
                existing.Label = optReq.Label.Trim();
                existing.OrderIndex = optReq.OrderIndex;
                existing.IsActive = optReq.IsActive;
                existing.UpdatedAt = now;
                keptIds.Add(existing.Id);
            }
            else
            {
                var added = new IBCDQuestionOption
                {
                    Id = Guid.NewGuid(),
                    IBCDQuestionId = entity.Id,
                    Label = optReq.Label.Trim(),
                    OrderIndex = optReq.OrderIndex,
                    IsActive = optReq.IsActive,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                entity.Options.Add(added);
                db.IBCDQuestionOptions.Add(added);
                keptIds.Add(added.Id);
            }
        }

        var removed = entity.Options.Where(o => !keptIds.Contains(o.Id)).ToList();
        if (removed.Count == 0)
        {
            return;
        }

        var removedIds = removed.Select(o => o.Id).ToList();
        var usedIds = await db.IBCDAnswers
            .Where(a => a.SelectedOptionId.HasValue && removedIds.Contains(a.SelectedOptionId.Value))
            .Select(a => a.SelectedOptionId!.Value)
            .Distinct()
            .ToListAsync(ct);
        var usedSet = usedIds.ToHashSet();

        foreach (var opt in removed)
        {
            if (usedSet.Contains(opt.Id))
            {
                opt.IsActive = false;
                opt.UpdatedAt = now;
            }
            else
            {
                db.IBCDQuestionOptions.Remove(opt);
                entity.Options.Remove(opt);
            }
        }
    }

    private static IBCDQuestionDto? MapTree(
        IBCDQuestion q,
        Dictionary<Guid, List<IBCDQuestion>> childrenByParent,
        bool includeInactive,
        string? term)
    {
        var subs = childrenByParent.TryGetValue(q.Id, out var rawSubs)
            ? rawSubs
                .Select(c => MapTree(c, childrenByParent, includeInactive, term))
                .Where(c => c is not null)
                .Cast<IBCDQuestionDto>()
                .ToList()
            : [];

        if (term is not null)
        {
            var selfMatches = q.Label.ToLowerInvariant().Contains(term)
                || (q.Description != null && q.Description.ToLowerInvariant().Contains(term));
            if (!selfMatches && subs.Count == 0)
            {
                return null;
            }
        }

        var options = q.Options
            .Where(o => includeInactive || o.IsActive)
            .OrderBy(o => o.OrderIndex)
            .Select(o => new IBCDQuestionOptionDto(o.Id, o.IBCDQuestionId, o.Label, o.OrderIndex, o.IsActive))
            .ToList();

        return new IBCDQuestionDto(
            q.Id,
            q.FormTemplateId,
            q.ParentQuestionId,
            q.Label,
            q.Description,
            q.Type,
            q.OrderIndex,
            q.IsRequired,
            q.IsActive,
            options,
            subs,
            q.CreatedAt,
            q.UpdatedAt);
    }

    private static IBCDQuestionDto MapSingle(IBCDQuestion q)
        => new(
            q.Id,
            q.FormTemplateId,
            q.ParentQuestionId,
            q.Label,
            q.Description,
            q.Type,
            q.OrderIndex,
            q.IsRequired,
            q.IsActive,
            q.Options
                .OrderBy(o => o.OrderIndex)
                .Select(o => new IBCDQuestionOptionDto(o.Id, o.IBCDQuestionId, o.Label, o.OrderIndex, o.IsActive))
                .ToList(),
            q.SubQuestions
                .OrderBy(s => s.OrderIndex)
                .Select(MapSingle)
                .ToList(),
            q.CreatedAt,
            q.UpdatedAt);
}
