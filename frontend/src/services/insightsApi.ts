import { apiClient } from "./apiClient";
import type { HealthScore, InsightItem } from "../types/models";

export async function getHealthScore() {
  const response = await apiClient.get<HealthScore>("/insights/health-score");
  return response.data;
}

export async function getInsights() {
  const response = await apiClient.get<InsightItem[]>("/insights");
  return response.data;
}
