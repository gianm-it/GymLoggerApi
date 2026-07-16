var builder = WebApplication.CreateBuilder(args);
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

app.MapGet("/exercises", () =>
{
    return workout.Exercises;
}); 

app.MapPost("/exercises", (Exercise newExercise) =>
{
    workout.AddExercise(newExercise);
    return Results.Created($"/exercises", newExercise);
});

app.MapDelete("/exercises/{id}", (int id) =>
{
   var exercise = workout.Exercises.FirstOrDefault (e => e.Id == id);
   if (exercise == null)
    {
        return Results.NotFound();
    }
    workout.Exercises.Remove(exercise);
    return Results.NoContent();
});
app.Run();


