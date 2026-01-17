using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.Options;
using Serilog;
using Swashbuckle.AspNetCore.SwaggerGen;
using TodoApp.Application;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Infrastructure;
using TodoApp.Infrastructure.Data;
using TodoApp.WebApi.Configuration;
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

// API Versioning
builder.Services.AddApiVersioningConfiguration(builder.Configuration);

builder.Services.AddScoped<ApiExceptionFilterAttribute>();
builder.Services.AddControllers(options =>
    options.Filters.AddService<ApiExceptionFilterAttribute>());

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();
builder.Services.AddSwaggerGen();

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
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
        foreach (var description in provider.ApiVersionDescriptions.Reverse())
        {
            options.SwaggerEndpoint(
                $"/swagger/{description.GroupName}/swagger.json",
                $"Todo API {description.GroupName.ToUpperInvariant()}");
        }
    });
}

app.UseSerilogRequestLoggingWithCorrelation();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
