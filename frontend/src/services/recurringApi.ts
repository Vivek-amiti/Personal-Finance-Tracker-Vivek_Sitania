import { apiClient } from "./apiClient";
import type { RecurringFrequency, RecurringTransaction, TransactionKind } from "../types/models";

export type RecurringUpsertRequest = {
  title: string;
  type: TransactionKind;
  amount: number;
  categoryId?: string;
  accountId?: string;
  frequency: RecurringFrequency;
  startDate: string;
  endDate?: string;
  nextRunDate?: string;
  autoCreateTransaction: boolean;
  isPaused: boolean;
};

export async function getRecurringTransactions() {
  const response = await apiClient.get<RecurringTransaction[]>("/recurring");
  return response.data;
}

export async function createRecurringTransaction(payload: RecurringUpsertRequest) {
  const response = await apiClient.post<RecurringTransaction>("/recurring", payload);
  return response.data;
}

export async function updateRecurringTransaction(id: string, payload: RecurringUpsertRequest) {
  const response = await apiClient.put<RecurringTransaction>(`/recurring/${id}`, payload);
  return response.data;
}

export async function deleteRecurringTransaction(id: string) {
  await apiClient.delete(`/recurring/${id}`);
}

export async function setRecurringPaused(id: string, isPaused: boolean) {
  const response = await apiClient.post<RecurringTransaction>(`/recurring/${id}/pause`, { isPaused });
  return response.data;
}
