using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using RCLasertag_api.Data;
using RCLasertag_api.MockData;
using RCLasertag_api.Repositories;
using RCLasertag_api.Security;
using RCLasertag_api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<OpenApiLogin>();
    options.AddOperationTransformer<OpenApiLogin>();
});
builder.Services.AddRouting(options => options.LowercaseUrls = true);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("Database"),
        // Den gratis database på Azure holder pause, når ingen bruger den. Prøv igen, mens den vågner.
        sqlServer => sqlServer.EnableRetryOnFailure()));

builder.Services.AddScoped<IPlayersRepository, PlayersRepository>();
builder.Services.AddScoped<IMatchesRepository, MatchesRepository>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<SessionStore>();

builder.Services.AddAuthentication(SessionAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(SessionAuthenticationHandler.SchemeName, null);

builder.Services.AddHttpClient<IJokeService, JokeService>(client =>
    client.Timeout = TimeSpan.FromSeconds(5));

// Kun vores egen frontend må kalde API'en fra en browser. Under udvikling må alle.
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    policy.AllowAnyHeader().AllowAnyMethod();

    if (builder.Environment.IsDevelopment())
        policy.AllowAnyOrigin();
    else
        policy.WithOrigins((builder.Configuration["FrontendUrl"] ?? "").TrimEnd('/'));
}));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapOpenApi("/openapi/{documentName}.yaml"); // bruges til docs/swagger.yaml
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "RCLasertag API"));

    // Opret eller opdater tabellerne, og tilføj testspillere, hvis der ingen spillere er
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    MockPlayers.AddIfEmpty(db);
}

app.UseCors();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
