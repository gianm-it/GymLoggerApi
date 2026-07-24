using FluentValidation;

public abstract class ExerciseWriteDtoValidator<TDto> : AbstractValidator<TDto>
    where TDto : ExerciseWriteDto
{
    protected ExerciseWriteDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required.")
            .MaximumLength(100).WithMessage("Name cannot exceed 100 characters.");
        RuleFor(x => x.Sets).GreaterThan(0).WithMessage("Sets must be greater than 0.");
        RuleFor(x => x.Reps).GreaterThan(0).WithMessage("Reps must be greater than 0.");
        RuleFor(x => x.WeightKg).GreaterThanOrEqualTo(0).WithMessage("WeightKg must be greater than or equal to 0.");
        RuleFor(x => x.BodyKg).GreaterThanOrEqualTo(0).WithMessage("BodyKg must be greater than or equal to 0.");
    }
}

public abstract class WorkoutWriteDtoValidator<TDto> : AbstractValidator<TDto>
    where TDto : WorkoutWriteDto
{
    protected WorkoutWriteDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Workout name is required.")
            .MaximumLength(100).WithMessage("Workout name cannot exceed 100 characters.");
    }
}
