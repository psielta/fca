using Microsoft.EntityFrameworkCore;

namespace TodoApp.Application.Common.Models;

/// <summary>
/// Lista paginada genérica para resultados de consulta
/// </summary>
/// <typeparam name="T">Tipo dos itens na lista</typeparam>
public class PaginatedList<T>
{
    /// <summary>
    /// Itens da página atual
    /// </summary>
    public IReadOnlyCollection<T> Items { get; }

    /// <summary>
    /// Número da página atual (inicia em 1)
    /// </summary>
    public int PageNumber { get; }

    /// <summary>
    /// Total de páginas disponíveis
    /// </summary>
    public int TotalPages { get; }

    /// <summary>
    /// Total de itens em todas as páginas
    /// </summary>
    public int TotalCount { get; }

    /// <summary>
    /// Inicializa uma nova instância de PaginatedList
    /// </summary>
    public PaginatedList(IReadOnlyCollection<T> items, int count, int pageNumber, int pageSize)
    {
        PageNumber = pageNumber;
        TotalPages = (int)Math.Ceiling(count / (double)pageSize);
        TotalCount = count;
        Items = items;
    }

    /// <summary>
    /// Indica se existe uma página anterior
    /// </summary>
    public bool HasPreviousPage => PageNumber > 1;

    /// <summary>
    /// Indica se existe uma próxima página
    /// </summary>
    public bool HasNextPage => PageNumber < TotalPages;

    /// <summary>
    /// Cria uma lista paginada a partir de uma query
    /// </summary>
    public static async Task<PaginatedList<T>> CreateAsync(
        IQueryable<T> source,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var count = await source.CountAsync(cancellationToken);
        var items = await source
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedList<T>(items, count, pageNumber, pageSize);
    }
}
