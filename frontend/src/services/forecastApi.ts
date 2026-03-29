import { apiClient } from "./apiClient";
import type { ForecastDailyPoint, ForecastMonth } from "../types/models";

export async function getMonthForecast() {
  const response = await apiClient.get<ForecastMonth>("/forecast/month");
  return response.data;
}

export async function getDailyForecast() {
  const response = await apiClient.get<ForecastDailyPoint[]>("/forecast/daily");
  return response.data;
}
