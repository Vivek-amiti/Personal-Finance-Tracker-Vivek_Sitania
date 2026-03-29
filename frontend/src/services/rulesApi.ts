import { apiClient } from "./apiClient";
import type { Rule, RuleAction, RuleCondition } from "../types/models";

export type RuleUpsertRequest = {
  name: string;
  condition: RuleCondition;
  action: RuleAction;
  isActive: boolean;
  priority: number;
};

export async function getRules() {
  const response = await apiClient.get<Rule[]>("/rules");
  return response.data;
}

export async function createRule(payload: RuleUpsertRequest) {
  const response = await apiClient.post<Rule>("/rules", payload);
  return response.data;
}

export async function updateRule(id: string, payload: RuleUpsertRequest) {
  const response = await apiClient.put<Rule>(`/rules/${id}`, payload);
  return response.data;
}

export async function deleteRule(id: string) {
  await apiClient.delete(`/rules/${id}`);
}
