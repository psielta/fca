using MediatR;

namespace TodoApp.Application.Features.ClientEvents.Queries.GetClientEventTypes;

public class GetClientEventTypesQueryHandler : IRequestHandler<GetClientEventTypesQuery, ClientEventTypesDto>
{
    public Task<ClientEventTypesDto> Handle(GetClientEventTypesQuery request, CancellationToken ct)
    {
        var dto = new ClientEventTypesDto
        {
            EventTypes =
            [
                new EventTypeDescriptionDto(
                    "TodoListCreated",
                    "Cria uma nova lista de tarefas",
                    "todoList",
                    "ID da nova lista (gerado pelo cliente)"),
                new EventTypeDescriptionDto(
                    "TodoListUpdated",
                    "Atualiza título/descrição de uma lista existente",
                    "todoList",
                    "ID da lista a ser atualizada"),
                new EventTypeDescriptionDto(
                    "TodoListDeleted",
                    "Remove uma lista (soft-delete)",
                    "todoList",
                    "ID da lista a ser removida"),
                new EventTypeDescriptionDto(
                    "TodoItemCreated",
                    "Cria um novo item de tarefa",
                    "todoItem",
                    "ID do novo item (gerado pelo cliente)"),
                new EventTypeDescriptionDto(
                    "TodoItemUpdated",
                    "Atualiza um item existente",
                    "todoItem",
                    "ID do item a ser atualizado"),
                new EventTypeDescriptionDto(
                    "TodoItemCompleted",
                    "Marca item como completo ou incompleto",
                    "todoItem",
                    "ID do item"),
                new EventTypeDescriptionDto(
                    "TodoItemDeleted",
                    "Remove um item (soft-delete)",
                    "todoItem",
                    "ID do item a ser removido")
            ],
            Priorities = ["Low", "Medium", "High", "Critical"],
            TopicPattern = "todo-client-events.{tenantId}"
        };

        return Task.FromResult(dto);
    }
}
