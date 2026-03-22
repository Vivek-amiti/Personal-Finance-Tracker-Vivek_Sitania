import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "../components/PageHeader";
import { createAccount, getAccounts } from "../services/accountsApi";
import { useToast } from "../hooks/useToast";
import type { AccountType } from "../types/models";
import { formatCurrency } from "../utils/currency";

export function AccountsPage() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();
  const [name, setName] = useState("");
  const [type, setType] = useState<AccountType>("BankAccount");
  const [openingBalance, setOpeningBalance] = useState("0");
  const [institutionName, setInstitutionName] = useState("");
  const [isCreateAttempted, setIsCreateAttempted] = useState(false);

  const accountsQuery = useQuery({
    queryKey: ["accounts"],
    queryFn: getAccounts,
  });

  const createMutation = useMutation({
    mutationFn: createAccount,
    onSuccess: () => {
      setIsCreateAttempted(false);
      setName("");
      setOpeningBalance("0");
      setInstitutionName("");
      queryClient.invalidateQueries({ queryKey: ["accounts"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Account Created",
        message: "New account added successfully.",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Create Failed",
        message: "Could not create account.",
      });
    },
  });

  const validationError = !name.trim()
    ? "Account name is required."
    : Number(openingBalance) < 0
      ? "Opening balance cannot be negative."
      : null;

  function handleCreateAccount() {
    setIsCreateAttempted(true);
    if (validationError) {
      return;
    }

    createMutation.mutate({
      name,
      type,
      openingBalance: Number(openingBalance),
      institutionName,
    });
  }

  return (
    <>
      <PageHeader title="Accounts" subtitle="Track balances across bank, card, cash wallet, and savings." />
      <article className="card" style={{ marginBottom: 14 }}>
        <div style={{ display: "grid", gap: 10, gridTemplateColumns: "repeat(auto-fit, minmax(160px, 1fr))" }}>
          <input className="search-input" value={name} onChange={(event) => setName(event.target.value)} placeholder="Account Name" />
          <select className="search-input" value={type} onChange={(event) => setType(event.target.value as AccountType)}>
            <option value="BankAccount">Bank Account</option>
            <option value="CreditCard">Credit Card</option>
            <option value="CashWallet">Cash Wallet</option>
            <option value="SavingsAccount">Savings Account</option>
          </select>
          <input
            className="search-input"
            type="number"
            min="0"
            step="0.01"
            value={openingBalance}
            onChange={(event) => setOpeningBalance(event.target.value)}
            placeholder="Opening Balance"
          />
          <input
            className="search-input"
            value={institutionName}
            onChange={(event) => setInstitutionName(event.target.value)}
            placeholder="Institution"
          />
          <button
            type="button"
            className="primary-btn"
            onClick={handleCreateAccount}
            disabled={createMutation.isPending}
          >
            {createMutation.isPending ? "Creating..." : "Create Account"}
          </button>
        </div>
        {isCreateAttempted && validationError ? <p className="validation-error">{validationError}</p> : null}
      </article>

      {accountsQuery.isLoading ? <p className="page-subtitle">Loading accounts...</p> : null}
      {accountsQuery.isError ? <p className="status-danger">Failed to load accounts.</p> : null}

      <section className="stats-grid">
        {(accountsQuery.data ?? []).map((account) => (
          <article className="card" key={account.id}>
            <div className="stat-label">
              {account.name} ({account.type})
            </div>
            <h3 className={`stat-value ${account.currentBalance < 0 ? "status-danger" : "status-success"}`}>
              {formatCurrency(account.currentBalance)}
            </h3>
            {account.institutionName ? <p className="page-subtitle">{account.institutionName}</p> : null}
          </article>
        ))}
      </section>
    </>
  );
}
