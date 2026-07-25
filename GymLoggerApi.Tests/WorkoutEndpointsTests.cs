using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;

namespace GymLoggerApi.Tests;

public class WorkoutEndpointsTests : IClassFixture<GymLoggerApiFactory>
{
    private readonly GymLoggerApiFactory _factory;
    private readonly HttpClient _client;

    public WorkoutEndpointsTests(GymLoggerApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateWorkout_Returns201_AndPersistsTheResource()
    {
        await _factory.ResetDatabaseAsync();

        var response = await _client.PostAsJsonAsync("/workouts", new { name = "Push day" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = await GetIdAsync(response);
        Assert.Equal($"/workouts/{id}", response.Headers.Location?.OriginalString);

        var getResponse = await _client.GetAsync($"/workouts/{id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Equal("Push day", (await GetJsonAsync(getResponse)).RootElement.GetProperty("name").GetString());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"name\":\"\"}")]
    [InlineData("{\"name\":\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\"}")]
    public async Task CreateWorkout_WithInvalidName_ReturnsFieldSpecific400(string payload)
    {
        await _factory.ResetDatabaseAsync();

        var response = await _client.PostAsync("/workouts", JsonContent(payload));

        await AssertValidationProblemAsync(response, "Name");
    }

    [Fact]
    public async Task UpdateWorkout_UpdatesValidData_AndRejectsInvalidDataWithoutChangingIt()
    {
        await _factory.ResetDatabaseAsync();
        var workoutId = await CreateWorkoutAsync("Push day");

        var updateResponse = await _client.PutAsJsonAsync($"/workouts/{workoutId}", new { name = "Upper body" });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var invalidResponse = await _client.PutAsync($"/workouts/{workoutId}", JsonContent("{\"name\":\"\"}"));
        await AssertValidationProblemAsync(invalidResponse, "Name");

        var getResponse = await _client.GetAsync($"/workouts/{workoutId}");
        Assert.Equal("Upper body", (await GetJsonAsync(getResponse)).RootElement.GetProperty("name").GetString());
    }

    [Fact]
    public async Task WorkoutWriteEndpoints_Return404ForAnUnknownWorkout_WhenPayloadIsValid()
    {
        await _factory.ResetDatabaseAsync();

        var updateResponse = await _client.PutAsJsonAsync("/workouts/999", new { name = "Upper body" });
        var deleteResponse = await _client.DeleteAsync("/workouts/999");

        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
    }

    [Fact]
    public async Task CollectionEndpoints_ReturnTheCreatedResources()
    {
        await _factory.ResetDatabaseAsync();
        var firstWorkoutId = await CreateWorkoutAsync("Leg day");
        await CreateWorkoutAsync("Push day");
        await CreateExerciseAsync(firstWorkoutId, "Squat");

        var workoutsResponse = await _client.GetAsync("/workouts");
        var exercisesResponse = await _client.GetAsync("/exercises");
        var nestedExercisesResponse = await _client.GetAsync($"/workouts/{firstWorkoutId}/exercises");

        Assert.Equal(HttpStatusCode.OK, workoutsResponse.StatusCode);
        Assert.Equal(2, (await GetJsonAsync(workoutsResponse)).RootElement.GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, exercisesResponse.StatusCode);
        Assert.Single((await GetJsonAsync(exercisesResponse)).RootElement.EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, nestedExercisesResponse.StatusCode);
        Assert.Single((await GetJsonAsync(nestedExercisesResponse)).RootElement.EnumerateArray());
    }

    [Fact]
    public async Task CreateExercise_UsesRouteWorkoutId_AndDoesNotAllowOverposting()
    {
        await _factory.ResetDatabaseAsync();
        var routeWorkoutId = await CreateWorkoutAsync("Leg day");
        var injectedWorkoutId = await CreateWorkoutAsync("Push day");

        var response = await _client.PostAsync($"/workouts/{routeWorkoutId}/exercises", JsonContent($$"""
            { "name": "Squat", "sets": 3, "reps": 8, "weightKg": 100, "bodyKg": 70, "workoutId": {{injectedWorkoutId}} }
            """));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var exercise = (await GetJsonAsync(response)).RootElement;
        Assert.Equal(routeWorkoutId, exercise.GetProperty("workoutId").GetInt32());

        var injectedWorkoutExercises = await _client.GetAsync($"/workouts/{injectedWorkoutId}/exercises");
        Assert.Empty((await GetJsonAsync(injectedWorkoutExercises)).RootElement.EnumerateArray());
    }

    [Theory]
    [InlineData("{\"name\":\"\",\"sets\":3,\"reps\":8,\"weightKg\":10,\"bodyKg\":70}", "Name")]
    [InlineData("{\"name\":\"Squat\",\"sets\":0,\"reps\":8,\"weightKg\":10,\"bodyKg\":70}", "Sets")]
    [InlineData("{\"name\":\"Squat\",\"sets\":3,\"reps\":0,\"weightKg\":10,\"bodyKg\":70}", "Reps")]
    [InlineData("{\"name\":\"Squat\",\"sets\":3,\"reps\":8,\"weightKg\":-1,\"bodyKg\":70}", "WeightKg")]
    [InlineData("{\"name\":\"Squat\",\"sets\":3,\"reps\":8,\"weightKg\":10,\"bodyKg\":-1}", "BodyKg")]
    public async Task CreateExercise_WithInvalidInput_ReturnsFieldSpecific400(string payload, string field)
    {
        await _factory.ResetDatabaseAsync();
        var workoutId = await CreateWorkoutAsync("Leg day");

        var response = await _client.PostAsync($"/workouts/{workoutId}/exercises", JsonContent(payload));

        await AssertValidationProblemAsync(response, field);
    }

    [Fact]
    public async Task CreateExercise_ValidatesBeforeLookingUpTheParentWorkout()
    {
        await _factory.ResetDatabaseAsync();

        var invalidResponse = await _client.PostAsync("/workouts/999/exercises", JsonContent("{\"name\":\"\",\"sets\":0,\"reps\":0}"));
        var missingParentResponse = await _client.PostAsJsonAsync("/workouts/999/exercises", new { name = "Squat", sets = 3, reps = 8, weightKg = 100, bodyKg = 70 });

        await AssertValidationProblemAsync(invalidResponse, "Name");
        Assert.Equal(HttpStatusCode.NotFound, missingParentResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateExercise_UpdatesValidData_AndInvalidDataDoesNotOverwriteIt()
    {
        await _factory.ResetDatabaseAsync();
        var workoutId = await CreateWorkoutAsync("Leg day");
        var exerciseId = await CreateExerciseAsync(workoutId, "Squat");

        var updateResponse = await _client.PutAsJsonAsync($"/exercises/{exerciseId}", new { name = "Front squat", sets = 4, reps = 6, weightKg = 80, bodyKg = 70 });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var invalidResponse = await _client.PutAsync($"/exercises/{exerciseId}", JsonContent("{\"name\":\"Front squat\",\"sets\":0,\"reps\":6,\"weightKg\":80,\"bodyKg\":70}"));
        await AssertValidationProblemAsync(invalidResponse, "Sets");

        var exercises = (await GetJsonAsync(await _client.GetAsync($"/workouts/{workoutId}/exercises"))).RootElement;
        var exercise = Assert.Single(exercises.EnumerateArray());
        Assert.Equal("Front squat", exercise.GetProperty("name").GetString());
        Assert.Equal(4, exercise.GetProperty("sets").GetInt32());
    }

    [Fact]
    public async Task DeleteExercise_RemovesOnlyThatExercise()
    {
        await _factory.ResetDatabaseAsync();
        var workoutId = await CreateWorkoutAsync("Leg day");
        var firstExerciseId = await CreateExerciseAsync(workoutId, "Squat");
        await CreateExerciseAsync(workoutId, "Lunge");

        var response = await _client.DeleteAsync($"/exercises/{firstExerciseId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var exercises = (await GetJsonAsync(await _client.GetAsync($"/workouts/{workoutId}/exercises"))).RootElement;
        var remaining = Assert.Single(exercises.EnumerateArray());
        Assert.Equal("Lunge", remaining.GetProperty("name").GetString());
    }

    [Fact]
    public async Task DeleteWorkout_CascadesToItsExercises()
    {
        await _factory.ResetDatabaseAsync();
        var workoutId = await CreateWorkoutAsync("Leg day");
        await CreateExerciseAsync(workoutId, "Squat");

        var deleteResponse = await _client.DeleteAsync($"/workouts/{workoutId}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/workouts/{workoutId}")).StatusCode);
        Assert.Empty((await GetJsonAsync(await _client.GetAsync("/exercises"))).RootElement.EnumerateArray());
    }

    private async Task<int> CreateWorkoutAsync(string name)
    {
        var response = await _client.PostAsJsonAsync("/workouts", new { name });
        response.EnsureSuccessStatusCode();
        return await GetIdAsync(response);
    }

    private async Task<int> CreateExerciseAsync(int workoutId, string name)
    {
        var response = await _client.PostAsJsonAsync($"/workouts/{workoutId}/exercises", new { name, sets = 3, reps = 8, weightKg = 100, bodyKg = 70 });
        response.EnsureSuccessStatusCode();
        return await GetIdAsync(response);
    }

    private static StringContent JsonContent(string payload) => new(payload, Encoding.UTF8, "application/json");

    private static async Task<int> GetIdAsync(HttpResponseMessage response) =>
        (await GetJsonAsync(response)).RootElement.GetProperty("id").GetInt32();

    private static async Task<JsonDocument> GetJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());

    private static async Task AssertValidationProblemAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = (await GetJsonAsync(response)).RootElement;
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
    }
}
