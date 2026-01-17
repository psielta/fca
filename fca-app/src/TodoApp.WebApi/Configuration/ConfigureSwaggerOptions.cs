using System.Reflection;
using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace TodoApp.WebApi.Configuration;

public class ConfigureSwaggerOptions : IConfigureOptions<SwaggerGenOptions>
{
    private readonly IApiVersionDescriptionProvider _provider;

    public ConfigureSwaggerOptions(IApiVersionDescriptionProvider provider)
        => _provider = provider;

    public void Configure(SwaggerGenOptions options)
    {
        foreach (var description in _provider.ApiVersionDescriptions)
        {
            options.SwaggerDoc(description.GroupName, new OpenApiInfo
            {
                Title = "Todo API",
                Version = description.ApiVersion.ToString(),
                Description = description.IsDeprecated
                    ? "API RESTful para gerenciamento de tarefas. **Esta versão está deprecada.**"
                    : "API RESTful para gerenciamento de tarefas com Clean Architecture",
                Contact = new OpenApiContact
                {
                    Name = "Todo App Team",
                    Email = "support@todoapp.com"
                }
            });
        }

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
    }
}
