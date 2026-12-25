using BrfOnline.Dtos;
using BrfOnline.Entities;
using FluentValidation;

namespace BrfOnline.Validation;

public sealed class IBCDQuestionUpsertValidator : AbstractValidator<IBCDQuestionUpsertRequest>
{
    public IBCDQuestionUpsertValidator()
    {
        RuleFor(x => x.FormTemplateId)
            .NotEqual(Guid.Empty).WithMessage("FormTemplateId wajib diisi.");

        RuleFor(x => x.Label)
            .NotEmpty().WithMessage("Pertanyaan IBCD wajib diisi.")
            .MaximumLength(500).WithMessage("Pertanyaan IBCD maksimal 500 karakter.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Deskripsi tambahan maksimal 500 karakter.");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Tipe pertanyaan tidak valid.");

        RuleFor(x => x.OrderIndex)
            .GreaterThanOrEqualTo(0).WithMessage("Urutan (OrderIndex) minimal 0.");

        RuleFor(x => x.Options)
            .Must(opts => opts.Any(o => o.IsActive && !string.IsNullOrWhiteSpace(o.Label)))
            .When(x => x.Type == IBCDQuestionType.Checkbox)
            .WithMessage("Pertanyaan bertipe Checkbox wajib memiliki minimal 1 opsi aktif.");

        RuleForEach(x => x.Options).ChildRules(opt =>
        {
            opt.RuleFor(o => o.Label)
                .NotEmpty().WithMessage("Label opsi wajib diisi.")
                .MaximumLength(300).WithMessage("Label opsi maksimal 300 karakter.");

            opt.RuleFor(o => o.OrderIndex)
                .GreaterThanOrEqualTo(0).WithMessage("Urutan opsi minimal 0.");
        }).When(x => x.Type == IBCDQuestionType.Checkbox);
    }
}

public sealed class IBCDSaveAnswersValidator : AbstractValidator<IBCDSaveAnswersRequest>
{
    public IBCDSaveAnswersValidator()
    {
        RuleFor(x => x.FormResponseId)
            .NotEqual(Guid.Empty).WithMessage("FormResponseId wajib diisi.");

        RuleFor(x => x.Answers)
            .NotNull().WithMessage("Daftar jawaban tidak boleh null.");

        RuleForEach(x => x.Answers).ChildRules(item =>
        {
            item.RuleFor(a => a.IBCDQuestionId)
                .NotEqual(Guid.Empty).WithMessage("IBCDQuestionId wajib diisi.");
        });
    }
}
