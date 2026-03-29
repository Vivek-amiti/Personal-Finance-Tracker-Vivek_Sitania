import { apiClient } from "./apiClient";
import type { Account, AccountMember, AccountMemberRole, AccountType } from "../types/models";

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

export type InviteAccountMemberRequest = {
  email: string;
  role: AccountMemberRole;
};

export async function getAccountMembers(accountId: string) {
  const response = await apiClient.get<AccountMember[]>(`/accounts/${accountId}/members`);
  return response.data;
}

export async function inviteAccountMember(accountId: string, payload: InviteAccountMemberRequest) {
  const response = await apiClient.post<AccountMember>(`/accounts/${accountId}/invite`, payload);
  return response.data;
}

export async function updateAccountMemberRole(accountId: string, userId: string, role: AccountMemberRole) {
  const response = await apiClient.put<AccountMember>(`/accounts/${accountId}/members/${userId}`, { role });
  return response.data;
}
