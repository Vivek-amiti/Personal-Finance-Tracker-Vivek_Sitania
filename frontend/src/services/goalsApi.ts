import { apiClient } from "./apiClient";
import type { Goal, GoalStatus } from "../types/models";

export type GoalUpsertRequest = {
  name: string;
  targetAmount: number;
  currentAmount: number;
  targetDate?: string;
  linkedAccountId?: string;
  icon?: string;
  color?: string;
  status?: GoalStatus;
};

export type GoalChangeRequest = {
  amount: number;
  accountId?: string;
  date?: string;
  note?: string;
};

export async function getGoals() {
  const response = await apiClient.get<Goal[]>("/goals");
  return response.data;
}

export async function createGoal(payload: GoalUpsertRequest) {
  const response = await apiClient.post<Goal>("/goals", payload);
  return response.data;
}

export async function updateGoal(id: string, payload: GoalUpsertRequest) {
  const response = await apiClient.put<Goal>(`/goals/${id}`, payload);
  return response.data;
}

export async function contributeToGoal(id: string, payload: GoalChangeRequest) {
  const response = await apiClient.post<Goal>(`/goals/${id}/contribute`, payload);
  return response.data;
}

export async function withdrawFromGoal(id: string, payload: GoalChangeRequest) {
  const response = await apiClient.post<Goal>(`/goals/${id}/withdraw`, payload);
  return response.data;
}
