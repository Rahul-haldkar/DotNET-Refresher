using AsyncParallelismDemo.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddHttpClient<UserProfileService>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ExternalApi:BaseUrl"]
        ?? "https://jsonplaceholder.typicode.com/");
    client.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    message = "Async/Await & Controlled Parallelism API is running.",
    endpoint = "POST /api/users/profiles",
    sampleRequest = new { userIds = new[] { "1", "2", "3" }, maxDegreeOfParallelism = 10 }
}));

app.MapControllers();

app.Run();
