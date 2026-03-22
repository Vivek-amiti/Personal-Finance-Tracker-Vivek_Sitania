import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "../components/PageHeader";
import {
  createRecurringTransaction,
  deleteRecurringTransaction,
  getRecurringTransactions,
  setRecurringPaused,
} from "../services/recurringApi";
import { getAccounts } from "../services/accountsApi";
import { getCategories } from "../services/categoriesApi";
import { useToast } from "../hooks/useToast";
import type { RecurringFrequency, TransactionKind } from "../types/models";
import { formatCurrency } from "../utils/currency";

export function RecurringPage() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();
  const [title, setTitle] = useState("");
  const [type, setType] = useState<TransactionKind>("Expense");
  const [amount, setAmount] = useState("0");
  const [frequency, setFrequency] = useState<RecurringFrequency>("Monthly");
  const [accountId, setAccountId] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [startDate, setStartDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [isCreateAttempted, setIsCreateAttempted] = useState(false);

  const recurringQuery = useQuery({
    queryKey: ["recurring"],
    queryFn: getRecurringTransactions,
  });

  const accountsQuery = useQuery({
    queryKey: ["accounts"],
    queryFn: getAccounts,
  });

  const categoriesQuery = useQuery({
    queryKey: ["categories"],
    queryFn: getCategories,
  });

  const createMutation = useMutation({
    mutationFn: createRecurringTransaction,
    onSuccess: () => {
      setIsCreateAttempted(false);
      setTitle("");
      setAmount("0");
      queryClient.invalidateQueries({ queryKey: ["recurring"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Recurring Item Created",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Create Failed",
      });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: deleteRecurringTransaction,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["recurring"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Recurring Item Deleted",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Delete Failed",
      });
    },
  });

  const pauseMutation = useMutation({
    mutationFn: ({ id, isPaused }: { id: string; isPaused: boolean }) => setRecurringPaused(id, isPaused),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["recurring"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Recurring Item Updated",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Update Failed",
      });
    },
  });

  const filteredCategories = (categoriesQuery.data ?? []).filter((category) =>
    type === "Income" ? category.type === "Income" : category.type === "Expense",
  );
  const validationError = !title.trim()
    ? "Title is required."
    : Number(amount) <= 0
      ? "Amount must be greater than zero."
      : !accountId
        ? "Select an account for auto-generation."
        : null;

  function handleCreateRecurring() {
    setIsCreateAttempted(true);
    if (validationError) {
      return;
    }

    createMutation.mutate({
      title,
      type,
      amount: Number(amount),
      accountId: accountId || undefined,
      categoryId: categoryId || undefined,
      frequency,
      startDate,
      nextRunDate: startDate,
      autoCreateTransaction: true,
      isPaused: false,
    });
  }

  return (
    <>
      <PageHeader title="Recurring Transactions" subtitle="Manage subscriptions, bills, and auto-generated entries." />

      <article className="card" style={{ marginBottom: 14 }}>
        <div style={{ display: "grid", gap: 10, gridTemplateColumns: "repeat(auto-fit, minmax(150px, 1fr))" }}>
          <input className="search-input" value={title} onChange={(event) => setTitle(event.target.value)} placeholder="Title" />
          <select className="search-input" value={type} onChange={(event) => setType(event.target.value as TransactionKind)}>
            <option value="Expense">Expense</option>
            <option value="Income">Income</option>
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
          <select
            className="search-input"
            value={frequency}
            onChange={(event) => setFrequency(event.target.value as RecurringFrequency)}
          >
            <option value="Daily">Daily</option>
            <option value="Weekly">Weekly</option>
            <option value="Monthly">Monthly</option>
            <option value="Yearly">Yearly</option>
          </select>
          <input
            className="search-input"
            type="date"
            value={startDate}
            onChange={(event) => setStartDate(event.target.value)}
          />
          <select className="search-input" value={accountId} onChange={(event) => setAccountId(event.target.value)}>
            <option value="">Select Account</option>
            {(accountsQuery.data ?? []).map((account) => (
              <option key={account.id} value={account.id}>
                {account.name}
              </option>
            ))}
          </select>
          <select className="search-input" value={categoryId} onChange={(event) => setCategoryId(event.target.value)}>
            <option value="">Select Category</option>
            {filteredCategories.map((category) => (
              <option key={category.id} value={category.id}>
                {category.name}
              </option>
            ))}
          </select>
          <button
            type="button"
            className="primary-btn"
            disabled={createMutation.isPending}
            onClick={handleCreateRecurring}
          >
            {createMutation.isPending ? "Saving..." : "Create Recurring Item"}
          </button>
        </div>
        {isCreateAttempted && validationError ? <p className="validation-error">{validationError}</p> : null}
      </article>

      <div className="card table-wrap">
        <table className="table">
          <thead>
            <tr>
              <th>Title</th>
              <th>Amount</th>
              <th>Frequency</th>
              <th>Next Run</th>
              <th>Status</th>
              <th>Action</th>
            </tr>
          </thead>
          <tbody>
            {(recurringQuery.data ?? []).map((item) => (
              <tr key={item.id}>
                <td>{item.title}</td>
                <td>{formatCurrency(item.amount)}</td>
                <td>{item.frequency}</td>
                <td>{item.nextRunDate}</td>
                <td>{item.isPaused ? "Paused" : "Active"}</td>
                <td>
                  <button
                    type="button"
                    className="primary-btn"
                    style={{ padding: "6px 10px", backgroundColor: item.isPaused ? "#1c5a9e" : "#915e14", marginRight: 6 }}
                    disabled={pauseMutation.isPending}
                    onClick={() => {
                      pauseMutation.mutate({ id: item.id, isPaused: !item.isPaused });
                    }}
                  >
                    {item.isPaused ? "Resume" : "Pause"}
                  </button>
                  <button
                    type="button"
                    className="primary-btn"
                    style={{ padding: "6px 10px", backgroundColor: "#8b2d25" }}
                    onClick={() => {
                      deleteMutation.mutate(item.id);
                    }}
                  >
                    Delete
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}
