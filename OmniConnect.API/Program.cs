using Microsoft.EntityFrameworkCore;
using OmniConnect.Infrastructure.Data;
using OmniConnect.Core.Interfaces;
using OmniConnect.Infrastructure.Services;
using OmniConnect.API.Middleware;
using OmniConnect.Core.Configuration;
using OmniConnect.Core.Models;
using System.Threading.Channels;
using Serilog;
using Serilog.Context;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Prometheus;

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "OmniConnect.API")
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Starting OmniConnect API");

    var builder = WebApplication.CreateBuilder(args);

    // Add Serilog
    builder.Host.UseSerilog();

    // Add services to the container.
    builder.Services.AddControllers();

    // Add Swagger/OpenAPI
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
        {
            Title = "OmniConnect API",
            Version = "v1",
            Description = "Multi-channel communication API for Email, SMS, and WhatsApp",
            Contact = new Microsoft.OpenApi.Models.OpenApiContact
            {
                Name = "OmniConnect Support",
                Email = "support@omniconnect.com"
            }
        });

        // Add API key authentication to Swagger
        c.AddSecurityDefinition("ApiKey", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Description = "API Key needed to access endpoints. Use the X-Tenant-Key header.",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Name = "X-Tenant-Key",
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey
        });

        c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                        Id = "ApiKey"
                    }
                },
                new string[] { }
            }
        });
    });

    // Add DbContext
    builder.Services.AddDbContext<OmniConnectContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

    // Add Health Checks
    builder.Services.AddHealthChecks()
        .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")!)
        .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

    // Register memory cache for rate limiting
    builder.Services.AddMemoryCache();

    // Configure rate limiting options
    builder.Services.Configure<RateLimitOptions>(
        builder.Configuration.GetSection("RateLimiting"));

    // Register webhook channel (shared between API and Worker)
    builder.Services.AddSingleton(Channel.CreateUnbounded<WebhookEvent>());

    // Register services
    builder.Services.AddHttpClient(); // For custom SMS/WhatsApp gateways
    builder.Services.AddScoped<ITenantService, TenantService>();
    builder.Services.AddScoped<IRateLimitService, RateLimitService>();
    builder.Services.AddScoped<IWebhookService, WebhookService>();
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IMessageService, EmailService>();
    builder.Services.AddScoped<IMessageService, SmsService>();
    builder.Services.AddScoped<IMessageService, WhatsappService>();

    // Add JWT Authentication
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!))
        };
    });

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "OmniConnect API v1");
            c.RoutePrefix = string.Empty; // Swagger UI at root
        });
    }

    // Add Serilog request logging
    app.UseSerilogRequestLogging(options =>
    {
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("TenantId", httpContext.Items["TenantId"]);
            diagnosticContext.Set("CorrelationId", httpContext.Items["CorrelationId"]);
        };
    });

    app.UseHttpsRedirection();

    // Add Correlation ID Middleware (first, to tag all requests)
    app.UseMiddleware<CorrelationIdMiddleware>();

    // Add Metrics Middleware (after correlation, before routing)
    app.UseMiddleware<MetricsMiddleware>();

    // Prometheus metrics endpoint
    app.MapMetrics();

    // Add Authentication & Authorization
    app.UseAuthentication();
    app.UseAuthorization();

    // Add Tenant Middleware (must come after correlation, before rate limit)
    app.UseMiddleware<TenantMiddleware>();

    // Add Rate Limit Middleware (depends on tenant context)
    app.UseMiddleware<RateLimitMiddleware>();

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
