using RCLasertag_api.Repositories;
using RCLasertag_api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Singleton, så mock-listen overlever mellem requests
builder.Services.AddSingleton<IPlayersRepository, PlayersRepository>();
builder.Services.AddSingleton<IMatchesRepository, MatchesRepository>();
builder.Services.AddSingleton<SessionStore>();

// Jokes til forsiden hentes fra API Ninjas (nøgle i ApiNinjas:ApiKey)
builder.Services.AddHttpClient<IJokeService, JokeService>(client =>
    client.Timeout = TimeSpan.FromSeconds(5));

// Frontenden ligger i et andet repo og kører på en anden port/domæne,
// så API'en skal tillade kald derfra
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// CORS skal stå før HTTPS-redirect, ellers mangler redirect-svaret CORS-headeren
app.UseCors("AllowAll");

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
