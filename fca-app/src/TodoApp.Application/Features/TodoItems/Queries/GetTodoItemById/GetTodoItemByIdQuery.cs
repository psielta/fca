using MediatR;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.TodoItems.Queries.GetTodoItemById;

/// <summary>
/// Query para obter um item de tarefa pelo ID
/// </summary>
/// <param name="Id">Identificador único do item</param>
public record GetTodoItemByIdQuery(Guid Id) : IRequest<TodoItemDetailDto>;

/// <summary>
/// DTO detalhado de item de tarefa
/// </summary>
/// <param name="Id">Identificador único do item</param>
/// <param name="Title">Título do item</param>
/// <param name="Description">Descrição do item (opcional)</param>
/// <param name="IsCompleted">Indica se o item está concluído</param>
/// <param name="DueDate">Data de vencimento (opcional)</param>
/// <param name="Priority">Prioridade do item</param>
/// <param name="CompletedAt">Data de conclusão (se concluído)</param>
/// <param name="TodoListId">ID da lista de tarefas</param>
/// <param name="TodoListTitle">Título da lista de tarefas</param>
/// <param name="CreatedAt">Data de criação do item</param>
public record TodoItemDetailDto(
    Guid Id,
    string Title,
    string? Description,
    bool IsCompleted,
    DateTime? DueDate,
    TodoPriority Priority,
    DateTime? CompletedAt,
    Guid TodoListId,
    string TodoListTitle,
    DateTime CreatedAt);
