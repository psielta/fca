# Architecture Guide - Todo Application

Este documento define a arquitetura e padrões para o desenvolvimento do backend usando Clean Architecture com ASP.NET Core .NET 10.

## Stack Tecnológica

- **Runtime**: .NET 10
- **Framework**: ASP.NET Core Web API
- **Banco de Dados**: PostgreSQL
- **ORM**: Entity Framework Core com Npgsql
- **Autenticação**: ASP.NET Core Identity + JWT Bearer Tokens
- **Containerização**: Docker e Docker Compose
- **Padrões**: Clean Architecture, CQRS com MediatR

## Estrutura da Solution

```
TodoApp/
├── docker-compose.yml
├── docker-compose.override.yml
├── .dockerignore
├── TodoApp.sln
│
└── src/
    ├── TodoApp.Domain/
    │   ├── TodoApp.Domain.csproj
    │   ├── Common/
    │   │   └── BaseEntity.cs
    │   ├── Entities/
    │   │   ├── TodoItem.cs
    │   │   └── TodoList.cs
    │   ├── Enums/
    │   │   └── TodoPriority.cs
    │   ├── Events/
    │   │   └── TodoItemCompletedEvent.cs
    │   └── Exceptions/
    │       └── DomainException.cs
    │
    ├── TodoApp.Application/
    │   ├── TodoApp.Application.csproj
    │   ├── DependencyInjection.cs
    │   ├── Common/
    │   │   ├── Behaviors/
    │   │   │   ├── LoggingBehavior.cs
    │   │   │   ├── ValidationBehavior.cs
    │   │   │   └── UnhandledExceptionBehavior.cs
    │   │   ├── Exceptions/
    │   │   │   ├── ValidationException.cs
    │   │   │   └── NotFoundException.cs
    │   │   ├── Interfaces/
    │   │   │   ├── IApplicationDbContext.cs
    │   │   │   ├── ICurrentUserService.cs
    │   │   │   └── IDateTime.cs
    │   │   ├── Mappings/
    │   │   │   └── MappingProfile.cs
    │   │   └── Models/
    │   │       ├── PaginatedList.cs
    │   │       └── Result.cs
    │   └── Features/
    │       ├── Auth/
    │       │   ├── Commands/
    │       │   │   ├── Register/
    │       │   │   │   ├── RegisterCommand.cs
    │       │   │   │   ├── RegisterCommandHandler.cs
    │       │   │   │   └── RegisterCommandValidator.cs
    │       │   │   └── Login/
    │       │   │       ├── LoginCommand.cs
    │       │   │       ├── LoginCommandHandler.cs
    │       │   │       └── LoginCommandValidator.cs
    │       │   └── Models/
    │       │       └── AuthResponse.cs
    │       ├── TodoLists/
    │       │   ├── Commands/
    │       │   │   ├── CreateTodoList/
    │       │   │   ├── UpdateTodoList/
    │       │   │   └── DeleteTodoList/
    │       │   └── Queries/
    │       │       ├── GetTodoLists/
    │       │       └── GetTodoListById/
    │       └── TodoItems/
    │           ├── Commands/
    │           │   ├── CreateTodoItem/
    │           │   ├── UpdateTodoItem/
    │           │   ├── CompleteTodoItem/
    │           │   └── DeleteTodoItem/
    │           └── Queries/
    │               ├── GetTodoItems/
    │               └── GetTodoItemById/
    │
    ├── TodoApp.Infrastructure/
    │   ├── TodoApp.Infrastructure.csproj
    │   ├── DependencyInjection.cs
    │   ├── Data/
    │   │   ├── ApplicationDbContext.cs
    │   │   ├── ApplicationDbContextInitializer.cs
    │   │   ├── Configurations/
    │   │   │   ├── TodoListConfiguration.cs
    │   │   │   ├── TodoItemConfiguration.cs
    │   │   │   └── ApplicationUserConfiguration.cs
    │   │   ├── Migrations/
    │   │   └── Interceptors/
    │   │       └── AuditableEntityInterceptor.cs
    │   ├── Identity/
    │   │   ├── ApplicationUser.cs
    │   │   ├── IdentityService.cs
    │   │   └── JwtService.cs
    │   └── Services/
    │       ├── DateTimeService.cs
    │       └── CurrentUserService.cs
    │
    └── TodoApp.WebApi/
        ├── TodoApp.WebApi.csproj
        ├── Dockerfile
        ├── Program.cs
        ├── appsettings.json
        ├── appsettings.Development.json
        ├── Configuration/
        │   ├── CorsSettings.cs
        │   ├── SecurityHeadersSettings.cs
        │   └── ConfigureSwaggerOptions.cs
        ├── Controllers/
        │   ├── AuthController.cs
        │   ├── TodoListsController.cs
        │   └── TodoItemsController.cs
        ├── Extensions/
        │   ├── ApiVersioningExtensions.cs
        │   ├── RateLimitingExtensions.cs
        │   ├── SecurityExtensions.cs
        │   ├── HttpResilienceExtensions.cs
        │   └── ServiceCollectionExtensions.cs
        ├── Filters/
        │   └── ApiExceptionFilterAttribute.cs
        └── Middleware/
            ├── GlobalExceptionMiddleware.cs
            ├── SecurityHeadersMiddleware.cs
            └── RequestLoggingMiddleware.cs
```

## Regras de Dependência

As dependências devem sempre apontar para dentro (em direção ao Domain):

```
WebApi ──────► Application ──────► Domain
    │              │
    └──► Infrastructure ─────────────┘
```

### Referências entre Projetos

| Projeto | Referencia |
|---------|------------|
| Domain | Nenhuma |
| Application | Domain |
| Infrastructure | Application, Domain |
| WebApi | Application, Infrastructure |

## Camada Domain

A camada mais interna, contém as entidades de negócio e regras de domínio. **Não deve ter nenhuma dependência externa**.

### BaseEntity.cs

```csharp
namespace TodoApp.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; protected set; }
    public Guid TenantId { get; protected set; }  // Multi-tenancy: isolamento por tenant
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}
```

> **Nota**: O `TenantId` é automaticamente preenchido pelo `AuditableEntityInterceptor` e usado pelos Global Query Filters para isolamento de dados.

### TodoList.cs

```csharp
namespace TodoApp.Domain.Entities;

public class TodoList : BaseEntity
{
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    
    private readonly List<TodoItem> _items = [];
    public IReadOnlyCollection<TodoItem> Items => _items.AsReadOnly();

    private TodoList() { }

    public static TodoList Create(string title, string? description, string userId)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Título é obrigatório");

        return new TodoList
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = description?.Trim(),
            UserId = userId
        };
    }

    public void Update(string title, string? description)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Título é obrigatório");

        Title = title.Trim();
        Description = description?.Trim();
    }

    public void AddItem(TodoItem item)
    {
        _items.Add(item);
    }
}
```

### TodoItem.cs

```csharp
namespace TodoApp.Domain.Entities;

public class TodoItem : BaseEntity
{
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsCompleted { get; private set; }
    public DateTime? DueDate { get; private set; }
    public TodoPriority Priority { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    
    public Guid TodoListId { get; private set; }
    public TodoList TodoList { get; private set; } = null!;

    private TodoItem() { }

    public static TodoItem Create(
        string title, 
        string? description, 
        DateTime? dueDate, 
        TodoPriority priority,
        Guid todoListId)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Título é obrigatório");

        return new TodoItem
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = description?.Trim(),
            DueDate = dueDate,
            Priority = priority,
            TodoListId = todoListId,
            IsCompleted = false
        };
    }

    public void Update(string title, string? description, DateTime? dueDate, TodoPriority priority)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Título é obrigatório");

        Title = title.Trim();
        Description = description?.Trim();
        DueDate = dueDate;
        Priority = priority;
    }

    public void Complete()
    {
        if (IsCompleted) return;
        
        IsCompleted = true;
        CompletedAt = DateTime.UtcNow;
    }

    public void Uncomplete()
    {
        IsCompleted = false;
        CompletedAt = null;
    }
}
```

### TodoPriority.cs

```csharp
namespace TodoApp.Domain.Enums;

public enum TodoPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}
```

### DomainException.cs

```csharp
namespace TodoApp.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
```

## Camada Application

Contém a lógica de aplicação, casos de uso (Commands/Queries), interfaces e DTOs.

### Pacotes NuGet

```xml
<ItemGroup>
    <PackageReference Include="MediatR" Version="12.*" />
    <PackageReference Include="FluentValidation" Version="11.*" />
    <PackageReference Include="FluentValidation.DependencyInjectionExtensions" Version="11.*" />
    <PackageReference Include="AutoMapper" Version="13.*" />
    <PackageReference Include="Microsoft.EntityFrameworkCore" Version="10.*" />
</ItemGroup>
```

### IApplicationDbContext.cs

```csharp
namespace TodoApp.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<TodoList> TodoLists { get; }
    DbSet<TodoItem> TodoItems { get; }
    
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

### ICurrentUserService.cs

```csharp
namespace TodoApp.Application.Common.Interfaces;

public interface ICurrentUserService
{
    string? UserId { get; }
    Guid? TenantId { get; }  // Multi-tenancy: extraído do claim "tenant_id" do JWT
    bool IsAuthenticated { get; }
}
```

### ValidationBehavior.cs

```csharp
namespace TodoApp.Application.Common.Behaviors;

public class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any()) return await next();

        var context = new ValidationContext<TRequest>(request);

        var validationResults = await Task.WhenAll(
            validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .Where(r => r.Errors.Count > 0)
            .SelectMany(r => r.Errors)
            .ToList();

        if (failures.Count > 0)
            throw new ValidationException(failures);

        return await next();
    }
}
```

### Exemplo de Command - CreateTodoItem

**CreateTodoItemCommand.cs**

```csharp
namespace TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;

public record CreateTodoItemCommand(
    Guid TodoListId,
    string Title,
    string? Description,
    DateTime? DueDate,
    TodoPriority Priority) : IRequest<Guid>;
```

**CreateTodoItemCommandValidator.cs**

```csharp
namespace TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;

public class CreateTodoItemCommandValidator : AbstractValidator<CreateTodoItemCommand>
{
    public CreateTodoItemCommandValidator()
    {
        RuleFor(x => x.TodoListId)
            .NotEmpty().WithMessage("Lista é obrigatória");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Título é obrigatório")
            .MaximumLength(200).WithMessage("Título deve ter no máximo 200 caracteres");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Descrição deve ter no máximo 1000 caracteres");

        RuleFor(x => x.DueDate)
            .GreaterThan(DateTime.UtcNow).WithMessage("Data de vencimento deve ser futura")
            .When(x => x.DueDate.HasValue);
    }
}
```

**CreateTodoItemCommandHandler.cs**

```csharp
namespace TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;

public class CreateTodoItemCommandHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateTodoItemCommand, Guid>
{
    public async Task<Guid> Handle(CreateTodoItemCommand request, CancellationToken ct)
    {
        var todoList = await context.TodoLists
            .FirstOrDefaultAsync(x => x.Id == request.TodoListId && x.UserId == currentUser.UserId, ct)
            ?? throw new NotFoundException(nameof(TodoList), request.TodoListId);

        var item = TodoItem.Create(
            request.Title,
            request.Description,
            request.DueDate,
            request.Priority,
            todoList.Id);

        context.TodoItems.Add(item);
        await context.SaveChangesAsync(ct);

        return item.Id;
    }
}
```

### Exemplo de Query - GetTodoItems

**GetTodoItemsQuery.cs**

```csharp
namespace TodoApp.Application.Features.TodoItems.Queries.GetTodoItems;

public record GetTodoItemsQuery(
    Guid TodoListId,
    bool? IsCompleted = null,
    TodoPriority? Priority = null,
    int Page = 1,
    int PageSize = 20) : IRequest<PaginatedList<TodoItemDto>>;

public record TodoItemDto(
    Guid Id,
    string Title,
    string? Description,
    bool IsCompleted,
    DateTime? DueDate,
    TodoPriority Priority,
    DateTime? CompletedAt,
    DateTime CreatedAt);
```

**GetTodoItemsQueryHandler.cs**

```csharp
namespace TodoApp.Application.Features.TodoItems.Queries.GetTodoItems;

public class GetTodoItemsQueryHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser,
    IMapper mapper)
    : IRequestHandler<GetTodoItemsQuery, PaginatedList<TodoItemDto>>
{
    public async Task<PaginatedList<TodoItemDto>> Handle(
        GetTodoItemsQuery request, 
        CancellationToken ct)
    {
        var query = context.TodoItems
            .AsNoTracking()
            .Where(x => x.TodoListId == request.TodoListId)
            .Where(x => x.TodoList.UserId == currentUser.UserId);

        if (request.IsCompleted.HasValue)
            query = query.Where(x => x.IsCompleted == request.IsCompleted.Value);

        if (request.Priority.HasValue)
            query = query.Where(x => x.Priority == request.Priority.Value);

        query = query.OrderByDescending(x => x.Priority).ThenBy(x => x.DueDate);

        return await PaginatedList<TodoItemDto>.CreateAsync(
            query.ProjectTo<TodoItemDto>(mapper.ConfigurationProvider),
            request.Page,
            request.PageSize,
            ct);
    }
}
```

### DependencyInjection.cs (Application)

```csharp
namespace TodoApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddAutoMapper(assembly);
        
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(UnhandledExceptionBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly);

        return services;
    }
}
```

## Camada Infrastructure

Implementa as interfaces definidas na Application e contém acesso a dados, serviços externos e Identity.

### Pacotes NuGet

```xml
<ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Identity.EntityFrameworkCore" Version="10.*" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="10.*" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="10.*" />
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.*" />
</ItemGroup>
```

### ApplicationUser.cs

```csharp
namespace TodoApp.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Multi-tenancy
    public Guid TenantId { get; set; }
    public virtual Tenant Tenant { get; set; } = null!;
}
```

### Tenant.cs

```csharp
namespace TodoApp.Domain.Entities;

public class Tenant
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;  // Único, usado para identificação
    public DateTime CreatedAt { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Tenant() { }

    public static Tenant Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Nome do tenant é obrigatório");

        return new Tenant
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Slug = GenerateSlug(name),
            CreatedAt = DateTime.UtcNow
        };
    }

    private static string GenerateSlug(string name) =>
        name.ToLowerInvariant()
            .Replace(" ", "-")
            .Replace(".", "")
            + "-" + Guid.NewGuid().ToString("N")[..8];
}
```

### ApplicationDbContext.cs

```csharp
namespace TodoApp.Infrastructure.Data;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    ICurrentUserService currentUser)
    : IdentityDbContext<ApplicationUser>(options), IApplicationDbContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TodoList> TodoLists => Set<TodoList>();
    public DbSet<TodoItem> TodoItems => Set<TodoItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Renomear tabelas do Identity para snake_case (convenção PostgreSQL)
        builder.Entity<ApplicationUser>(e => e.ToTable("users"));
        builder.Entity<IdentityRole>(e => e.ToTable("roles"));
        builder.Entity<IdentityUserRole<string>>(e => e.ToTable("user_roles"));
        builder.Entity<IdentityUserClaim<string>>(e => e.ToTable("user_claims"));
        builder.Entity<IdentityUserLogin<string>>(e => e.ToTable("user_logins"));
        builder.Entity<IdentityRoleClaim<string>>(e => e.ToTable("role_claims"));
        builder.Entity<IdentityUserToken<string>>(e => e.ToTable("user_tokens"));

        // ==========================================
        // MULTI-TENANCY: Global Query Filters
        // ==========================================
        // Todas as queries são automaticamente filtradas pelo tenant do usuário logado
        var tenantId = currentUser.TenantId;

        builder.Entity<TodoList>()
            .HasQueryFilter(x => !tenantId.HasValue || x.TenantId == tenantId.Value);

        builder.Entity<TodoItem>()
            .HasQueryFilter(x => !tenantId.HasValue || x.TenantId == tenantId.Value);
    }
}
```

> **Nota**: Os Global Query Filters garantem que usuários de um tenant nunca vejam dados de outro tenant. O filtro é aplicado automaticamente em todas as queries, incluindo relacionamentos.

### TodoListConfiguration.cs

```csharp
namespace TodoApp.Infrastructure.Data.Configurations;

public class TodoListConfiguration : IEntityTypeConfiguration<TodoList>
{
    public void Configure(EntityTypeBuilder<TodoList> builder)
    {
        builder.ToTable("todo_lists");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.UserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.HasMany(x => x.Items)
            .WithOne(x => x.TodoList)
            .HasForeignKey(x => x.TodoListId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => x.TenantId);  // Multi-tenancy: índice para performance
    }
}
```

### TodoItemConfiguration.cs

```csharp
namespace TodoApp.Infrastructure.Data.Configurations;

public class TodoItemConfiguration : IEntityTypeConfiguration<TodoItem>
{
    public void Configure(EntityTypeBuilder<TodoItem> builder)
    {
        builder.ToTable("todo_items");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.Priority)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasIndex(x => x.TodoListId);
        builder.HasIndex(x => x.IsCompleted);
        builder.HasIndex(x => new { x.TodoListId, x.IsCompleted });
        builder.HasIndex(x => x.TenantId);  // Multi-tenancy: índice para performance
    }
}
```

### AuditableEntityInterceptor.cs

```csharp
namespace TodoApp.Infrastructure.Data.Interceptors;

public class AuditableEntityInterceptor(
    ICurrentUserService currentUser,
    IDateTime dateTime)
    : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void UpdateEntities(DbContext? context)
    {
        if (context == null) return;

        foreach (var entry in context.ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedBy = currentUser.UserId;
                entry.Entity.CreatedAt = dateTime.UtcNow;

                // Multi-tenancy: auto-preenche TenantId para novas entidades
                if (entry.Entity.TenantId == Guid.Empty && currentUser.TenantId.HasValue)
                {
                    entry.Property(nameof(BaseEntity.TenantId)).CurrentValue = currentUser.TenantId.Value;
                }
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.UpdatedBy = currentUser.UserId;
                entry.Entity.UpdatedAt = dateTime.UtcNow;
            }
        }
    }
}
```

> **Nota**: O interceptor garante que toda nova entidade tenha o `TenantId` do usuário logado, evitando erros de integridade.

### JwtService.cs

```csharp
namespace TodoApp.Infrastructure.Identity;

public interface IJwtService
{
    string GenerateToken(ApplicationUser user, Guid tenantId, IList<string> roles, IList<string> permissions);
}

public class JwtService(IConfiguration configuration) : IJwtService
{
    public string GenerateToken(
        ApplicationUser user,
        Guid tenantId,
        IList<string> roles,
        IList<string> permissions)
    {
        var jwtSettings = configuration.GetSection("JwtSettings");
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSettings["Secret"]!));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email!),
            new(ClaimTypes.Name, user.FullName),
            new("tenant_id", tenantId.ToString()),  // Multi-tenancy: inclui tenant no token
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Adiciona roles
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        // Adiciona permissions
        claims.AddRange(permissions.Select(perm => new Claim("permission", perm)));

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["ExpirationMinutes"]!)),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

> **Nota**: O claim `tenant_id` é extraído pelo `CurrentUserService` e usado para isolamento multi-tenant.

### DependencyInjection.cs (Infrastructure)

```csharp
namespace TodoApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Database
        services.AddScoped<AuditableEntityInterceptor>();
        
        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"),
                npgsql =>
                {
                    npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                    npgsql.EnableRetryOnFailure(3);
                });
        });

        services.AddScoped<IApplicationDbContext>(sp => 
            sp.GetRequiredService<ApplicationDbContext>());

        services.AddScoped<ApplicationDbContextInitializer>();

        // Identity
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        // JWT Authentication
        var jwtSettings = configuration.GetSection("JwtSettings");
        services.AddAuthentication(options =>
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
                    ValidIssuer = jwtSettings["Issuer"],
                    ValidAudience = jwtSettings["Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSettings["Secret"]!)),
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorizationBuilder();

        // Services
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IDateTime, DateTimeService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        return services;
    }
}
```

## Camada WebApi

Ponto de entrada da aplicação, contém controllers, middleware, configuração, extensões e aspectos transversais como segurança, versionamento e resiliência.

### Pacotes NuGet

```xml
<ItemGroup>
    <PackageReference Include="Swashbuckle.AspNetCore" Version="7.*" />
    <PackageReference Include="Asp.Versioning.Mvc" Version="8.*" />
    <PackageReference Include="Asp.Versioning.Mvc.ApiExplorer" Version="8.*" />
    <PackageReference Include="Microsoft.Extensions.Http.Resilience" Version="10.*" />
    <PackageReference Include="Serilog.AspNetCore" Version="9.*" />
    <PackageReference Include="Serilog.Sinks.Console" Version="6.*" />
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" Version="1.*" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.*" />
</ItemGroup>
```

### Program.cs

```csharp
using Serilog;
using TodoApp.Application;
using TodoApp.Infrastructure;
using TodoApp.Infrastructure.Data;
using TodoApp.WebApi.Filters;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((context, config) =>
    config.ReadFrom.Configuration(context.Configuration));

// Services
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers(options =>
    options.Filters.Add<ApiExceptionFilterAttribute>());

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Todo API", Version = "v1" });
    
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header. Example: 'Bearer {token}'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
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
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
```

### ApiExceptionFilterAttribute.cs

```csharp
namespace TodoApp.WebApi.Filters;

public class ApiExceptionFilterAttribute : ExceptionFilterAttribute
{
    private readonly IDictionary<Type, Action<ExceptionContext>> _exceptionHandlers;

    public ApiExceptionFilterAttribute()
    {
        _exceptionHandlers = new Dictionary<Type, Action<ExceptionContext>>
        {
            { typeof(ValidationException), HandleValidationException },
            { typeof(NotFoundException), HandleNotFoundException },
            { typeof(DomainException), HandleDomainException },
            { typeof(UnauthorizedAccessException), HandleUnauthorizedAccessException }
        };
    }

    public override void OnException(ExceptionContext context)
    {
        HandleException(context);
        base.OnException(context);
    }

    private void HandleException(ExceptionContext context)
    {
        var type = context.Exception.GetType();
        
        if (_exceptionHandlers.TryGetValue(type, out var handler))
        {
            handler.Invoke(context);
            return;
        }

        HandleUnknownException(context);
    }

    private static void HandleValidationException(ExceptionContext context)
    {
        var exception = (ValidationException)context.Exception;
        var details = new ValidationProblemDetails(exception.Errors)
        {
            Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1"
        };

        context.Result = new BadRequestObjectResult(details);
        context.ExceptionHandled = true;
    }

    private static void HandleNotFoundException(ExceptionContext context)
    {
        var exception = (NotFoundException)context.Exception;
        var details = new ProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc7231#section-6.5.4",
            Title = "Not Found",
            Detail = exception.Message
        };

        context.Result = new NotFoundObjectResult(details);
        context.ExceptionHandled = true;
    }

    private static void HandleDomainException(ExceptionContext context)
    {
        var exception = (DomainException)context.Exception;
        var details = new ProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
            Title = "Domain Error",
            Detail = exception.Message
        };

        context.Result = new BadRequestObjectResult(details);
        context.ExceptionHandled = true;
    }

    private static void HandleUnauthorizedAccessException(ExceptionContext context)
    {
        var details = new ProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc7235#section-3.1",
            Title = "Unauthorized"
        };

        context.Result = new UnauthorizedObjectResult(details);
        context.ExceptionHandled = true;
    }

    private static void HandleUnknownException(ExceptionContext context)
    {
        var details = new ProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1",
            Title = "Internal Server Error",
            Detail = "An error occurred while processing your request."
        };

        context.Result = new ObjectResult(details)
        {
            StatusCode = StatusCodes.Status500InternalServerError
        };

        context.ExceptionHandled = true;
    }
}
```

### TodoListsController.cs

```csharp
namespace TodoApp.WebApi.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
public class TodoListsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<TodoListDto>>> GetAll(
        [FromQuery] GetTodoListsQuery query,
        CancellationToken ct)
    {
        return Ok(await sender.Send(query, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TodoListDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        return Ok(await sender.Send(new GetTodoListByIdQuery(id), ct));
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateTodoListCommand command, CancellationToken ct)
    {
        var id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateTodoListCommand command, CancellationToken ct)
    {
        if (id != command.Id) return BadRequest();
        await sender.Send(command, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteTodoListCommand(id), ct);
        return NoContent();
    }
}
```

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=db;Port=5432;Database=todoapp;Username=postgres;Password=postgres"
  },
  "JwtSettings": {
    "Secret": "YourSuperSecretKeyThatIsAtLeast32CharactersLong!",
    "Issuer": "TodoApp",
    "Audience": "TodoApp",
    "ExpirationMinutes": 60
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.EntityFrameworkCore": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}"
        }
      }
    ]
  },
  "AllowedHosts": "*"
}
```

## Docker Configuration

### Dockerfile (WebApi)

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY ["src/TodoApp.Domain/TodoApp.Domain.csproj", "src/TodoApp.Domain/"]
COPY ["src/TodoApp.Application/TodoApp.Application.csproj", "src/TodoApp.Application/"]
COPY ["src/TodoApp.Infrastructure/TodoApp.Infrastructure.csproj", "src/TodoApp.Infrastructure/"]
COPY ["src/TodoApp.WebApi/TodoApp.WebApi.csproj", "src/TodoApp.WebApi/"]

RUN dotnet restore "src/TodoApp.WebApi/TodoApp.WebApi.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/src/TodoApp.WebApi"
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Create non-root user
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser

ENTRYPOINT ["dotnet", "TodoApp.WebApi.dll"]
```

### docker-compose.yml

```yaml
services:
  api:
    build:
      context: .
      dockerfile: src/TodoApp.WebApi/Dockerfile
    ports:
      - "5000:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ConnectionStrings__DefaultConnection=Host=db;Port=5432;Database=todoapp;Username=postgres;Password=postgres
    depends_on:
      db:
        condition: service_healthy
    networks:
      - todoapp-network

  db:
    image: postgres:16-alpine
    environment:
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
      POSTGRES_DB: todoapp
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres"]
      interval: 5s
      timeout: 5s
      retries: 5
    networks:
      - todoapp-network

volumes:
  postgres_data:

networks:
  todoapp-network:
    driver: bridge
```

### .dockerignore

```
**/bin/
**/obj/
**/.vs/
**/.vscode/
**/node_modules/
**/*.user
**/*.log
.git/
.gitignore
README.md
docker-compose*.yml
```

## Comandos Úteis

### Criar a Solution e Projetos

```bash
# Criar solution
dotnet new sln -n TodoApp

# Criar projetos
dotnet new classlib -n TodoApp.Domain -o src/TodoApp.Domain
dotnet new classlib -n TodoApp.Application -o src/TodoApp.Application
dotnet new classlib -n TodoApp.Infrastructure -o src/TodoApp.Infrastructure
dotnet new webapi -n TodoApp.WebApi -o src/TodoApp.WebApi --no-https

# Adicionar projetos à solution
dotnet sln add src/TodoApp.Domain
dotnet sln add src/TodoApp.Application
dotnet sln add src/TodoApp.Infrastructure
dotnet sln add src/TodoApp.WebApi

# Adicionar referências
dotnet add src/TodoApp.Application reference src/TodoApp.Domain
dotnet add src/TodoApp.Infrastructure reference src/TodoApp.Application
dotnet add src/TodoApp.Infrastructure reference src/TodoApp.Domain
dotnet add src/TodoApp.WebApi reference src/TodoApp.Application
dotnet add src/TodoApp.WebApi reference src/TodoApp.Infrastructure
```

### Migrations

```bash
# Criar migration (executar na raiz da solution)
dotnet ef migrations add InitialCreate -p src/TodoApp.Infrastructure -s src/TodoApp.WebApi -o Data/Migrations

# Aplicar migrations
dotnet ef database update -p src/TodoApp.Infrastructure -s src/TodoApp.WebApi
```

### Docker

```bash
# Build e executar
docker-compose up -d --build

# Ver logs
docker-compose logs -f api

# Parar
docker-compose down

# Parar e remover volumes
docker-compose down -v
```

## Testes

A aplicação deve ter cobertura de testes em todas as camadas. Seguimos a pirâmide de testes: muitos testes unitários, alguns testes de integração, poucos testes E2E.

### Estrutura de Projetos de Teste

```
tests/
├── TodoApp.Domain.Tests/
│   ├── TodoApp.Domain.Tests.csproj
│   └── Entities/
│       ├── TodoListTests.cs
│       └── TodoItemTests.cs
│
├── TodoApp.Application.Tests/
│   ├── TodoApp.Application.Tests.csproj
│   ├── Common/
│   │   └── Behaviors/
│   │       └── ValidationBehaviorTests.cs
│   └── Features/
│       ├── TodoLists/
│       │   ├── Commands/
│       │   │   ├── CreateTodoListCommandTests.cs
│       │   │   ├── UpdateTodoListCommandTests.cs
│       │   │   └── DeleteTodoListCommandTests.cs
│       │   └── Queries/
│       │       └── GetTodoListsQueryTests.cs
│       └── TodoItems/
│           ├── Commands/
│           │   ├── CreateTodoItemCommandTests.cs
│           │   ├── UpdateTodoItemCommandTests.cs
│           │   ├── CompleteTodoItemCommandTests.cs
│           │   └── DeleteTodoItemCommandTests.cs
│           └── Queries/
│               └── GetTodoItemsQueryTests.cs
│
├── TodoApp.Infrastructure.Tests/
│   ├── TodoApp.Infrastructure.Tests.csproj
│   └── Identity/
│       └── JwtServiceTests.cs
│
└── TodoApp.IntegrationTests/
    ├── TodoApp.IntegrationTests.csproj
    ├── TestWebApplicationFactory.cs
    ├── TestDatabaseFixture.cs
    ├── IntegrationTestBase.cs
    ├── Controllers/
    │   ├── AuthControllerTests.cs
    │   ├── TodoListsControllerTests.cs
    │   └── TodoItemsControllerTests.cs
    └── docker-compose.tests.yml
```

### Pacotes NuGet para Testes

**Todos os projetos de teste:**
```xml
<ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.*" />
    <PackageReference Include="xunit" Version="2.*" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.*" />
    <PackageReference Include="FluentAssertions" Version="6.*" />
    <PackageReference Include="NSubstitute" Version="5.*" />
    <PackageReference Include="Bogus" Version="35.*" />
    <PackageReference Include="coverlet.collector" Version="6.*" />
</ItemGroup>
```

**Projeto de Testes de Integração (adicional):**
```xml
<ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.*" />
    <PackageReference Include="Testcontainers.PostgreSql" Version="4.*" />
    <PackageReference Include="Respawn" Version="6.*" />
</ItemGroup>
```

---

### Testes Unitários - Domain

Os testes de Domain validam regras de negócio e comportamento das entidades.

**TodoListTests.cs**

```csharp
namespace TodoApp.Domain.Tests.Entities;

public class TodoListTests
{
    private readonly Faker _faker = new();

    [Fact]
    public void Create_WithValidData_ShouldCreateTodoList()
    {
        // Arrange
        var title = _faker.Lorem.Sentence(3);
        var description = _faker.Lorem.Paragraph();
        var userId = Guid.NewGuid().ToString();

        // Act
        var todoList = TodoList.Create(title, description, userId);

        // Assert
        todoList.Should().NotBeNull();
        todoList.Id.Should().NotBeEmpty();
        todoList.Title.Should().Be(title.Trim());
        todoList.Description.Should().Be(description.Trim());
        todoList.UserId.Should().Be(userId);
        todoList.Items.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidTitle_ShouldThrowDomainException(string? invalidTitle)
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();

        // Act
        var act = () => TodoList.Create(invalidTitle!, null, userId);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Título*obrigatório*");
    }

    [Fact]
    public void Create_WithNullDescription_ShouldCreateWithNullDescription()
    {
        // Arrange
        var title = _faker.Lorem.Sentence(3);
        var userId = Guid.NewGuid().ToString();

        // Act
        var todoList = TodoList.Create(title, null, userId);

        // Assert
        todoList.Description.Should().BeNull();
    }

    [Fact]
    public void Update_WithValidData_ShouldUpdateTodoList()
    {
        // Arrange
        var todoList = TodoList.Create("Original", "Original Desc", Guid.NewGuid().ToString());
        var newTitle = _faker.Lorem.Sentence(3);
        var newDescription = _faker.Lorem.Paragraph();

        // Act
        todoList.Update(newTitle, newDescription);

        // Assert
        todoList.Title.Should().Be(newTitle.Trim());
        todoList.Description.Should().Be(newDescription.Trim());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Update_WithInvalidTitle_ShouldThrowDomainException(string? invalidTitle)
    {
        // Arrange
        var todoList = TodoList.Create("Original", null, Guid.NewGuid().ToString());

        // Act
        var act = () => todoList.Update(invalidTitle!, null);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Título*obrigatório*");
    }

    [Fact]
    public void AddItem_ShouldAddItemToCollection()
    {
        // Arrange
        var todoList = TodoList.Create("My List", null, Guid.NewGuid().ToString());
        var item = TodoItem.Create("Task 1", null, null, TodoPriority.Medium, todoList.Id);

        // Act
        todoList.AddItem(item);

        // Assert
        todoList.Items.Should().ContainSingle();
        todoList.Items.Should().Contain(item);
    }
}
```

**TodoItemTests.cs**

```csharp
namespace TodoApp.Domain.Tests.Entities;

public class TodoItemTests
{
    private readonly Faker _faker = new();

    [Fact]
    public void Create_WithValidData_ShouldCreateTodoItem()
    {
        // Arrange
        var title = _faker.Lorem.Sentence(3);
        var description = _faker.Lorem.Paragraph();
        var dueDate = DateTime.UtcNow.AddDays(7);
        var priority = TodoPriority.High;
        var todoListId = Guid.NewGuid();

        // Act
        var item = TodoItem.Create(title, description, dueDate, priority, todoListId);

        // Assert
        item.Should().NotBeNull();
        item.Id.Should().NotBeEmpty();
        item.Title.Should().Be(title.Trim());
        item.Description.Should().Be(description.Trim());
        item.DueDate.Should().Be(dueDate);
        item.Priority.Should().Be(priority);
        item.TodoListId.Should().Be(todoListId);
        item.IsCompleted.Should().BeFalse();
        item.CompletedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidTitle_ShouldThrowDomainException(string? invalidTitle)
    {
        // Act
        var act = () => TodoItem.Create(invalidTitle!, null, null, TodoPriority.Low, Guid.NewGuid());

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Título*obrigatório*");
    }

    [Fact]
    public void Complete_WhenNotCompleted_ShouldMarkAsCompleted()
    {
        // Arrange
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, Guid.NewGuid());
        var beforeComplete = DateTime.UtcNow;

        // Act
        item.Complete();

        // Assert
        item.IsCompleted.Should().BeTrue();
        item.CompletedAt.Should().NotBeNull();
        item.CompletedAt.Should().BeOnOrAfter(beforeComplete);
    }

    [Fact]
    public void Complete_WhenAlreadyCompleted_ShouldNotChangeCompletedAt()
    {
        // Arrange
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, Guid.NewGuid());
        item.Complete();
        var originalCompletedAt = item.CompletedAt;

        // Act
        item.Complete();

        // Assert
        item.CompletedAt.Should().Be(originalCompletedAt);
    }

    [Fact]
    public void Uncomplete_WhenCompleted_ShouldMarkAsNotCompleted()
    {
        // Arrange
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, Guid.NewGuid());
        item.Complete();

        // Act
        item.Uncomplete();

        // Assert
        item.IsCompleted.Should().BeFalse();
        item.CompletedAt.Should().BeNull();
    }

    [Fact]
    public void Update_WithValidData_ShouldUpdateAllFields()
    {
        // Arrange
        var item = TodoItem.Create("Original", "Desc", null, TodoPriority.Low, Guid.NewGuid());
        var newTitle = _faker.Lorem.Sentence(3);
        var newDescription = _faker.Lorem.Paragraph();
        var newDueDate = DateTime.UtcNow.AddDays(14);
        var newPriority = TodoPriority.Critical;

        // Act
        item.Update(newTitle, newDescription, newDueDate, newPriority);

        // Assert
        item.Title.Should().Be(newTitle.Trim());
        item.Description.Should().Be(newDescription.Trim());
        item.DueDate.Should().Be(newDueDate);
        item.Priority.Should().Be(newPriority);
    }

    [Theory]
    [InlineData(TodoPriority.Low)]
    [InlineData(TodoPriority.Medium)]
    [InlineData(TodoPriority.High)]
    [InlineData(TodoPriority.Critical)]
    public void Create_WithDifferentPriorities_ShouldSetCorrectPriority(TodoPriority priority)
    {
        // Act
        var item = TodoItem.Create("Task", null, null, priority, Guid.NewGuid());

        // Assert
        item.Priority.Should().Be(priority);
    }
}
```

---

### Testes Unitários - Application

Os testes de Application validam handlers, validators e behaviors usando mocks.

**Fakes e Builders**

```csharp
namespace TodoApp.Application.Tests.Common;

public static class TodoListFaker
{
    private static readonly Faker<TodoList> _faker = new Faker<TodoList>()
        .CustomInstantiator(f => TodoList.Create(
            f.Lorem.Sentence(3),
            f.Lorem.Paragraph(),
            Guid.NewGuid().ToString()));

    public static TodoList Generate() => _faker.Generate();
    public static List<TodoList> Generate(int count) => _faker.Generate(count);
}

public static class TodoItemFaker
{
    public static TodoItem Generate(Guid? todoListId = null) =>
        TodoItem.Create(
            new Faker().Lorem.Sentence(3),
            new Faker().Lorem.Paragraph(),
            DateTime.UtcNow.AddDays(7),
            new Faker().PickRandom<TodoPriority>(),
            todoListId ?? Guid.NewGuid());
}
```

**CreateTodoListCommandTests.cs**

```csharp
namespace TodoApp.Application.Tests.Features.TodoLists.Commands;

public class CreateTodoListCommandTests
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly CreateTodoListCommandHandler _handler;
    private readonly Faker _faker = new();

    public CreateTodoListCommandTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _currentUser = Substitute.For<ICurrentUserService>();
        
        var todoLists = new List<TodoList>();
        var mockDbSet = todoLists.BuildMockDbSet();
        _context.TodoLists.Returns(mockDbSet);
        
        _currentUser.UserId.Returns(Guid.NewGuid().ToString());
        
        _handler = new CreateTodoListCommandHandler(_context, _currentUser);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldCreateTodoListAndReturnId()
    {
        // Arrange
        var command = new CreateTodoListCommand(
            _faker.Lorem.Sentence(3),
            _faker.Lorem.Paragraph());

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeEmpty();
        _context.TodoLists.Received(1).Add(Arg.Is<TodoList>(x =>
            x.Title == command.Title.Trim() &&
            x.Description == command.Description!.Trim() &&
            x.UserId == _currentUser.UserId));
        await _context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithNullDescription_ShouldCreateTodoListWithNullDescription()
    {
        // Arrange
        var command = new CreateTodoListCommand(_faker.Lorem.Sentence(3), null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeEmpty();
        _context.TodoLists.Received(1).Add(Arg.Is<TodoList>(x => x.Description == null));
    }
}
```

**CreateTodoListCommandValidatorTests.cs**

```csharp
namespace TodoApp.Application.Tests.Features.TodoLists.Commands;

public class CreateTodoListCommandValidatorTests
{
    private readonly CreateTodoListCommandValidator _validator = new();
    private readonly Faker _faker = new();

    [Fact]
    public async Task Validate_WithValidCommand_ShouldNotHaveErrors()
    {
        // Arrange
        var command = new CreateTodoListCommand(
            _faker.Lorem.Sentence(3),
            _faker.Lorem.Paragraph());

        // Act
        var result = await _validator.ValidateAsync(command);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Validate_WithEmptyTitle_ShouldHaveValidationError(string? title)
    {
        // Arrange
        var command = new CreateTodoListCommand(title!, null);

        // Act
        var result = await _validator.ValidateAsync(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle()
            .Which.PropertyName.Should().Be(nameof(CreateTodoListCommand.Title));
    }

    [Fact]
    public async Task Validate_WithTitleExceedingMaxLength_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateTodoListCommand(
            _faker.Lorem.Letter(201),
            null);

        // Act
        var result = await _validator.ValidateAsync(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreateTodoListCommand.Title));
    }

    [Fact]
    public async Task Validate_WithDescriptionExceedingMaxLength_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateTodoListCommand(
            _faker.Lorem.Sentence(3),
            _faker.Lorem.Letter(1001));

        // Act
        var result = await _validator.ValidateAsync(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreateTodoListCommand.Description));
    }
}
```

**CreateTodoItemCommandTests.cs**

```csharp
namespace TodoApp.Application.Tests.Features.TodoItems.Commands;

public class CreateTodoItemCommandTests
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly CreateTodoItemCommandHandler _handler;
    private readonly Faker _faker = new();
    private readonly string _userId;

    public CreateTodoItemCommandTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _currentUser = Substitute.For<ICurrentUserService>();
        
        _userId = Guid.NewGuid().ToString();
        _currentUser.UserId.Returns(_userId);
        
        _handler = new CreateTodoItemCommandHandler(_context, _currentUser);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldCreateTodoItemAndReturnId()
    {
        // Arrange
        var todoList = TodoList.Create("My List", null, _userId);
        var todoLists = new List<TodoList> { todoList }.AsQueryable().BuildMockDbSet();
        _context.TodoLists.Returns(todoLists);
        
        var todoItems = new List<TodoItem>();
        var mockItemsDbSet = todoItems.BuildMockDbSet();
        _context.TodoItems.Returns(mockItemsDbSet);

        var command = new CreateTodoItemCommand(
            todoList.Id,
            _faker.Lorem.Sentence(3),
            _faker.Lorem.Paragraph(),
            DateTime.UtcNow.AddDays(7),
            TodoPriority.High);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeEmpty();
        _context.TodoItems.Received(1).Add(Arg.Is<TodoItem>(x =>
            x.Title == command.Title.Trim() &&
            x.TodoListId == todoList.Id &&
            x.Priority == TodoPriority.High));
        await _context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithNonExistentTodoList_ShouldThrowNotFoundException()
    {
        // Arrange
        var todoLists = new List<TodoList>().AsQueryable().BuildMockDbSet();
        _context.TodoLists.Returns(todoLists);

        var command = new CreateTodoItemCommand(
            Guid.NewGuid(),
            _faker.Lorem.Sentence(3),
            null,
            null,
            TodoPriority.Low);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WithTodoListFromAnotherUser_ShouldThrowNotFoundException()
    {
        // Arrange
        var anotherUserList = TodoList.Create("Other List", null, Guid.NewGuid().ToString());
        var todoLists = new List<TodoList> { anotherUserList }.AsQueryable().BuildMockDbSet();
        _context.TodoLists.Returns(todoLists);

        var command = new CreateTodoItemCommand(
            anotherUserList.Id,
            _faker.Lorem.Sentence(3),
            null,
            null,
            TodoPriority.Low);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
```

**CompleteTodoItemCommandTests.cs**

```csharp
namespace TodoApp.Application.Tests.Features.TodoItems.Commands;

public class CompleteTodoItemCommandTests
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly CompleteTodoItemCommandHandler _handler;
    private readonly string _userId;

    public CompleteTodoItemCommandTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _currentUser = Substitute.For<ICurrentUserService>();
        
        _userId = Guid.NewGuid().ToString();
        _currentUser.UserId.Returns(_userId);
        
        _handler = new CompleteTodoItemCommandHandler(_context, _currentUser);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldMarkItemAsCompleted()
    {
        // Arrange
        var todoList = TodoList.Create("My List", null, _userId);
        var todoItem = TodoItem.Create("Task", null, null, TodoPriority.Medium, todoList.Id);
        
        // Setup mock to return the item with its TodoList
        var todoItems = new List<TodoItem> { todoItem }.AsQueryable().BuildMockDbSet();
        _context.TodoItems.Returns(todoItems);

        var command = new CompleteTodoItemCommand(todoItem.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        todoItem.IsCompleted.Should().BeTrue();
        todoItem.CompletedAt.Should().NotBeNull();
        await _context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithNonExistentItem_ShouldThrowNotFoundException()
    {
        // Arrange
        var todoItems = new List<TodoItem>().AsQueryable().BuildMockDbSet();
        _context.TodoItems.Returns(todoItems);

        var command = new CompleteTodoItemCommand(Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
```

**GetTodoItemsQueryTests.cs**

```csharp
namespace TodoApp.Application.Tests.Features.TodoItems.Queries;

public class GetTodoItemsQueryTests
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly GetTodoItemsQueryHandler _handler;
    private readonly string _userId;

    public GetTodoItemsQueryTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _currentUser = Substitute.For<ICurrentUserService>();
        
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();
        
        _userId = Guid.NewGuid().ToString();
        _currentUser.UserId.Returns(_userId);
        
        _handler = new GetTodoItemsQueryHandler(_context, _currentUser, _mapper);
    }

    [Fact]
    public async Task Handle_WithValidQuery_ShouldReturnPaginatedItems()
    {
        // Arrange
        var todoList = TodoList.Create("My List", null, _userId);
        var items = Enumerable.Range(1, 25)
            .Select(i => TodoItem.Create($"Task {i}", null, null, TodoPriority.Medium, todoList.Id))
            .ToList();
        
        // Setup includes for TodoList navigation
        var todoItems = items.AsQueryable().BuildMockDbSet();
        _context.TodoItems.Returns(todoItems);

        var query = new GetTodoItemsQuery(todoList.Id, Page: 1, PageSize: 10);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(10);
        result.TotalCount.Should().Be(25);
        result.TotalPages.Should().Be(3);
        result.HasNextPage.Should().BeTrue();
        result.HasPreviousPage.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WithIsCompletedFilter_ShouldReturnOnlyCompletedItems()
    {
        // Arrange
        var todoList = TodoList.Create("My List", null, _userId);
        var completedItem = TodoItem.Create("Completed", null, null, TodoPriority.Low, todoList.Id);
        completedItem.Complete();
        var pendingItem = TodoItem.Create("Pending", null, null, TodoPriority.Low, todoList.Id);
        
        var items = new List<TodoItem> { completedItem, pendingItem };
        var todoItems = items.AsQueryable().BuildMockDbSet();
        _context.TodoItems.Returns(todoItems);

        var query = new GetTodoItemsQuery(todoList.Id, IsCompleted: true);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items.First().IsCompleted.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithPriorityFilter_ShouldReturnOnlyMatchingPriority()
    {
        // Arrange
        var todoList = TodoList.Create("My List", null, _userId);
        var highPriorityItem = TodoItem.Create("High", null, null, TodoPriority.High, todoList.Id);
        var lowPriorityItem = TodoItem.Create("Low", null, null, TodoPriority.Low, todoList.Id);
        
        var items = new List<TodoItem> { highPriorityItem, lowPriorityItem };
        var todoItems = items.AsQueryable().BuildMockDbSet();
        _context.TodoItems.Returns(todoItems);

        var query = new GetTodoItemsQuery(todoList.Id, Priority: TodoPriority.High);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items.First().Priority.Should().Be(TodoPriority.High);
    }
}
```

**ValidationBehaviorTests.cs**

```csharp
namespace TodoApp.Application.Tests.Common.Behaviors;

public class ValidationBehaviorTests
{
    [Fact]
    public async Task Handle_WithValidRequest_ShouldCallNext()
    {
        // Arrange
        var validators = new List<IValidator<CreateTodoListCommand>>
        {
            new CreateTodoListCommandValidator()
        };
        
        var behavior = new ValidationBehavior<CreateTodoListCommand, Guid>(validators);
        var command = new CreateTodoListCommand("Valid Title", "Description");
        var expectedId = Guid.NewGuid();
        
        Task<Guid> Next() => Task.FromResult(expectedId);

        // Act
        var result = await behavior.Handle(command, Next, CancellationToken.None);

        // Assert
        result.Should().Be(expectedId);
    }

    [Fact]
    public async Task Handle_WithInvalidRequest_ShouldThrowValidationException()
    {
        // Arrange
        var validators = new List<IValidator<CreateTodoListCommand>>
        {
            new CreateTodoListCommandValidator()
        };
        
        var behavior = new ValidationBehavior<CreateTodoListCommand, Guid>(validators);
        var command = new CreateTodoListCommand("", null); // Invalid: empty title
        
        Task<Guid> Next() => Task.FromResult(Guid.NewGuid());

        // Act
        var act = () => behavior.Handle(command, Next, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .Where(ex => ex.Errors.ContainsKey(nameof(CreateTodoListCommand.Title)));
    }

    [Fact]
    public async Task Handle_WithNoValidators_ShouldCallNext()
    {
        // Arrange
        var validators = Enumerable.Empty<IValidator<CreateTodoListCommand>>();
        var behavior = new ValidationBehavior<CreateTodoListCommand, Guid>(validators);
        var command = new CreateTodoListCommand("", null); // Would be invalid, but no validators
        var expectedId = Guid.NewGuid();
        
        Task<Guid> Next() => Task.FromResult(expectedId);

        // Act
        var result = await behavior.Handle(command, Next, CancellationToken.None);

        // Assert
        result.Should().Be(expectedId);
    }
}
```

---

### Testes Unitários - Infrastructure

**JwtServiceTests.cs**

```csharp
namespace TodoApp.Infrastructure.Tests.Identity;

public class JwtServiceTests
{
    private readonly IConfiguration _configuration;
    private readonly JwtService _jwtService;

    public JwtServiceTests()
    {
        var configValues = new Dictionary<string, string?>
        {
            ["JwtSettings:Secret"] = "YourSuperSecretKeyThatIsAtLeast32CharactersLong!",
            ["JwtSettings:Issuer"] = "TestIssuer",
            ["JwtSettings:Audience"] = "TestAudience",
            ["JwtSettings:ExpirationMinutes"] = "60"
        };
        
        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();
            
        _jwtService = new JwtService(_configuration);
    }

    [Fact]
    public void GenerateToken_WithValidUser_ShouldReturnValidJwt()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            Email = "test@example.com",
            FullName = "Test User"
        };
        var roles = new List<string> { "User" };

        // Act
        var token = _jwtService.GenerateToken(user, roles);

        // Assert
        token.Should().NotBeNullOrEmpty();
        
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);
        
        jwtToken.Issuer.Should().Be("TestIssuer");
        jwtToken.Audiences.Should().Contain("TestAudience");
        jwtToken.Claims.Should().Contain(c => c.Type == ClaimTypes.Email && c.Value == user.Email);
        jwtToken.Claims.Should().Contain(c => c.Type == ClaimTypes.NameIdentifier && c.Value == user.Id);
        jwtToken.Claims.Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == "User");
    }

    [Fact]
    public void GenerateToken_WithMultipleRoles_ShouldIncludeAllRolesInToken()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            Email = "admin@example.com",
            FullName = "Admin User"
        };
        var roles = new List<string> { "User", "Admin", "SuperAdmin" };

        // Act
        var token = _jwtService.GenerateToken(user, roles);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);
        
        var roleClaims = jwtToken.Claims.Where(c => c.Type == ClaimTypes.Role).ToList();
        roleClaims.Should().HaveCount(3);
        roleClaims.Select(c => c.Value).Should().BeEquivalentTo(roles);
    }

    [Fact]
    public void GenerateToken_ShouldSetCorrectExpiration()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            Email = "test@example.com",
            FullName = "Test User"
        };
        var beforeGeneration = DateTime.UtcNow;

        // Act
        var token = _jwtService.GenerateToken(user, []);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);
        
        jwtToken.ValidTo.Should().BeCloseTo(beforeGeneration.AddMinutes(60), TimeSpan.FromSeconds(5));
    }
}
```

---

### Testes de Integração

Os testes de integração validam o sistema completo, usando banco de dados real via Testcontainers.

**TestWebApplicationFactory.cs**

```csharp
namespace TodoApp.IntegrationTests;

public class TestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("todoapp_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Remove existing DbContext registration
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (descriptor != null)
                services.Remove(descriptor);

            // Add test database
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(_dbContainer.GetConnectionString()));

            // Ensure database is created
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.EnsureCreated();
        });

        builder.UseEnvironment("Testing");
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _dbContainer.StopAsync();
    }
}
```

**IntegrationTestBase.cs**

```csharp
namespace TodoApp.IntegrationTests;

[Collection("Integration")]
public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected readonly TestWebApplicationFactory Factory;
    protected readonly HttpClient Client;
    protected readonly Faker Faker = new();
    
    private readonly Respawner _respawner;
    private readonly string _connectionString;

    protected IntegrationTestBase(TestWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
        
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        _connectionString = db.Database.GetConnectionString()!;
    }

    public async Task InitializeAsync()
    {
        // Reset database state before each test
        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"],
            TablesToIgnore = ["__EFMigrationsHistory"]
        });
        
        await _respawner.ResetAsync(connection);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    protected async Task<string> GetAuthTokenAsync(string email = "test@example.com", string password = "Test123!")
    {
        // Register user
        var registerResponse = await Client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            Email = email,
            Password = password,
            FullName = Faker.Name.FullName()
        });
        
        if (!registerResponse.IsSuccessStatusCode)
        {
            // User might already exist, try login
            var loginResponse = await Client.PostAsJsonAsync("/api/v1/auth/login", new
            {
                Email = email,
                Password = password
            });
            loginResponse.EnsureSuccessStatusCode();
            var loginResult = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
            return loginResult!.Token;
        }
        
        var result = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();
        return result!.Token;
    }

    protected void SetAuthToken(string token)
    {
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    protected async Task<Guid> CreateTodoListAsync(string? title = null)
    {
        var response = await Client.PostAsJsonAsync("/api/v1/todolists", new
        {
            Title = title ?? Faker.Lorem.Sentence(3),
            Description = Faker.Lorem.Paragraph()
        });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    protected async Task<Guid> CreateTodoItemAsync(Guid todoListId, string? title = null)
    {
        var response = await Client.PostAsJsonAsync("/api/v1/todoitems", new
        {
            TodoListId = todoListId,
            Title = title ?? Faker.Lorem.Sentence(3),
            Description = Faker.Lorem.Paragraph(),
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TodoPriority.Medium
        });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>();
    }
}

[CollectionDefinition("Integration")]
public class IntegrationTestCollection : ICollectionFixture<TestWebApplicationFactory> { }
```

**AuthControllerTests.cs**

```csharp
namespace TodoApp.IntegrationTests.Controllers;

public class AuthControllerTests(TestWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Register_WithValidData_ShouldReturnTokenAndUserInfo()
    {
        // Arrange
        var request = new
        {
            Email = Faker.Internet.Email(),
            Password = "ValidPass123!",
            FullName = Faker.Name.FullName()
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        result.Should().NotBeNull();
        result!.Token.Should().NotBeNullOrEmpty();
        result.Email.Should().Be(request.Email);
        result.FullName.Should().Be(request.FullName);
    }

    [Fact]
    public async Task Register_WithExistingEmail_ShouldReturnBadRequest()
    {
        // Arrange
        var email = Faker.Internet.Email();
        await Client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            Email = email,
            Password = "ValidPass123!",
            FullName = Faker.Name.FullName()
        });

        // Act - Try to register with same email
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            Email = email,
            Password = "AnotherPass123!",
            FullName = Faker.Name.FullName()
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_WithWeakPassword_ShouldReturnBadRequest()
    {
        // Arrange
        var request = new
        {
            Email = Faker.Internet.Email(),
            Password = "weak",
            FullName = Faker.Name.FullName()
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnToken()
    {
        // Arrange
        var email = Faker.Internet.Email();
        var password = "ValidPass123!";
        
        await Client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            Email = email,
            Password = password,
            FullName = Faker.Name.FullName()
        });

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            Email = email,
            Password = password
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        result!.Token.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ShouldReturnUnauthorized()
    {
        // Arrange
        var email = Faker.Internet.Email();
        await Client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            Email = email,
            Password = "ValidPass123!",
            FullName = Faker.Name.FullName()
        });

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            Email = email,
            Password = "WrongPassword123!"
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
```

**TodoListsControllerTests.cs**

```csharp
namespace TodoApp.IntegrationTests.Controllers;

public class TodoListsControllerTests(TestWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task GetAll_WithoutAuth_ShouldReturnUnauthorized()
    {
        // Act
        var response = await Client.GetAsync("/api/v1/todolists");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetAll_WithAuth_ShouldReturnEmptyList()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);

        // Act
        var response = await Client.GetAsync("/api/v1/todolists");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<PaginatedList<TodoListDto>>();
        result!.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Create_WithValidData_ShouldCreateTodoList()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var request = new
        {
            Title = Faker.Lorem.Sentence(3),
            Description = Faker.Lorem.Paragraph()
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/todolists", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var id = await response.Content.ReadFromJsonAsync<Guid>();
        id.Should().NotBeEmpty();
        
        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().Contain(id.ToString());
    }

    [Fact]
    public async Task Create_WithEmptyTitle_ShouldReturnBadRequest()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/todolists", new
        {
            Title = "",
            Description = "Some description"
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetById_WithExistingList_ShouldReturnTodoList()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var listId = await CreateTodoListAsync("My Test List");

        // Act
        var response = await Client.GetAsync($"/api/v1/todolists/{listId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<TodoListDetailDto>();
        result!.Id.Should().Be(listId);
        result.Title.Should().Be("My Test List");
    }

    [Fact]
    public async Task GetById_WithNonExistentList_ShouldReturnNotFound()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);

        // Act
        var response = await Client.GetAsync($"/api/v1/todolists/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetById_WithAnotherUsersList_ShouldReturnNotFound()
    {
        // Arrange
        var token1 = await GetAuthTokenAsync("user1@test.com");
        SetAuthToken(token1);
        var listId = await CreateTodoListAsync();
        
        var token2 = await GetAuthTokenAsync("user2@test.com");
        SetAuthToken(token2);

        // Act
        var response = await Client.GetAsync($"/api/v1/todolists/{listId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_WithValidData_ShouldUpdateTodoList()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var listId = await CreateTodoListAsync();
        var updateRequest = new
        {
            Id = listId,
            Title = "Updated Title",
            Description = "Updated Description"
        };

        // Act
        var response = await Client.PutAsJsonAsync($"/api/v1/todolists/{listId}", updateRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        // Verify update
        var getResponse = await Client.GetAsync($"/api/v1/todolists/{listId}");
        var result = await getResponse.Content.ReadFromJsonAsync<TodoListDetailDto>();
        result!.Title.Should().Be("Updated Title");
    }

    [Fact]
    public async Task Delete_WithExistingList_ShouldDeleteTodoList()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var listId = await CreateTodoListAsync();

        // Act
        var response = await Client.DeleteAsync($"/api/v1/todolists/{listId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        // Verify deletion
        var getResponse = await Client.GetAsync($"/api/v1/todolists/{listId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_ShouldCascadeDeleteItems()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var listId = await CreateTodoListAsync();
        var itemId = await CreateTodoItemAsync(listId);

        // Act
        await Client.DeleteAsync($"/api/v1/todolists/{listId}");

        // Assert
        var response = await Client.GetAsync($"/api/v1/todoitems/{itemId}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
```

**TodoItemsControllerTests.cs**

```csharp
namespace TodoApp.IntegrationTests.Controllers;

public class TodoItemsControllerTests(TestWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Create_WithValidData_ShouldCreateTodoItem()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var listId = await CreateTodoListAsync();
        var request = new
        {
            TodoListId = listId,
            Title = Faker.Lorem.Sentence(3),
            Description = Faker.Lorem.Paragraph(),
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TodoPriority.High
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/todoitems", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var id = await response.Content.ReadFromJsonAsync<Guid>();
        id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Create_WithNonExistentList_ShouldReturnNotFound()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/todoitems", new
        {
            TodoListId = Guid.NewGuid(),
            Title = "Test Item",
            Priority = TodoPriority.Low
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAll_WithFilters_ShouldReturnFilteredItems()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var listId = await CreateTodoListAsync();
        
        // Create items with different priorities
        await CreateTodoItemWithPriorityAsync(listId, TodoPriority.Low);
        await CreateTodoItemWithPriorityAsync(listId, TodoPriority.High);
        await CreateTodoItemWithPriorityAsync(listId, TodoPriority.High);

        // Act
        var response = await Client.GetAsync($"/api/v1/todoitems?todoListId={listId}&priority=High");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<PaginatedList<TodoItemDto>>();
        result!.Items.Should().HaveCount(2);
        result.Items.Should().OnlyContain(x => x.Priority == TodoPriority.High);
    }

    [Fact]
    public async Task Complete_ShouldMarkItemAsCompleted()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var listId = await CreateTodoListAsync();
        var itemId = await CreateTodoItemAsync(listId);

        // Act
        var response = await Client.PatchAsync($"/api/v1/todoitems/{itemId}/complete", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        // Verify
        var getResponse = await Client.GetAsync($"/api/v1/todoitems/{itemId}");
        var result = await getResponse.Content.ReadFromJsonAsync<TodoItemDto>();
        result!.IsCompleted.Should().BeTrue();
        result.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Uncomplete_ShouldMarkItemAsNotCompleted()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var listId = await CreateTodoListAsync();
        var itemId = await CreateTodoItemAsync(listId);
        
        await Client.PatchAsync($"/api/v1/todoitems/{itemId}/complete", null);

        // Act
        var response = await Client.PatchAsync($"/api/v1/todoitems/{itemId}/uncomplete", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        // Verify
        var getResponse = await Client.GetAsync($"/api/v1/todoitems/{itemId}");
        var result = await getResponse.Content.ReadFromJsonAsync<TodoItemDto>();
        result!.IsCompleted.Should().BeFalse();
        result.CompletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Update_WithValidData_ShouldUpdateItem()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var listId = await CreateTodoListAsync();
        var itemId = await CreateTodoItemAsync(listId);
        
        var updateRequest = new
        {
            Id = itemId,
            Title = "Updated Title",
            Description = "Updated Description",
            DueDate = DateTime.UtcNow.AddDays(14),
            Priority = TodoPriority.Critical
        };

        // Act
        var response = await Client.PutAsJsonAsync($"/api/v1/todoitems/{itemId}", updateRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        // Verify
        var getResponse = await Client.GetAsync($"/api/v1/todoitems/{itemId}");
        var result = await getResponse.Content.ReadFromJsonAsync<TodoItemDto>();
        result!.Title.Should().Be("Updated Title");
        result.Priority.Should().Be(TodoPriority.Critical);
    }

    [Fact]
    public async Task Delete_ShouldRemoveItem()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var listId = await CreateTodoListAsync();
        var itemId = await CreateTodoItemAsync(listId);

        // Act
        var response = await Client.DeleteAsync($"/api/v1/todoitems/{itemId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        // Verify
        var getResponse = await Client.GetAsync($"/api/v1/todoitems/{itemId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Pagination_ShouldWorkCorrectly()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthToken(token);
        
        var listId = await CreateTodoListAsync();
        
        // Create 25 items
        for (int i = 0; i < 25; i++)
        {
            await CreateTodoItemAsync(listId, $"Task {i + 1}");
        }

        // Act - Get first page
        var response1 = await Client.GetAsync($"/api/v1/todoitems?todoListId={listId}&page=1&pageSize=10");
        var page1 = await response1.Content.ReadFromJsonAsync<PaginatedList<TodoItemDto>>();

        // Act - Get second page
        var response2 = await Client.GetAsync($"/api/v1/todoitems?todoListId={listId}&page=2&pageSize=10");
        var page2 = await response2.Content.ReadFromJsonAsync<PaginatedList<TodoItemDto>>();

        // Assert
        page1!.Items.Should().HaveCount(10);
        page1.TotalCount.Should().Be(25);
        page1.TotalPages.Should().Be(3);
        page1.HasNextPage.Should().BeTrue();
        page1.HasPreviousPage.Should().BeFalse();

        page2!.Items.Should().HaveCount(10);
        page2.HasNextPage.Should().BeTrue();
        page2.HasPreviousPage.Should().BeTrue();
    }

    private async Task<Guid> CreateTodoItemWithPriorityAsync(Guid listId, TodoPriority priority)
    {
        var response = await Client.PostAsJsonAsync("/api/v1/todoitems", new
        {
            TodoListId = listId,
            Title = Faker.Lorem.Sentence(3),
            Priority = priority
        });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>();
    }
}
```

---

### Docker Compose para Testes

**docker-compose.tests.yml**

```yaml
services:
  tests:
    build:
      context: .
      dockerfile: tests/Dockerfile.tests
    depends_on:
      db-test:
        condition: service_healthy
    environment:
      - DOTNET_ENVIRONMENT=Testing
    networks:
      - test-network

  db-test:
    image: postgres:16-alpine
    environment:
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
      POSTGRES_DB: todoapp_test
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres"]
      interval: 5s
      timeout: 5s
      retries: 5
    networks:
      - test-network

networks:
  test-network:
    driver: bridge
```

**Dockerfile.tests**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .
RUN dotnet restore

ENTRYPOINT ["dotnet", "test", "--no-restore", "--logger:trx", "--results-directory:/testresults"]
```

---

### Comandos para Executar Testes

```bash
# Executar todos os testes
dotnet test

# Executar com cobertura
dotnet test --collect:"XPlat Code Coverage"

# Executar apenas testes unitários
dotnet test --filter "FullyQualifiedName~UnitTests"

# Executar apenas testes de integração
dotnet test --filter "FullyQualifiedName~IntegrationTests"

# Executar com output detalhado
dotnet test --logger "console;verbosity=detailed"

# Gerar relatório de cobertura
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html

# Via Docker
docker-compose -f docker-compose.tests.yml up --build --abort-on-container-exit
```

---

### Helpers para Testes

**MockDbSetExtensions.cs**

```csharp
namespace TodoApp.Application.Tests.Common;

public static class MockDbSetExtensions
{
    public static DbSet<T> BuildMockDbSet<T>(this IEnumerable<T> source) where T : class
    {
        var queryable = source.AsQueryable();
        var mockSet = Substitute.For<DbSet<T>, IQueryable<T>, IAsyncEnumerable<T>>();

        ((IQueryable<T>)mockSet).Provider.Returns(new TestAsyncQueryProvider<T>(queryable.Provider));
        ((IQueryable<T>)mockSet).Expression.Returns(queryable.Expression);
        ((IQueryable<T>)mockSet).ElementType.Returns(queryable.ElementType);
        ((IQueryable<T>)mockSet).GetEnumerator().Returns(queryable.GetEnumerator());
        
        ((IAsyncEnumerable<T>)mockSet).GetAsyncEnumerator(Arg.Any<CancellationToken>())
            .Returns(new TestAsyncEnumerator<T>(queryable.GetEnumerator()));

        return mockSet;
    }
}

internal class TestAsyncQueryProvider<T> : IAsyncQueryProvider
{
    private readonly IQueryProvider _inner;

    public TestAsyncQueryProvider(IQueryProvider inner) => _inner = inner;

    public IQueryable CreateQuery(Expression expression) => new TestAsyncEnumerable<T>(expression);
    public IQueryable<TElement> CreateQuery<TElement>(Expression expression) => new TestAsyncEnumerable<TElement>(expression);
    public object? Execute(Expression expression) => _inner.Execute(expression);
    public TResult Execute<TResult>(Expression expression) => _inner.Execute<TResult>(expression);
    
    public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
    {
        var resultType = typeof(TResult).GetGenericArguments()[0];
        var executionResult = typeof(IQueryProvider)
            .GetMethod(nameof(IQueryProvider.Execute), 1, [typeof(Expression)])!
            .MakeGenericMethod(resultType)
            .Invoke(_inner, [expression]);

        return (TResult)typeof(Task).GetMethod(nameof(Task.FromResult))!
            .MakeGenericMethod(resultType)
            .Invoke(null, [executionResult])!;
    }
}

internal class TestAsyncEnumerable<T> : EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryable<T>
{
    public TestAsyncEnumerable(Expression expression) : base(expression) { }
    
    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
        => new TestAsyncEnumerator<T>(this.AsEnumerable().GetEnumerator());

    IQueryProvider IQueryable.Provider => new TestAsyncQueryProvider<T>(this);
}

internal class TestAsyncEnumerator<T> : IAsyncEnumerator<T>
{
    private readonly IEnumerator<T> _inner;

    public TestAsyncEnumerator(IEnumerator<T> inner) => _inner = inner;

    public T Current => _inner.Current;
    public ValueTask<bool> MoveNextAsync() => new(_inner.MoveNext());
    public ValueTask DisposeAsync()
    {
        _inner.Dispose();
        return ValueTask.CompletedTask;
    }
}
```

---

### Métricas de Cobertura Esperadas

| Camada | Cobertura Mínima |
|--------|------------------|
| Domain | 90%+ |
| Application (Handlers) | 85%+ |
| Application (Validators) | 100% |
| Infrastructure | 70%+ |
| Integration Tests | N/A (validam fluxos) |

---

### Convenções de Nomenclatura para Testes

```
[Método]_[Cenário]_[ResultadoEsperado]
```

Exemplos:
- `Create_WithValidData_ShouldCreateTodoList`
- `Handle_WithNonExistentTodoList_ShouldThrowNotFoundException`
- `Validate_WithEmptyTitle_ShouldHaveValidationError`
- `Complete_WhenAlreadyCompleted_ShouldNotChangeCompletedAt`

## Segurança

A aplicação implementa múltiplas camadas de segurança:

### Arquitetura de Segurança

```
┌─────────────────────────────────────────────────────────────────┐
│                        Requisição HTTP                          │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                    Rate Limiting Middleware                      │
│              (30 req/min anonymous, 200 req/min auth)           │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                    CORS Middleware                               │
│              (Validação de origem configurável)                  │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                Security Headers Middleware                       │
│     (X-Content-Type-Options, X-Frame-Options, CSP, etc.)        │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                 Authentication Middleware                        │
│                    (JWT Bearer Token)                            │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                  Authorization Middleware                        │
│                  (Claims-based policies)                         │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                       Controller                                 │
└─────────────────────────────────────────────────────────────────┘
```

### Componentes de Segurança

| Componente | Arquivo | Responsabilidade |
|------------|---------|------------------|
| CorsSettings | `Configuration/CorsSettings.cs` | Configuração de origens permitidas |
| SecurityHeadersSettings | `Configuration/SecurityHeadersSettings.cs` | Headers de segurança |
| SecurityHeadersMiddleware | `Middleware/SecurityHeadersMiddleware.cs` | Injeção de headers |
| RateLimitingExtensions | `Extensions/RateLimitingExtensions.cs` | Políticas de rate limiting |

---

## Tratamento de Erros

A aplicação implementa o padrão RFC 7807 Problem Details para respostas de erro estruturadas.

### Fluxo de Exceções

```
┌─────────────────────────────────────────────────────────────────┐
│                      Handler/Controller                          │
│                 throw ValidationException()                      │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                GlobalExceptionMiddleware                         │
│              Captura exceção não tratada                         │
│              Determina tipo de erro                              │
│              Mapeia para código de erro                          │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                   ApiProblemDetails                              │
│                                                                  │
│  {                                                               │
│    "type": "https://todoapp.com/errors/validation",              │
│    "title": "Validation Error",                                  │
│    "status": 400,                                                │
│    "detail": "...",                                              │
│    "errorCode": "VAL-001",                                       │
│    "traceId": "...",                                             │
│    "errors": { ... }                                             │
│  }                                                               │
└─────────────────────────────────────────────────────────────────┘
```

### Mapeamento de Exceções

| Exceção | Status HTTP | Error Code |
|---------|-------------|------------|
| `ValidationException` | 400 | VAL-001 |
| `NotFoundException` | 404 | RES-001 |
| `DomainException` | 400 | BUS-001 |
| `UnauthorizedAccessException` | 403 | AUTH-003 |
| `Exception` | 500 | SYS-001 |

---

## Resiliência

Políticas de resiliência para garantir estabilidade e recuperação automática.

### Arquitetura de Resiliência

```
┌─────────────────────────────────────────────────────────────────┐
│                      HTTP Client Call                            │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                   Timeout Policy (30s)                           │
│              Limite de tempo por requisição                      │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                   Retry Policy (3x)                              │
│         Exponential backoff: 2s, 4s, 8s                          │
│         Apenas para erros transientes                            │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│              Circuit Breaker (50% falhas, 30s)                   │
│         Abre circuito após 50% de falhas                         │
│         Mantém aberto por 30 segundos                            │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                    External Service                              │
└─────────────────────────────────────────────────────────────────┘
```

### Database Resilience

```csharp
options.UseNpgsql(connectionString, npgsqlOptions =>
{
    npgsqlOptions.EnableRetryOnFailure(
        maxRetryCount: 3,
        maxRetryDelay: TimeSpan.FromSeconds(10),
        errorCodesToAdd: null);
});
```

---

## Versionamento da API

Estratégia de versionamento via URL para evolução controlada.

### Configuração

```csharp
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});
```

### Formato de Rota

```
/api/v{version}/[controller]

Exemplos:
- /api/v1/todolists
- /api/v1/todoitems
- /api/v1/auth/register
```

### Controller com Versionamento

```csharp
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
public class TodoListsController : ControllerBase
{
    // ...
}
```

---

## Boas Práticas

1. **Domain**: Mantenha puro, sem dependências externas. Use métodos estáticos `Create()` para factory pattern.

2. **Application**: Um arquivo por Command/Query. Validators separados dos Handlers.

3. **Infrastructure**: Implemente interfaces da Application. Use Interceptors para lógica cross-cutting.

4. **WebApi**: Controllers finos, delegue tudo ao MediatR. Use filters para tratamento de erros.

5. **Testes**: Cada camada deve ter seu projeto de testes. Use Testcontainers para testes de integração com banco real. Mantenha cobertura mínima de 80% no geral.

6. **Segurança**: Nunca commite secrets. Use User Secrets em desenvolvimento e variáveis de ambiente em produção.

7. **Versionamento**: Use versionamento via URL. Mantenha compatibilidade retroativa dentro da mesma major version.

8. **Resiliência**: Configure políticas de retry e circuit breaker para chamadas externas. Use EnableRetryOnFailure para banco de dados.

## Endpoints da API

| Método | Rota | Descrição | Auth |
|--------|------|-----------|------|
| POST | /api/v1/auth/register | Registrar usuário | Não |
| POST | /api/v1/auth/login | Login | Não |
| GET | /api/v1/todolists | Listar listas | Sim |
| GET | /api/v1/todolists/{id} | Obter lista por ID | Sim |
| POST | /api/v1/todolists | Criar lista | Sim |
| PUT | /api/v1/todolists/{id} | Atualizar lista | Sim |
| DELETE | /api/v1/todolists/{id} | Deletar lista | Sim |
| GET | /api/v1/todoitems?todoListId={id} | Listar items | Sim |
| GET | /api/v1/todoitems/{id} | Obter item por ID | Sim |
| POST | /api/v1/todoitems | Criar item | Sim |
| PUT | /api/v1/todoitems/{id} | Atualizar item | Sim |
| PATCH | /api/v1/todoitems/{id}/complete | Completar item | Sim |
| DELETE | /api/v1/todoitems/{id} | Deletar item | Sim |

---

## Observabilidade

### Arquitetura de Observabilidade

```
┌─────────────┐     ┌─────────────┐     ┌─────────────┐
│   Grafana   │────▶│ Prometheus  │────▶│  TodoApp    │
│  :3000      │     │   :9090     │     │   :5000     │
└─────────────┘     └─────────────┘     └──────┬──────┘
                                               │
                    ┌─────────────┐             │
                    │     Seq     │◀────────────┘
                    │   :8081     │     Logs via Serilog
                    └─────────────┘
```

### Fluxo de Observabilidade

```
HTTP Request
    │
    ▼
┌───────────────────────────────────────────────────┐
│           CorrelationIdMiddleware                  │
│  • Extrai ou gera X-Correlation-Id                │
│  • Adiciona ao HttpContext.Items                  │
│  • Push para LogContext (Serilog)                 │
└───────────────────────────────────────────────────┘
    │
    ▼
┌───────────────────────────────────────────────────┐
│              Health Checks                         │
│  • /health → Liveness (self check)                │
│  • /ready  → Readiness (PostgreSQL check)         │
└───────────────────────────────────────────────────┘
    │
    ▼
┌───────────────────────────────────────────────────┐
│           OpenTelemetry                            │
│  • /metrics → Prometheus exporter                 │
│  • ASP.NET Core instrumentation                   │
│  • EF Core instrumentation                        │
│  • Runtime instrumentation                        │
└───────────────────────────────────────────────────┘
    │
    ▼
┌───────────────────────────────────────────────────┐
│         Serilog Request Logging                    │
│  • Enriquece com CorrelationId                    │
│  • Adiciona RequestHost, UserAgent                │
│  • Ajusta LogLevel por status code                │
└───────────────────────────────────────────────────┘
    │
    ▼
Controller → MediatR Pipeline → Handler → Response
```

### Componentes de Observabilidade

#### 1. CorrelationIdMiddleware

Localização: `src/TodoApp.WebApi/Middleware/CorrelationIdMiddleware.cs`

```csharp
// Extrai do header ou gera novo
var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault()
                   ?? Guid.NewGuid().ToString("N");

// Adiciona à resposta
context.Response.Headers.TryAdd("X-Correlation-Id", correlationId);

// Disponibiliza via HttpContext.Items
context.Items["CorrelationId"] = correlationId;

// Push para LogContext do Serilog
using (LogContext.PushProperty("CorrelationId", correlationId))
{
    await next(context);
}
```

#### 2. SerilogExtensions

Localização: `src/TodoApp.WebApi/Extensions/SerilogExtensions.cs`

Configuração:
- Enriquecedores: MachineName, ThreadId, FromLogContext
- Sinks: Console (texto legível em dev, JSON em prod), Seq
- Request logging com enriquecimento customizado
- Ajuste dinâmico de LogLevel por status code

#### 3. HealthCheckExtensions

Localização: `src/TodoApp.WebApi/Extensions/HealthCheckExtensions.cs`

Endpoints:
- `/health` - Liveness probe (tag: `live`)
- `/ready` - Readiness probe (tags: `ready`, `db`)

Checks implementados:
- `self` - Verifica se a aplicação está respondendo
- `postgresql` - Verifica conexão com o banco de dados

#### 4. OpenTelemetryExtensions

Localização: `src/TodoApp.WebApi/Extensions/OpenTelemetryExtensions.cs`

Métricas:
- ASP.NET Core instrumentation
- HTTP Client instrumentation
- Runtime instrumentation (.NET CLR)
- Custom meters (TodoApp.Api)

Tracing:
- ASP.NET Core (com filtro para health checks)
- HTTP Client
- Entity Framework Core

#### 5. ApiMetrics

Localização: `src/TodoApp.WebApi/Services/ApiMetrics.cs`

Métricas de negócio:
- `todoapp.todos.created` - Counter de todos criados
- `todoapp.todos.completed` - Counter de todos completados
- `todoapp.users.registered` - Counter de usuários registrados
- `todoapp.request.duration` - Histogram de duração de requests

### Pipeline Order no Program.cs

```csharp
app.UseCorrelationId();           // 1. Captura correlation ID
app.UseHealthChecksConfiguration(); // 2. Health checks (antes de auth)
app.UseOpenTelemetryConfiguration(); // 3. Metrics endpoint
app.UseSerilogRequestLoggingWithCorrelation(); // 4. Request logging
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
```
