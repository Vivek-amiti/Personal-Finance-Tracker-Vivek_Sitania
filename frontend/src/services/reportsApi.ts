import { apiClient } from "./apiClient";
import type {
  AccountBalanceTrendItem,
  CategorySpendItem,
  IncomeExpenseTrendItem,
  NetWorthPoint,
  SavingsProgressItem,
  TrendsReport,
  TransactionKind,
} from "../types/models";

type ReportQuery = {
  fromDate?: string;
  toDate?: string;
  type?: TransactionKind;
  accountId?: string;
  categoryId?: string;
};

export async function getCategorySpendReport(query: ReportQuery) {
  const response = await apiClient.get<CategorySpendItem[]>("/reports/category-spend", {
    params: query,
  });
  return response.data;
}

export async function getIncomeVsExpenseReport(query: Pick<ReportQuery, "fromDate" | "toDate" | "type">) {
  const response = await apiClient.get<IncomeExpenseTrendItem[]>("/reports/income-vs-expense", {
    params: query,
  });
  return response.data;
}

export async function getSavingsProgressReport() {
  const response = await apiClient.get<SavingsProgressItem[]>("/reports/savings-progress");
  return response.data;
}

export async function getAccountBalanceTrendReport() {
  const response = await apiClient.get<AccountBalanceTrendItem[]>("/reports/account-balance-trend");
  return response.data;
}

export async function getTrendsReport(query: ReportQuery) {
  const response = await apiClient.get<TrendsReport>("/reports/trends", {
    params: query,
  });
  return response.data;
}

export async function getNetWorthReport(query: Pick<ReportQuery, "fromDate" | "toDate">) {
  const response = await apiClient.get<NetWorthPoint[]>("/reports/net-worth", {
    params: query,
  });
  return response.data;
}

export async function downloadTransactionsCsv(query: ReportQuery) {
  const response = await apiClient.get<Blob>("/reports/export-csv", {
    params: query,
    responseType: "blob",
  });
  return response.data;
}
