using System.Text.Json.Serialization;
using Aklena.Api.Auth;
using Aklena.Api.ErrorHandling;
using Aklena.Api.Hubs;
using Aklena.Application.Abstractions;
using Aklena.Application.Catalog;
using Aklena.Application.Content;
using Aklena.Application.Parties;
using Aklena.Application.Taste;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.MealDb;
using Aklena.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Enums travel as names ("Quick"), not numbers.
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddHealthChecks();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

// Browsers block the web client from calling another address unless the API allows it.
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseSqlServer(services.GetRequiredService<IConfiguration>().GetConnectionString("Default")));
builder.Services.AddScoped<IAppDbContext>(services => services.GetRequiredService<AppDbContext>());

builder.Services.AddHttpClient<IMealSource, TheMealDbClient>((services, http) =>
{
    http.BaseAddress = new Uri(services.GetRequiredService<IConfiguration>()["MealDb:BaseUrl"]!);
    http.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddScoped<CatalogQueries>();
builder.Services.AddScoped<ImportService>();
builder.Services.AddScoped<DishAdminService>();
builder.Services.AddScoped<IngredientAdminService>();
builder.Services.AddScoped<HomeDishService>();
builder.Services.AddScoped<ReactionService>();
builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<TasteSignals>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<ShoppingListService>();
builder.Services.AddScoped<MealService>();
builder.Services.AddScoped<PreparationMethodService>();
builder.Services.AddScoped<PartyService>();
builder.Services.AddScoped<IPartyNotifier, SignalRPartyNotifier>();
builder.Services.AddSignalR();
builder.Services.AddScoped<IUserDirectory, UserDirectory>();

builder.Services.AddAuth(builder.Configuration);

var app = builder.Build();

// First, so they cover everything that runs after them.
app.UseExceptionHandler();
app.UseStatusCodePages(); // gives empty 401, 403 and 404 responses a ProblemDetails body

// In Development the web client calls the http address. A redirect to https would break its
// CORS requests, so it is skipped there (D-38). Production keeps it.
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<PartyHub>(PartyHub.Path);
app.MapHealthChecks("/health");

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AdminSeeder>().SeedAsync();
}

app.Run();
