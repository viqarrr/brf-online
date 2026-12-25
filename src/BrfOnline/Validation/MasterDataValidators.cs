using BrfOnline.Dtos;
using FluentValidation;

namespace BrfOnline.Validation;

public sealed class RoleUpsertValidator : AbstractValidator<RoleUpsertRequest>
{
    public RoleUpsertValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Kode role wajib diisi.")
            .MaximumLength(50).WithMessage("Kode role maksimal 50 karakter.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nama role wajib diisi.")
            .MaximumLength(100).WithMessage("Nama role maksimal 100 karakter.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Deskripsi maksimal 500 karakter.");
    }
}

public sealed class DepartmentUpsertValidator : AbstractValidator<DepartmentUpsertRequest>
{
    public DepartmentUpsertValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Kode departemen wajib diisi.")
            .MaximumLength(50).WithMessage("Kode departemen maksimal 50 karakter.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nama departemen wajib diisi.")
            .MaximumLength(100).WithMessage("Nama departemen maksimal 100 karakter.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Deskripsi maksimal 500 karakter.");
    }
}

public sealed class CreateUserValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Nama lengkap wajib diisi.")
            .MaximumLength(100).WithMessage("Nama lengkap maksimal 100 karakter.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email wajib diisi.")
            .MaximumLength(50).WithMessage("Email maksimal 50 karakter.")
            .EmailAddress().WithMessage("Format email tidak valid.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Kata sandi wajib diisi.")
            .MinimumLength(6).WithMessage("Kata sandi minimal 6 karakter.");

        RuleFor(x => x.RoleId)
            .NotEqual(Guid.Empty).WithMessage("Role wajib dipilih.");

        RuleFor(x => x.DepartmentId)
            .NotEqual(Guid.Empty).WithMessage("Departemen wajib dipilih.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Deskripsi maksimal 500 karakter.");
    }
}

public sealed class UpdateUserValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Nama lengkap wajib diisi.")
            .MaximumLength(100).WithMessage("Nama lengkap maksimal 100 karakter.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email wajib diisi.")
            .MaximumLength(50).WithMessage("Email maksimal 50 karakter.")
            .EmailAddress().WithMessage("Format email tidak valid.");

        RuleFor(x => x.NewPassword)
            .MinimumLength(6)
            .When(x => !string.IsNullOrEmpty(x.NewPassword))
            .WithMessage("Kata sandi baru minimal 6 karakter.");

        RuleFor(x => x.RoleId)
            .NotEqual(Guid.Empty).WithMessage("Role wajib dipilih.");

        RuleFor(x => x.DepartmentId)
            .NotEqual(Guid.Empty).WithMessage("Departemen wajib dipilih.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Deskripsi maksimal 500 karakter.");
    }
}
