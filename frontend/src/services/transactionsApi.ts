import { apiClient } from "./apiClient";
import type { TransactionKind, TransactionListResponse, FinanceTransaction } from "../types/models";

export type GetTransactionsQuery = {
  page?: number;
  pageSize?: number;
  fromDate?: string;
  toDate?: string;
  categoryId?: string;
  accountId?: string;
  type?: TransactionKind;
  minAmount?: number;
  maxAmount?: number;
  search?: string;
};

export type CreateTransactionRequest = {
  type: TransactionKind;
  amount: number;
  date: string;
  accountId: string;
  destinationAccountId?: string;
  categoryId?: string;
  merchant?: string;
  note?: string;
  paymentMethod?: string;
  tags?: string[];
};

export async function getTransactions(query: GetTransactionsQuery = {}) {
  const response = await apiClient.get<TransactionListResponse>("/transactions", {
    params: {
      page: query.page ?? 1,
      pageSize: query.pageSize ?? 30,
      fromDate: query.fromDate,
      toDate: query.toDate,
      categoryId: query.categoryId,
      accountId: query.accountId,
      type: query.type,
      minAmount: query.minAmount,
      maxAmount: query.maxAmount,
      search: query.search,
    },
  });
  return response.data;
}

export async function createTransaction(payload: CreateTransactionRequest) {
  const response = await apiClient.post<FinanceTransaction>("/transactions", payload);
  return response.data;
}

export async function updateTransaction(id: string, payload: CreateTransactionRequest) {
  const response = await apiClient.put<FinanceTransaction>(`/transactions/${id}`, payload);
  return response.data;
}

export async function deleteTransaction(id: string) {
  await apiClient.delete(`/transactions/${id}`);
}
