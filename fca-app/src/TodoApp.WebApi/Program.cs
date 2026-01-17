using System.Reflection;
using Microsoft.OpenApi.Models;
using Serilog;
using TodoApp.Application;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Infrastructure;
using TodoApp.Infrastructure.Data;
using TodoApp.WebApi.Extensions;
using TodoApp.WebApi.Filters;
using TodoApp.WebApi.Middleware;
using TodoApp.WebApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.ConfigureSerilog();

// Services
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICorrelationContext, CorrelationContext>();

// Observability
builder.Services.AddHealthChecksConfiguration(builder.Configuration);
builder.Services.AddOpenTelemetryConfiguration(builder.Configuration);

// Resilience
builder.Services.AddRateLimitingConfiguration(builder.Configuration);
builder.Services.AddResilientHttpClients(builder.Configuration);

builder.Services.AddControllers(options =>
    options.Filters.Add<ApiExceptionFilterAttribute>());

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Todo API",
        Version = "v1",
        Description = "API RESTful para gerenciamento de tarefas com Clean Architecture",
        Contact = new OpenApiContact
        {
            Name = "Todo App Team",
            Email = "support@todoapp.com"
        }
    });

    // Include XML comments from WebApi project
    var webApiXmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var webApiXmlPath = Path.Combine(AppContext.BaseDirectory, webApiXmlFile);
    if (File.Exists(webApiXmlPath))
        options.IncludeXmlComments(webApiXmlPath);

    // Include XML comments from Application project (DTOs)
    var applicationXmlFile = "TodoApp.Application.xml";
    var applicationXmlPath = Path.Combine(AppContext.BaseDirectory, applicationXmlFile);
    if (File.Exists(applicationXmlPath))
        options.IncludeXmlComments(applicationXmlPath);

    // Include XML comments from Domain project (Enums)
    var domainXmlFile = "TodoApp.Domain.xml";
    var domainXmlPath = Path.Combine(AppContext.BaseDirectory, domainXmlFile);
    if (File.Exists(domainXmlPath))
        options.IncludeXmlComments(domainXmlPath);

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token in the text input below. Example: 'Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

var app = builder.Build();

// Initialize Database
using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitializer>();
    await initializer.InitializeAsync();
    await initializer.SeedAsync();
}

// Pipeline
app.UseCorrelationId();
app.UseHealthChecksConfiguration();
app.UseOpenTelemetryConfiguration();
app.UseRateLimitingConfiguration();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLoggingWithCorrelation();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
