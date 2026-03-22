import type { DashboardSummary } from "../types/models";
import { apiClient } from "./apiClient";

export async function getDashboardSummary() {
  const response = await apiClient.get<DashboardSummary>("/dashboard/summary");
  return response.data;
}
