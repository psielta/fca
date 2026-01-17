using MediatR;
using TodoApp.Application.Common.Models;

namespace TodoApp.Application.Features.TodoLists.Queries.GetTodoLists;

/// <summary>
/// Query para obter listas de tarefas paginadas
/// </summary>
/// <param name="Page">Número da página (inicia em 1)</param>
/// <param name="PageSize">Quantidade de itens por página</param>
public record GetTodoListsQuery(
    int Page = 1,
    int PageSize = 20) : IRequest<PaginatedList<TodoListDto>>;

/// <summary>
/// DTO de lista de tarefas para listagem
/// </summary>
/// <param name="Id">Identificador único da lista</param>
/// <param name="Title">Título da lista</param>
/// <param name="Description">Descrição da lista (opcional)</param>
/// <param name="ItemCount">Quantidade total de itens na lista</param>
/// <param name="CompletedItemCount">Quantidade de itens concluídos</param>
/// <param name="CreatedAt">Data de criação da lista</param>
public record TodoListDto(
    Guid Id,
    string Title,
    string? Description,
    int ItemCount,
    int CompletedItemCount,
    DateTime CreatedAt);
