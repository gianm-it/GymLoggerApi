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
builder.Services.AddScoped<IValidator<ExerciseCreateDto>, ExerciseCreateDtoValidator>();
builder.Services.AddScoped<IValidator<WorkoutCreateDto>, WorkoutCreateDtoValidator>();
builder.Services.AddScoped<IValidator<ExerciseUpdateDto>, ExerciseUpdateDtoValidator>();
builder.Services.AddScoped<IValidator<WorkoutUpdateDto>, WorkoutUpdateDtoValidator>();
builder.Services.AddOpenApi();

var app = builder.Build();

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
    if (!validation.IsValid) return Results.ValidationProblem(validation.ToErrorDictionary());

    var workout = new Workout(dto.Name);
    db.Workouts.Add(workout);
    await db.SaveChangesAsync();
    return Results.Created($"/workouts/{workout.Id}", workout);
});

app.MapPost("/workouts/{workoutId}/exercises", async (AppDbContext db, int workoutId, ExerciseCreateDto dto, IValidator<ExerciseCreateDto> validator) =>
{
    var validation = await validator.ValidateAsync(dto);
    if (!validation.IsValid) return Results.ValidationProblem(validation.ToErrorDictionary());

    var workout = await db.Workouts.FindAsync(workoutId);
    if (workout == null) return Results.NotFound();

    var exercise = new Exercise(dto.Name, dto.Sets, dto.Reps, dto.WeightKg, dto.BodyKg) { WorkoutId = workoutId };
    db.Exercises.Add(exercise);
    await db.SaveChangesAsync();
    return Results.Created($"/exercises/{exercise.Id}", exercise);
});

app.MapGet("/exercises", async (AppDbContext db) => await db.Exercises.ToListAsync());

app.MapGet("/workouts/{workoutId}/exercises", async (AppDbContext db, int workoutId) =>
    await db.Exercises.Where(e => e.WorkoutId == workoutId).ToListAsync());

app.MapGet("/workouts/{id}", async (AppDbContext db, int id) =>
{
    var workout = await db.Workouts.Include(w => w.Exercises).FirstOrDefaultAsync(w => w.Id == id);
    return workout is null ? Results.NotFound() : Results.Ok(workout);
});

app.MapGet("/workouts", async (AppDbContext db) => await db.Workouts.ToListAsync());

app.MapPut("/workouts/{id}", async (AppDbContext db, int id, WorkoutUpdateDto dto, IValidator<WorkoutUpdateDto> validator) =>
{
    var validation = await validator.ValidateAsync(dto);
    if (!validation.IsValid) return Results.ValidationProblem(validation.ToErrorDictionary());

    var workout = await db.Workouts.FindAsync(id);
    if (workout == null) return Results.NotFound();

    workout.Name = dto.Name;
    await db.SaveChangesAsync();
    return Results.Ok(workout);
});

app.MapPut("/exercises/{id}", async (AppDbContext db, int id, ExerciseUpdateDto dto, IValidator<ExerciseUpdateDto> validator) =>
{
    var validation = await validator.ValidateAsync(dto);
    if (!validation.IsValid) return Results.ValidationProblem(validation.ToErrorDictionary());

    var exercise = await db.Exercises.FindAsync(id);
    if (exercise == null) return Results.NotFound();

    exercise.Name = dto.Name;
    exercise.Sets = dto.Sets;
    exercise.Reps = dto.Reps;
    exercise.WeightKg = dto.WeightKg;
    exercise.BodyKg = dto.BodyKg;
    await db.SaveChangesAsync();
    return Results.Ok(exercise);
});

app.MapDelete("/exercises/{id}", async (AppDbContext db, int id) =>
{
    var exercise = await db.Exercises.FindAsync(id);
    if (exercise == null) return Results.NotFound();

    db.Exercises.Remove(exercise);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.MapDelete("/workouts/{id}", async (AppDbContext db, int id) =>
{
    var workout = await db.Workouts.FindAsync(id);
    if (workout == null) return Results.NotFound();

    db.Workouts.Remove(workout);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();

public partial class Program;
