using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))); 

builder.Services.AddSwaggerGen();
// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();
var workout = new Workout();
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

app.MapPost("/exercises", async (AppDbContext db, Exercise newExercise) =>
{
    db.Exercises.Add(newExercise);
    await db.SaveChangesAsync();
    return Results.Created($"/exercises/{newExercise.Id}", newExercise);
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

app.MapPut("/exercises/{id}", async (AppDbContext db, int id, Exercise updatedExercise) =>
{
    var exercise = await db.Exercises.FindAsync(id);
    if (exercise == null)
    {
        return Results.NotFound();
    }
    exercise.Name = updatedExercise.Name;
    exercise.Sets = updatedExercise.Sets;
    exercise.Reps = updatedExercise.Reps;
    exercise.WeightKg = updatedExercise.WeightKg;
    exercise.BodyKg = updatedExercise.BodyKg;
    
    await db.SaveChangesAsync();
    return Results.Ok(exercise);
});
app.Run();


