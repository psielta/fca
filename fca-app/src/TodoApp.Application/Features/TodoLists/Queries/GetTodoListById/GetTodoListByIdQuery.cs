using MediatR;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.TodoLists.Queries.GetTodoListById;

/// <summary>
/// Query para obter uma lista de tarefas pelo ID
/// </summary>
/// <param name="Id">Identificador único da lista</param>
public record GetTodoListByIdQuery(Guid Id) : IRequest<TodoListDetailDto>;

/// <summary>
/// DTO detalhado de lista de tarefas
/// </summary>
/// <param name="Id">Identificador único da lista</param>
/// <param name="Title">Título da lista</param>
/// <param name="Description">Descrição da lista (opcional)</param>
/// <param name="Items">Itens da lista de tarefas</param>
/// <param name="CreatedAt">Data de criação da lista</param>
public record TodoListDetailDto(
    Guid Id,
    string Title,
    string? Description,
    IReadOnlyCollection<TodoListItemDto> Items,
    DateTime CreatedAt);

/// <summary>
/// DTO de item de tarefa para exibição na lista
/// </summary>
/// <param name="Id">Identificador único do item</param>
/// <param name="Title">Título do item</param>
/// <param name="IsCompleted">Indica se o item está concluído</param>
/// <param name="DueDate">Data de vencimento (opcional)</param>
/// <param name="Priority">Prioridade do item</param>
public record TodoListItemDto(
    Guid Id,
    string Title,
    bool IsCompleted,
    DateTime? DueDate,
    TodoPriority Priority);
