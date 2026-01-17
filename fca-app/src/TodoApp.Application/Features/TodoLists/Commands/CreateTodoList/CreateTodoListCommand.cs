using System.ComponentModel.DataAnnotations;
using MediatR;

namespace TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;

/// <summary>
/// Comando para criar uma nova lista de tarefas
/// </summary>
/// <param name="Title">Título da lista (obrigatório, máximo 200 caracteres)</param>
/// <param name="Description">Descrição da lista (opcional, máximo 1000 caracteres)</param>
public record CreateTodoListCommand(
    [property: Required]
    [property: MaxLength(200)]
    string Title,

    [property: MaxLength(1000)]
    string? Description) : IRequest<Guid>;
