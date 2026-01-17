using System.ComponentModel.DataAnnotations;
using MediatR;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.TodoItems.Commands.UpdateTodoItem;

/// <summary>
/// Comando para atualizar um item de tarefa existente
/// </summary>
/// <param name="Id">Identificador único do item a ser atualizado</param>
/// <param name="Title">Novo título do item (obrigatório, máximo 200 caracteres)</param>
/// <param name="Description">Nova descrição do item (opcional, máximo 1000 caracteres)</param>
/// <param name="DueDate">Nova data de vencimento (opcional)</param>
/// <param name="Priority">Nova prioridade do item (Low=0, Medium=1, High=2, Critical=3)</param>
public record UpdateTodoItemCommand(
    [property: Required]
    Guid Id,

    [property: Required]
    [property: MaxLength(200)]
    string Title,

    [property: MaxLength(1000)]
    string? Description,

    DateTime? DueDate,

    TodoPriority Priority) : IRequest;
