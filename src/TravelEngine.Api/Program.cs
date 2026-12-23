using DotNetEnv;
using DotNetEnv.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using TravelEngine.Api.Authentication;
using TravelEngine.Api.Authorization;
using TravelEngine.Api.Endpoints;
using TravelEngine.Api.Services;
using TravelEngine.Infrastructure.Identity;
using TravelEngine.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddDotNetEnv(".env", LoadOptions.NoEnvVars().TraversePath());
    builder.Configuration.AddEnvironmentVariables();
    builder.Configuration.AddCommandLine(args);
}

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Database connection string is missing.");

builder.Services.AddDbContext<TravelEngineDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 12;
        options.Password.RequiredUniqueChars = 1;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);

        options.SignIn.RequireConfirmedEmail = false;
        options.SignIn.RequireConfirmedPhoneNumber = false;
        options.SignIn.RequireConfirmedAccount = false;

        options.ClaimsIdentity.UserIdClaimType = "sub";
        options.ClaimsIdentity.RoleClaimType = "role";
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<TravelEngineDbContext>()
    .AddSignInManager();

var jwtOptions = builder.Configuration
    .GetRequiredSection(JwtOptions.SectionName)
    .Get<JwtOptions>() ?? throw new InvalidOperationException("JWT configuration is missing.");

if (string.IsNullOrWhiteSpace(jwtOptions.Issuer) || string.IsNullOrWhiteSpace(jwtOptions.Audience))
{
    throw new InvalidOperationException("JWT issuer and audience are required.");
}

if (jwtOptions.SessionLifetimeDays is < 1 or > 30)
{
    throw new InvalidOperationException("JWT session lifetime must be between 1 and 30 days.");
}

if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey))
{
    throw new InvalidOperationException("JWT signing key is missing.");
}

var signingKeyBytes = Convert.FromBase64String(jwtOptions.SigningKey);

if (signingKeyBytes.Length < 32)
{
    throw new InvalidOperationException("JWT signing key must contain at least 32 bytes.");
}

var signingKey = new SymmetricSecurityKey(signingKeyBytes);

builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton(signingKey);
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddScoped<SessionJwtBearerEvents>();
builder.Services.AddHostedService<SessionCleanupService>();
builder.Services.AddScoped<UserDeletionService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CurrentUserService>();
builder.Services.AddScoped<ResourceAccessService>();
builder.Services.AddScoped<ProfileService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.EventsType = typeof(SessionJwtBearerEvents);
        options.MapInboundClaims = false;
        options.SaveToken = false;
        options.IncludeErrorDetails = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,

            ValidateLifetime = true,
            RequireExpirationTime = true,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            RequireSignedTokens = true,

            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30),

            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization(options =>
{
    var userAccessPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireRole(ApplicationRoles.User, ApplicationRoles.Admin)
        .Build();

    options.DefaultPolicy = userAccessPolicy;
    options.FallbackPolicy = userAccessPolicy;

    options.AddPolicy(AuthorizationPolicies.UserAccess, userAccessPolicy);

    options.AddPolicy(AuthorizationPolicies.AdminAccess,
        policy => policy.RequireAuthenticatedUser()
            .RequireRole(ApplicationRoles.Admin));
});

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DevelopmentCors", policy =>
        {
            policy.AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader();
        });
    });
}

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SupportNonNullableReferenceTypes();
    options.NonNullableReferenceTypesAsRequired();

    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TravelEngine API",
        Version = "v1",
        Description = "REST API for the TravelEngine application."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter your JWT access token."
    });

    options.OperationFilter<BearerSecurityOperationFilter>();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    if (app.Configuration["DevUser:Password"] is { Length: > 0 } devPassword)
    {
        await DevelopmentUserSeeder.SeedAsync(app.Services, devPassword);
    }

    app.UseCors("DevelopmentCors");

    app.UseSwagger();
    app.UseSwaggerUI();

    app.MapGet("/", () => Results.Redirect("/swagger"))
        .AllowAnonymous()
        .ExcludeFromDescription();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapProfileEndpoints();

app.Run();
