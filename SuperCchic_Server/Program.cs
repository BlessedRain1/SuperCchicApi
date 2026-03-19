using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using SuperCchic_Server.Data;
using SuperCchic_Server.Services;

var builder = WebApplication.CreateBuilder(args);

// En environnement "Test", le DbContext est enregistré par WebApplicationFactory (InMemory).
// En production / développement, on utilise MySQL avec la chaîne de connexion fournie.
if (!builder.Environment.IsEnvironment("Test"))
{
    var connectionString = builder.Configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException(
            "Impossible de se connecter à la base de données : la chaîne de connexion 'Default' " +
            "est absente de appsettings.json (section ConnectionStrings:Default).");

    builder.Services.AddDbContext<SuperCchicDbContext>(options =>
    {
        var serverVersion = new MySqlServerVersion(new Version(8, 0, 21));
        options.UseMySql(connectionString, serverVersion);
    });
}

builder.Services.AddScoped<IAuthService, AuthService>();

// CORS : autoriser les trois applications WPF à appeler l'API depuis n'importe quelle origine.
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.PropertyNamingPolicy = null;
        opts.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        opts.JsonSerializerOptions.TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver();
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SuperCchicDbContext>();

    // En production, appliquer les migrations en ignorant celles deja appliquees.
    // Si la BDD existe deja (tables presentes sans historique de migrations),
    // on s'assure que la connexion fonctionne sans planter.
    if (!app.Environment.IsEnvironment("Test"))
    {
        try
        {
            db.Database.Migrate();
        }
        catch (Exception ex)
        {
            // La BDD existe probablement deja — verifier que la connexion fonctionne.
            if (!db.Database.CanConnect())
                throw new InvalidOperationException(
                    "Impossible de se connecter a la base de donnees.", ex);
        }
    }

    var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
    await SeedInitializer.SeedSiVideAsync(db, authService, app.Environment.ContentRootPath);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Railway/Render gerent le SSL au niveau du reverse proxy.
// UseHttpsRedirection causerait des boucles de redirection en production.
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors();
app.MapControllers();

app.Run();

// Rend Program accessible à WebApplicationFactory<Program> dans les tests d'intégration.
public partial class Program { }
