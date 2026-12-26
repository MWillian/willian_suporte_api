using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using WillianSuporte.Api.BackgroundServices;
using WillianSuporte.Api.Filters;
using WillianSuporte.Application;
using WillianSuporte.Domain.Enums;
using WillianSuporte.Infrastructure;
using QuestPDF.Infrastructure;
using Serilog;
using System.Security.Claims;
using System.Data.Common;
using System.Net;
using System.Text;
using System.Threading.RateLimiting;

var environmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
    ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");

if (string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase))
{
    DotNetEnv.Env.NoClobber().TraversePath().Load();
}

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? throw new InvalidOperationException("Configure pelo menos uma origem em Cors:AllowedOrigins.");

if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException("Configure pelo menos uma origem em Cors:AllowedOrigins.");
}

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCorsPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        context.HttpContext.Response.StatusCode = (int)HttpStatusCode.TooManyRequests;
        var errorResponse = new { message = "Você atingiu o limite de requisições permitidas. Tente novamente mais tarde." };
        await context.HttpContext.Response.WriteAsJsonAsync(errorResponse, cancellationToken);
    };

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "global";

        return RateLimitPartition.GetTokenBucketLimiter(clientIp, _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = 60,
            QueueLimit = 0,
            ReplenishmentPeriod = TimeSpan.FromSeconds(10),
            TokensPerPeriod = 20
        });
    });

    options.AddPolicy("auth", httpContext =>
    {
        var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "auth_global";

        return RateLimitPartition.GetFixedWindowLimiter(clientIp, _ => new FixedWindowRateLimiterOptions
        {
            Window = TimeSpan.FromMinutes(1),
            PermitLimit = 5,
            QueueLimit = 0
        });
    });
});

QuestPDF.Settings.License = LicenseType.Community;

try
{
    string connectionString;
    if (builder.Environment.IsDevelopment())
    {
        var postgresSettings = new DbConnectionStringBuilder
        {
            ["Host"] = builder.Configuration["POSTGRES_HOST"] ?? "localhost",
            ["Port"] = GetRequiredConfiguration(builder.Configuration, "POSTGRES_PORT"),
            ["Database"] = GetRequiredConfiguration(builder.Configuration, "POSTGRES_DB"),
            ["Username"] = GetRequiredConfiguration(builder.Configuration, "POSTGRES_USER"),
            ["Password"] = GetRequiredConfiguration(builder.Configuration, "POSTGRES_PASSWORD")
        };

        connectionString = postgresSettings.ConnectionString;
    }
    else
    {
        connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("A configuração ConnectionStrings:DefaultConnection é obrigatória.");
    }

    builder.Services.AddInfrastructure(builder.Configuration, connectionString);
    builder.Services.AddApplication();

    var signingKey = GetRequiredConfiguration(builder.Configuration, "Settings:Jwt:SigningKey");
    if (Encoding.UTF8.GetByteCount(signingKey) < 32)
    {
        throw new InvalidOperationException("Settings:Jwt:SigningKey deve ter pelo menos 32 bytes.");
    }

    var issuer = GetRequiredConfiguration(builder.Configuration, "Settings:Jwt:Issuer");
    var audience = GetRequiredConfiguration(builder.Configuration, "Settings:Jwt:Audience");

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var userIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (!Guid.TryParse(userIdValue, out var userId))
                    {
                        context.Fail("Token sem identificador de usuário válido.");
                        return;
                    }

                    var userRepository = context.HttpContext.RequestServices
                        .GetRequiredService<WillianSuporte.Domain.Repositories.IUserRepository>();
                    if (!await userRepository.IsActive(userId))
                    {
                        context.Fail("Usuário inativo.");
                    }
                },
                OnAuthenticationFailed = context =>
                {
                    var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                    logger.LogWarning("Falha na validação do JWT: {Message}", context.Exception.Message);
                    return Task.CompletedTask;
                }
            };
        });

    builder.Services.AddAuthorizationBuilder()
        .AddPolicy("AdminAccess", policy =>
        policy.RequireClaim("access_level", AccessLevels.Admin.ToString()))
        .AddPolicy("Client", policy =>
        policy.RequireRole(UserRoles.Cliente.ToString()))
        .AddPolicy("Technician", policy =>
        policy.RequireRole(UserRoles.Técnico.ToString()))
        .AddPolicy("TechnicianOrAdmin", policy =>
        policy.RequireAssertion(context =>
            context.User.IsInRole(UserRoles.Técnico.ToString())
            || context.User.HasClaim("access_level", AccessLevels.Admin.ToString())));

    builder.Services.AddHostedService<TokenCleanupWorker>();

    builder.Services.AddControllers();

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddMvc(options => options.Filters.Add<ExceptionFilter>());

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });

    builder.Services.AddHsts(options =>
    {
        options.IncludeSubDomains = true;
        options.MaxAge = TimeSpan.FromDays(365);
    });

    var app = builder.Build();

    app.UseForwardedHeaders();

    app.UseHttpsRedirection();

    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }

    app.UseRouting();

    app.UseCors("FrontendCorsPolicy");

    app.Use(async (context, next) =>
    {
        context.Response.Headers.Append("X-Frame-Options", "DENY");
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        context.Response.Headers.Append("Content-Security-Policy", "default-src 'none'; frame-ancestors 'none';");

        await next();
    });

    app.UseRateLimiter();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    app.Run();

}
catch (Exception ex)
{
    Log.Fatal(ex, "Aplicação falhou ao iniciar.");
}
finally
{
    Log.CloseAndFlush();
}

static string GetRequiredConfiguration(IConfiguration configuration, string key) =>
    configuration[key] is { } value && !string.IsNullOrWhiteSpace(value)
        ? value
        : throw new InvalidOperationException($"A configuração {key} é obrigatória.");