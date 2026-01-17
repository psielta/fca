using System.ComponentModel.DataAnnotations;
using MediatR;

namespace TodoApp.Application.Features.TodoLists.Commands.UpdateTodoList;

/// <summary>
/// Comando para atualizar uma lista de tarefas existente
/// </summary>
/// <param name="Id">Identificador único da lista a ser atualizada</param>
/// <param name="Title">Novo título da lista (obrigatório, máximo 200 caracteres)</param>
/// <param name="Description">Nova descrição da lista (opcional, máximo 1000 caracteres)</param>
public record UpdateTodoListCommand(
    [Required]
    Guid Id,

    [Required]
    [MaxLength(200)]
    string Title,

    [MaxLength(1000)]
    string? Description) : IRequest;
