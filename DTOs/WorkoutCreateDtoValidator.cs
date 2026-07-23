using FluentValidation;
public class WorkoutCreateDtoValidator : AbstractValidator<WorkoutCreateDto>
{
    public WorkoutCreateDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Workout name is required.")
            .MaximumLength(100).WithMessage("Workout name cannot exceed 100 characters.");
    }
}
