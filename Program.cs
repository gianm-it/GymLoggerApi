using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
});
builder.Services.AddSwaggerGen();
// Add NuGet
builder.Services.AddScoped<IValidator<ExerciseCreateDto>, ExerciseCreateDtoValidator>();
builder.Services.AddScoped<IValidator<WorkoutCreateDto>, WorkoutCreateDtoValidator>();
builder.Services.AddScoped<IValidator<ExerciseUpdateDto>, ExerciseUpdateDtoValidator>();
builder.Services.AddScoped<IValidator<WorkoutUpdateDto>, WorkoutUpdateDtoValidator>();

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapPost("/workouts", async (AppDbContext db, WorkoutCreateDto dto, IValidator<WorkoutCreateDto> validator) =>
{
    var validation = await validator.ValidateAsync(dto);
    if (!validation.IsValid) return Results.BadRequest(validation.Errors.Select(e => e.ErrorMessage));

    var workout = new Workout(dto.Name);
    db.Workouts.Add(workout);

    await db.SaveChangesAsync();
    return Results.Created($"/workouts/{workout.Id}", workout);
});

app.MapPost("/workouts/{workoutId}/exercises", async (AppDbContext db, int workoutId, ExerciseCreateDto dto, IValidator<ExerciseCreateDto> validator) =>
{
    var workout = await db.Workouts.FindAsync(workoutId);
    if (workout == null) return Results.NotFound();

    var validation = await validator.ValidateAsync(dto);
    if (!validation.IsValid) return Results.BadRequest(validation.Errors.Select(e => e.ErrorMessage));

    var exercise = new Exercise(dto.Name, dto.Sets, dto.Reps, dto.WeightKg, dto.BodyKg) { WorkoutId = workoutId };
    db.Exercises.Add(exercise);

    await db.SaveChangesAsync();
    return Results.Created($"/exercises/{exercise.Id}", exercise);
});

app.MapGet("/exercises", async (AppDbContext db) =>
{
    return await db.Exercises.ToListAsync();
});

app.MapGet("/workouts/{workoutId}/exercises", async (AppDbContext db, int workoutId) =>
{
    var exercises = await db.Exercises
        .Where(e => e.WorkoutId == workoutId)
        .ToListAsync();
    return exercises;
});

app.MapGet("/workouts/{id}", async (AppDbContext db, int id) =>
{
    var workout = await db.Workouts
        .Include(w => w.Exercises)
        .FirstOrDefaultAsync(w => w.Id == id);

    if (workout == null)
    {
        return Results.NotFound();
    }

    return Results.Ok(workout);
});

app.MapGet("/workouts", async (AppDbContext db) =>
{
    return await db.Workouts.ToListAsync();
});

app.MapPut("/workouts/{id}", async (AppDbContext db, int id, WorkoutUpdateDto dto, IValidator<WorkoutUpdateDto> validator) =>
{
    var workout = await db.Workouts.FindAsync(id);
    if (workout == null)
    {
        return Results.NotFound();
    }

    var validation = await validator.ValidateAsync(dto);
    if (!validation.IsValid) return Results.BadRequest(validation.Errors.Select(e => e.ErrorMessage));
    workout.Name = dto.Name;
    await db.SaveChangesAsync();
    return Results.Ok(workout);
});
app.MapPut("/exercises/{id}", async (AppDbContext db, int id, ExerciseUpdateDto updatedExerciseDto, IValidator<ExerciseUpdateDto> validator) =>
{
    var exercise = await db.Exercises.FindAsync(id);
    if (exercise == null)
    {
        return Results.NotFound();
    }
    var validation = await validator.ValidateAsync(updatedExerciseDto);
    if (!validation.IsValid) return Results.BadRequest(validation.Errors.Select(e => e.ErrorMessage));
    exercise.Name = updatedExerciseDto.Name;
    exercise.Sets = updatedExerciseDto.Sets;
    exercise.Reps = updatedExerciseDto.Reps;
    exercise.WeightKg = updatedExerciseDto.WeightKg;
    exercise.BodyKg = updatedExerciseDto.BodyKg;
    await db.SaveChangesAsync();
    return Results.Ok(exercise);
});

app.MapDelete("/exercises/{id}", async (AppDbContext db, int id) =>
{
    var exercise = await db.Exercises.FindAsync(id);
    if (exercise == null)
    {
        return Results.NotFound();
    }
    db.Exercises.Remove(exercise);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.MapDelete("/workouts/{id}", async (AppDbContext db, int id) =>
{
    var workout = await db.Workouts.FindAsync(id);
    if (workout == null)
    {
        return Results.NotFound();
    }
    db.Workouts.Remove(workout);
    await db.SaveChangesAsync();
    return Results.NoContent();
});
app.Run();
