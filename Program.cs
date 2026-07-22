using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
});
builder.Services.AddSwaggerGen();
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

app.MapGet("/exercises", async (AppDbContext db) =>
{
    return await db.Exercises.ToListAsync();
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

app.MapPost("/workouts", async (AppDbContext db, Workout newWorkout) =>
{
    db.Workouts.Add(newWorkout);
    await db.SaveChangesAsync();
    return Results.Created($"/workouts/{newWorkout.Id}", newWorkout);
});

app.MapPost("/workouts/{workoutId}/exercises", async (AppDbContext db, int workoutId, Exercise newExercise) =>
{
    var workout = await db.Workouts.FindAsync(workoutId);
    if (workout == null)
    {
        return Results.NotFound($"Workout {workoutId} not found.");
    }

    if (newExercise.Sets <= 0)
    {
        return Results.BadRequest("Sets must be greater than zero.");
    }
    if (newExercise.Reps <= 0)
    {
        return Results.BadRequest("Reps must be greater than zero.");
    }
    if (newExercise.WeightKg < 0)
    {
        return Results.BadRequest("Weight cannot be negative.");
    }

    newExercise.WorkoutId = workoutId;
    db.Exercises.Add(newExercise);
    await db.SaveChangesAsync();
    return Results.Created($"/exercises/{newExercise.Id}", newExercise);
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

app.MapPut("/exercises/{id}", async (AppDbContext db, int id, Exercise updatedExercise) =>
{
    var exercise = await db.Exercises.FindAsync(id);
    if (exercise == null)
    {
        return Results.NotFound();
    }
    if (updatedExercise.Sets <= 0)
    {
        return Results.BadRequest("Sets must be greater than zero.");
    }
    if (updatedExercise.Reps <= 0)
    {
        return Results.BadRequest("Reps must be greater than zero.");
    }
    if (updatedExercise.WeightKg < 0)
    {
        return Results.BadRequest("Weight cannot be negative.");
    }

    exercise.Name = updatedExercise.Name;
    exercise.Sets = updatedExercise.Sets;
    exercise.Reps = updatedExercise.Reps;
    exercise.WeightKg = updatedExercise.WeightKg;
    exercise.BodyKg = updatedExercise.BodyKg;

    await db.SaveChangesAsync();
    return Results.Ok(exercise);
});

app.MapPut("/workouts/{id}", async (AppDbContext db, int id, Workout updatedWorkout) =>
{
    var workout = await db.Workouts.FindAsync(id);
    if (workout == null)
    {
        return Results.NotFound();
    }
    
    workout.Name = updatedWorkout.Name;

    await db.SaveChangesAsync();
    return Results.Ok(workout);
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