using System.ComponentModel.DataAnnotations;
using MediatR;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;

/// <summary>
/// Comando para criar um novo item de tarefa
/// </summary>
/// <param name="TodoListId">ID da lista de tarefas onde o item será criado</param>
/// <param name="Title">Título do item (obrigatório, máximo 200 caracteres)</param>
/// <param name="Description">Descrição do item (opcional, máximo 1000 caracteres)</param>
/// <param name="DueDate">Data de vencimento (opcional, deve ser futura)</param>
/// <param name="Priority">Prioridade do item (Low=0, Medium=1, High=2, Critical=3)</param>
public record CreateTodoItemCommand(
    [property: Required]
    Guid TodoListId,

    [property: Required]
    [property: MaxLength(200)]
    string Title,

    [property: MaxLength(1000)]
    string? Description,

    DateTime? DueDate,

    TodoPriority Priority) : IRequest<Guid>;
