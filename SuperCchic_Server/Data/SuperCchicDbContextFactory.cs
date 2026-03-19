using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

namespace SuperCchic_Server.Data;

public class SuperCchicDbContextFactory : IDesignTimeDbContextFactory<SuperCchicDbContext>
{
    public SuperCchicDbContext CreateDbContext(string[] args)
    {
        var basePath = GetProjectRoot();

        var config = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .Build();

        var connectionString = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default manquant dans appsettings.json.");

        var optionsBuilder = new DbContextOptionsBuilder<SuperCchicDbContext>();
        var serverVersion = new MySqlServerVersion(new Version(8, 0, 21));
        optionsBuilder.UseMySql(connectionString, serverVersion);

        return new SuperCchicDbContext(optionsBuilder.Options);
    }

    private static string GetProjectRoot()
    {
        var assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        if (!string.IsNullOrEmpty(assemblyDir))
        {
            var dir = new DirectoryInfo(assemblyDir);
            for (int i = 0; i < 4 && dir != null; i++, dir = dir.Parent)
            {
                var appsettings = Path.Combine(dir.FullName, "appsettings.json");
                if (File.Exists(appsettings))
                    return dir.FullName;
            }
        }

        var current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current != null)
        {
            var serverDir = Path.Combine(current.FullName, "SuperCchic_Server");
            var appsettings = Path.Combine(serverDir, "appsettings.json");
            if (File.Exists(appsettings))
                return serverDir;
            var here = Path.Combine(current.FullName, "appsettings.json");
            if (File.Exists(here) && Directory.GetFiles(current.FullName, "SuperCchic_Server.csproj").Length > 0)
                return current.FullName;
            current = current.Parent;
        }

        throw new InvalidOperationException(
            "Impossible de trouver le dossier du projet SuperCchic_Server (appsettings.json). " +
            "Vérifiez que le projet SuperCchic_Server contient appsettings.json.");
    }
}
