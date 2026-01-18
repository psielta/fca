using System.Text.RegularExpressions;
using TodoApp.Domain.Exceptions;

namespace TodoApp.Domain.Entities;

public class Tenant
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Tenant() { }

    public static Tenant Create(string name, string? slug = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Nome do tenant é obrigatório");

        var finalSlug = slug ?? GenerateSlug(name);

        if (!IsValidSlug(finalSlug))
            throw new DomainException("Slug inválido. Use apenas letras minúsculas, números e hífens");

        return new Tenant
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Slug = finalSlug.ToLowerInvariant(),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void Activate()
    {
        IsActive = true;
    }

    private static string GenerateSlug(string name)
    {
        var slug = name.ToLowerInvariant()
            .Replace(" ", "-")
            .Replace("_", "-");

        // Remove caracteres especiais mantendo apenas letras, números e hífens
        slug = Regex.Replace(slug, @"[^a-z0-9\-]", "");

        // Remove hífens duplicados
        slug = Regex.Replace(slug, @"-+", "-");

        // Remove hífens no início e fim
        slug = slug.Trim('-');

        return slug;
    }

    private static bool IsValidSlug(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return false;

        return Regex.IsMatch(slug, @"^[a-z0-9]+(?:-[a-z0-9]+)*$");
    }
}
