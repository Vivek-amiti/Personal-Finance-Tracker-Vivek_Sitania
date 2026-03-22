import { apiClient } from "./apiClient";
import type { Account, AccountType } from "../types/models";

export type CreateAccountRequest = {
  name: string;
  type: AccountType;
  openingBalance: number;
  institutionName?: string;
};

export type TransferRequest = {
  fromAccountId: string;
  toAccountId: string;
  amount: number;
  date?: string;
  note?: string;
};

export async function getAccounts() {
  const response = await apiClient.get<Account[]>("/accounts");
  return response.data;
}

export async function createAccount(payload: CreateAccountRequest) {
  const response = await apiClient.post<Account>("/accounts", payload);
  return response.data;
}

export async function transferBetweenAccounts(payload: TransferRequest) {
  const response = await apiClient.post<{ message: string; transactionId: string }>("/accounts/transfer", payload);
  return response.data;
}
