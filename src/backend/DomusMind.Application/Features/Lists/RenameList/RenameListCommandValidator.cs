using DomusMind.Application.Abstractions.Validation;

namespace DomusMind.Application.Features.Lists.RenameList;

public sealed class RenameListCommandValidator : IValidator<RenameListCommand>
{
    public const string NameRequired = "list_name_required";

    public Task<ValidationResult> Validate(RenameListCommand instance, CancellationToken cancellationToken)
        => Task.FromResult(string.IsNullOrWhiteSpace(instance.NewName)
            ? ValidationResult.Failure(NameRequired)
            : ValidationResult.Success());
}
