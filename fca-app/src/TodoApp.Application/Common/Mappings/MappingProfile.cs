using AutoMapper;
using TodoApp.Application.Features.TodoItems.Queries.GetTodoItems;
using TodoApp.Application.Features.TodoItems.Queries.GetTodoItemById;
using TodoApp.Application.Features.TodoLists.Queries.GetTodoLists;
using TodoApp.Application.Features.TodoLists.Queries.GetTodoListById;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Common.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<TodoList, TodoListDto>();
        CreateMap<TodoList, TodoListDetailDto>();
        CreateMap<TodoItem, TodoItemDto>();
        CreateMap<TodoItem, TodoItemDetailDto>();
    }
}
