public abstract class ExerciseWriteDto
{
    // Request data is untrusted. An empty default makes construction safe;
    // FluentValidation then returns a clear client error for an omitted name.
    public string Name { get; set; } = string.Empty;
    public int Sets { get; set; }
    public int Reps { get; set; }
    public double WeightKg { get; set; }
    public double BodyKg { get; set; }
}

public abstract class WorkoutWriteDto
{
    public string Name { get; set; } = string.Empty;
}
