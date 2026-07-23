using FluentValidation;

public class WorkoutUpdateDtoValidator : AbstractValidator<WorkoutUpdateDto>
{
    public WorkoutUpdateDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(100).WithMessage("Name cannot exceed 100 characters.");
    }
}
