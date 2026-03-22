import type { Category } from "../types/models";
import { apiClient } from "./apiClient";

export type UpsertCategoryRequest = {
  name: string;
  type: "Income" | "Expense";
  color?: string;
  icon?: string;
  isArchived?: boolean;
};

export async function getCategories() {
  const response = await apiClient.get<Category[]>("/categories");
  return response.data;
}

export async function createCategory(payload: UpsertCategoryRequest) {
  const response = await apiClient.post<Category>("/categories", payload);
  return response.data;
}

export async function updateCategory(id: string, payload: UpsertCategoryRequest) {
  const response = await apiClient.put<Category>(`/categories/${id}`, payload);
  return response.data;
}

export async function deleteCategory(id: string) {
  await apiClient.delete(`/categories/${id}`);
}
