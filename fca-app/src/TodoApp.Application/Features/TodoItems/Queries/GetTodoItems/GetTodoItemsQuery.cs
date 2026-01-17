using MediatR;
using TodoApp.Application.Common.Models;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.TodoItems.Queries.GetTodoItems;

/// <summary>
/// Query para obter itens de tarefa paginados com filtros
/// </summary>
/// <param name="TodoListId">ID da lista de tarefas</param>
/// <param name="IsCompleted">Filtrar por status de conclusão</param>
/// <param name="Priority">Filtrar por prioridade</param>
/// <param name="Page">Número da página</param>
/// <param name="PageSize">Quantidade de itens por página</param>
public record GetTodoItemsQuery(
    Guid TodoListId,
    bool? IsCompleted = null,
    TodoPriority? Priority = null,
    int Page = 1,
    int PageSize = 20) : IRequest<PaginatedList<TodoItemDto>>;

/// <summary>
/// DTO de item de tarefa para listagem
/// </summary>
/// <param name="Id">Identificador único do item</param>
/// <param name="Title">Título do item</param>
/// <param name="Description">Descrição do item (opcional)</param>
/// <param name="IsCompleted">Indica se o item está concluído</param>
/// <param name="DueDate">Data de vencimento (opcional)</param>
/// <param name="Priority">Prioridade do item</param>
/// <param name="CompletedAt">Data de conclusão (se concluído)</param>
/// <param name="CreatedAt">Data de criação do item</param>
public record TodoItemDto(
    Guid Id,
    string Title,
    string? Description,
    bool IsCompleted,
    DateTime? DueDate,
    TodoPriority Priority,
    DateTime? CompletedAt,
    DateTime CreatedAt);
