using Microsoft.EntityFrameworkCore;
using TravelEngine.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Database connection string is missing.");

builder.Services.AddDbContext<TravelEngineDbContext>(options => options.UseNpgsql(connectionString));

var app = builder.Build();

app.Run();
