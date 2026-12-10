using Microsoft.AspNetCore.Authentication;
using RCLasertag_api.Repositories;
using RCLasertag_api.Security;
using RCLasertag_api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<OpenApiLogin>());

// Singleton, så mock-listen overlever mellem requests
builder.Services.AddSingleton<IPlayersRepository, PlayersRepository>();
builder.Services.AddSingleton<IMatchesRepository, MatchesRepository>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<SessionStore>();

builder.Services.AddAuthentication(SessionAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(SessionAuthenticationHandler.SchemeName, null);

builder.Services.AddHttpClient<IJokeService, JokeService>(client =>
    client.Timeout = TimeSpan.FromSeconds(5));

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
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "RCLasertag API"));
}

app.UseCors("AllowAll");

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
