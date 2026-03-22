import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { PageHeader } from "../components/PageHeader";
import { getAccounts, transferBetweenAccounts } from "../services/accountsApi";
import { useToast } from "../hooks/useToast";

export function SettingsPage() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();
  const [fromAccountId, setFromAccountId] = useState("");
  const [toAccountId, setToAccountId] = useState("");
  const [amount, setAmount] = useState("0");
  const [note, setNote] = useState("");
  const [isTransferAttempted, setIsTransferAttempted] = useState(false);

  const accountsQuery = useQuery({
    queryKey: ["accounts"],
    queryFn: getAccounts,
  });

  const transferMutation = useMutation({
    mutationFn: transferBetweenAccounts,
    onSuccess: () => {
      setIsTransferAttempted(false);
      setAmount("0");
      setNote("");
      queryClient.invalidateQueries({ queryKey: ["accounts"] });
      queryClient.invalidateQueries({ queryKey: ["transactions"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Transfer Successful",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Transfer Failed",
        message: "Check balances and selected accounts.",
      });
    },
  });

  const validationError = !fromAccountId
    ? "Select source account."
    : !toAccountId
      ? "Select destination account."
      : fromAccountId === toAccountId
        ? "Source and destination must be different."
        : Number(amount) <= 0
          ? "Amount must be greater than zero."
          : null;

  function handleTransfer() {
    setIsTransferAttempted(true);
    if (validationError) {
      return;
    }

    transferMutation.mutate({
      fromAccountId,
      toAccountId,
      amount: Number(amount),
      note: note || undefined,
    });
  }

  return (
    <>
      <PageHeader title="Settings" subtitle="Utilities and account operations." />

      <article className="card" style={{ marginBottom: 14 }}>
        <h3>Transfer Between Accounts</h3>
        <div style={{ display: "grid", gap: 10, gridTemplateColumns: "repeat(auto-fit, minmax(170px, 1fr))" }}>
          <select className="search-input" value={fromAccountId} onChange={(event) => setFromAccountId(event.target.value)}>
            <option value="">From Account</option>
            {(accountsQuery.data ?? []).map((account) => (
              <option key={account.id} value={account.id}>
                {account.name}
              </option>
            ))}
          </select>
          <select className="search-input" value={toAccountId} onChange={(event) => setToAccountId(event.target.value)}>
            <option value="">To Account</option>
            {(accountsQuery.data ?? []).map((account) => (
              <option key={account.id} value={account.id}>
                {account.name}
              </option>
            ))}
          </select>
          <input
            className="search-input"
            type="number"
            min="0"
            step="0.01"
            value={amount}
            onChange={(event) => setAmount(event.target.value)}
            placeholder="Amount"
          />
          <input className="search-input" value={note} onChange={(event) => setNote(event.target.value)} placeholder="Note" />
          <button
            type="button"
            className="primary-btn"
            disabled={transferMutation.isPending}
            onClick={handleTransfer}
          >
            {transferMutation.isPending ? "Transferring..." : "Transfer"}
          </button>
        </div>
        {isTransferAttempted && validationError ? <p className="validation-error">{validationError}</p> : null}
      </article>

      <article className="card">
        <h3>Auth Recovery</h3>
        <p className="page-subtitle">
          <Link to="/forgot-password">Forgot Password</Link> • <Link to="/reset-password">Reset Password</Link>
        </p>
      </article>
    </>
  );
}
