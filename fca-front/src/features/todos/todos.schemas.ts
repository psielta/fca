import { z } from 'zod';
import { TodoPriority } from '../../services/api/generated';

// Schema for creating a TodoList
export const createTodoListSchema = z.object({
  title: z
    .string()
    .min(1, 'Titulo e obrigatorio')
    .max(200, 'Titulo deve ter no maximo 200 caracteres'),
  description: z
    .string()
    .max(1000, 'Descricao deve ter no maximo 1000 caracteres')
    .optional()
    .or(z.literal('')),
});

// Schema for updating a TodoList
export const updateTodoListSchema = z.object({
  title: z
    .string()
    .min(1, 'Titulo e obrigatorio')
    .max(200, 'Titulo deve ter no maximo 200 caracteres'),
  description: z
    .string()
    .max(1000, 'Descricao deve ter no maximo 1000 caracteres')
    .optional()
    .or(z.literal('')),
});

// Schema for creating a TodoItem
export const createTodoItemSchema = z.object({
  title: z
    .string()
    .min(1, 'Titulo e obrigatorio')
    .max(200, 'Titulo deve ter no maximo 200 caracteres'),
  description: z
    .string()
    .max(1000, 'Descricao deve ter no maximo 1000 caracteres')
    .optional()
    .or(z.literal('')),
  dueDate: z.date().optional().nullable(),
  priority: z.nativeEnum(TodoPriority),
});

// Schema for updating a TodoItem
export const updateTodoItemSchema = z.object({
  title: z
    .string()
    .min(1, 'Titulo e obrigatorio')
    .max(200, 'Titulo deve ter no maximo 200 caracteres'),
  description: z
    .string()
    .max(1000, 'Descricao deve ter no maximo 1000 caracteres')
    .optional()
    .or(z.literal('')),
  dueDate: z.date().optional().nullable(),
  priority: z.nativeEnum(TodoPriority),
});

// Inferred types from schemas
export type CreateTodoListFormData = z.infer<typeof createTodoListSchema>;
export type UpdateTodoListFormData = z.infer<typeof updateTodoListSchema>;
export type CreateTodoItemFormData = z.infer<typeof createTodoItemSchema>;
export type UpdateTodoItemFormData = z.infer<typeof updateTodoItemSchema>;
