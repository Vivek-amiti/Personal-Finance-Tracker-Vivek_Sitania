import { apiClient } from "./apiClient";
import type { Budget } from "../types/models";

export type BudgetUpsertRequest = {
  categoryId: string;
  month: number;
  year: number;
  amount: number;
  alertThresholdPercent: number;
};

export async function getBudgets(month?: number, year?: number) {
  const response = await apiClient.get<Budget[]>("/budgets", {
    params: { month, year },
  });
  return response.data;
}

export async function createBudget(payload: BudgetUpsertRequest) {
  const response = await apiClient.post<Budget>("/budgets", payload);
  return response.data;
}

export async function updateBudget(id: string, payload: BudgetUpsertRequest) {
  const response = await apiClient.put<Budget>(`/budgets/${id}`, payload);
  return response.data;
}

export async function deleteBudget(id: string) {
  await apiClient.delete(`/budgets/${id}`);
}

export type DuplicateBudgetResponse = {
  sourceBudgetCount: number;
  createdCount: number;
  skippedCount: number;
};

export async function duplicateLastMonthBudgets(month: number, year: number) {
  const response = await apiClient.post<DuplicateBudgetResponse>("/budgets/duplicate-last-month", undefined, {
    params: { month, year },
  });
  return response.data;
}
