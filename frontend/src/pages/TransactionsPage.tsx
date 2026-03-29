import { useDeferredValue, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "../components/PageHeader";
import { TransactionTable } from "../features/transactions/TransactionTable";
import { createTransaction, deleteTransaction, getTransactions, updateTransaction } from "../services/transactionsApi";
import { getAccounts } from "../services/accountsApi";
import { getCategories } from "../services/categoriesApi";
import { useToast } from "../hooks/useToast";
import type { FinanceTransaction, TransactionKind } from "../types/models";

export function TransactionsPage() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();

  // Create / edit form state
  const [type, setType] = useState<TransactionKind>("Expense");
  const [amount, setAmount] = useState("0");
  const [date, setDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [accountId, setAccountId] = useState("");
  const [destinationAccountId, setDestinationAccountId] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [merchant, setMerchant] = useState("");
  const [note, setNote] = useState("");
  const [editingId, setEditingId] = useState<string | null>(null);
  const [isSubmitAttempted, setIsSubmitAttempted] = useState(false);

  // List filters
  const [filterFromDate, setFilterFromDate] = useState("");
  const [filterToDate, setFilterToDate] = useState("");
  const [filterType, setFilterType] = useState<"" | TransactionKind>("");
  const [filterAccountId, setFilterAccountId] = useState("");
  const [filterCategoryId, setFilterCategoryId] = useState("");
  const [filterSearch, setFilterSearch] = useState("");
  const [filterMinAmount, setFilterMinAmount] = useState("");
  const [filterMaxAmount, setFilterMaxAmount] = useState("");
  const deferredSearch = useDeferredValue(filterSearch);

  const transactionsQuery = useQuery({
    queryKey: [
      "transactions",
      filterFromDate,
      filterToDate,
      filterType,
      filterAccountId,
      filterCategoryId,
      deferredSearch,
      filterMinAmount,
      filterMaxAmount,
    ],
    queryFn: () =>
      getTransactions({
        page: 1,
        pageSize: 30,
        fromDate: filterFromDate || undefined,
        toDate: filterToDate || undefined,
        type: filterType || undefined,
        accountId: filterAccountId || undefined,
        categoryId: filterCategoryId || undefined,
        search: deferredSearch || undefined,
        minAmount: filterMinAmount ? Number(filterMinAmount) : undefined,
        maxAmount: filterMaxAmount ? Number(filterMaxAmount) : undefined,
      }),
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
    mutationFn: createTransaction,
    onSuccess: () => {
      setIsSubmitAttempted(false);
      setAmount("0");
      setMerchant("");
      setNote("");
      queryClient.invalidateQueries({ queryKey: ["transactions"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      queryClient.invalidateQueries({ queryKey: ["accounts"] });
      addToast({
        type: "success",
        title: "Transaction Saved",
        message: "Transaction recorded successfully.",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Save Failed",
        message: "Could not save transaction.",
      });
    },
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: Parameters<typeof updateTransaction>[1] }) =>
      updateTransaction(id, payload),
    onSuccess: () => {
      setIsSubmitAttempted(false);
      setEditingId(null);
      setAmount("0");
      setMerchant("");
      setNote("");
      queryClient.invalidateQueries({ queryKey: ["transactions"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      queryClient.invalidateQueries({ queryKey: ["accounts"] });
      addToast({
        type: "success",
        title: "Transaction Updated",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Update Failed",
        message: "Could not update transaction.",
      });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: deleteTransaction,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["transactions"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      queryClient.invalidateQueries({ queryKey: ["accounts"] });
      addToast({
        type: "success",
        title: "Transaction Deleted",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Delete Failed",
      });
    },
  });

  const filteredCategories = (categoriesQuery.data ?? []).filter((category) =>
    type === "Income" ? category.type === "Income" : category.type === "Expense",
  );
  const validationError = !accountId
    ? "Account is required."
    : type === "Transfer" && !destinationAccountId
      ? "Destination account is required for transfer."
      : type === "Transfer" && destinationAccountId === accountId
        ? "Source and destination accounts must be different."
        : type !== "Transfer" && !categoryId
          ? "Category is required."
      : Number(amount) <= 0
        ? "Amount must be greater than zero."
        : null;

  function handleCreateTransaction() {
    setIsSubmitAttempted(true);
    if (validationError) {
      return;
    }

    const payload = {
      type,
      amount: Number(amount),
      date,
      accountId,
      destinationAccountId: type === "Transfer" ? destinationAccountId : undefined,
      categoryId: type === "Transfer" ? undefined : categoryId || undefined,
      merchant: merchant || undefined,
      note: note || undefined,
      tags: [],
    };

    if (editingId) {
      updateMutation.mutate({ id: editingId, payload });
      return;
    }

    createMutation.mutate(payload);
  }

  function startEdit(row: FinanceTransaction) {
    setIsSubmitAttempted(false);
    setEditingId(row.id);
    setType(row.type);
    setAmount(row.amount.toString());
    setDate(row.date);
    setAccountId(row.accountId);
    setDestinationAccountId(row.destinationAccountId ?? "");
    setCategoryId(row.categoryId ?? "");
    setMerchant(row.merchant ?? "");
    setNote(row.note ?? "");
  }

  function resetFormAfterEditCancel() {
    setIsSubmitAttempted(false);
    setEditingId(null);
    setType("Expense");
    setAmount("0");
    setDate(new Date().toISOString().slice(0, 10));
    setAccountId("");
    setDestinationAccountId("");
    setCategoryId("");
    setMerchant("");
    setNote("");
  }

  return (
    <>
      <PageHeader
        title="Transactions"
        subtitle="Capture income and expenses, then filter by date, category, and account."
        action={
          <span className="page-subtitle">Total: {transactionsQuery.data?.totalCount ?? 0}</span>
        }
      />
      <article className="card" style={{ marginBottom: 14 }}>
        <div style={{ display: "grid", gap: 10, gridTemplateColumns: "repeat(auto-fit, minmax(150px, 1fr))" }}>
          <input
            className="search-input"
            type="date"
            value={filterFromDate}
            onChange={(event) => setFilterFromDate(event.target.value)}
          />
          <input
            className="search-input"
            type="date"
            value={filterToDate}
            onChange={(event) => setFilterToDate(event.target.value)}
          />
          <select
            className="search-input"
            value={filterType}
            onChange={(event) => setFilterType(event.target.value as "" | TransactionKind)}
          >
            <option value="">All Types</option>
            <option value="Expense">Expense</option>
            <option value="Income">Income</option>
            <option value="Transfer">Transfer</option>
          </select>
          <select
            className="search-input"
            value={filterAccountId}
            onChange={(event) => setFilterAccountId(event.target.value)}
          >
            <option value="">All Accounts</option>
            {(accountsQuery.data ?? []).map((account) => (
              <option key={account.id} value={account.id}>
                {account.name}
              </option>
            ))}
          </select>
          <select
            className="search-input"
            value={filterCategoryId}
            onChange={(event) => setFilterCategoryId(event.target.value)}
          >
            <option value="">All Categories</option>
            {(categoriesQuery.data ?? []).map((category) => (
              <option key={category.id} value={category.id}>
                {category.name}
              </option>
            ))}
          </select>
          <input
            className="search-input"
            type="number"
            min="0"
            step="0.01"
            placeholder="Min Amount"
            value={filterMinAmount}
            onChange={(event) => setFilterMinAmount(event.target.value)}
          />
          <input
            className="search-input"
            type="number"
            min="0"
            step="0.01"
            placeholder="Max Amount"
            value={filterMaxAmount}
            onChange={(event) => setFilterMaxAmount(event.target.value)}
          />
          <input
            className="search-input"
            placeholder="Search merchant or note"
            value={filterSearch}
            onChange={(event) => setFilterSearch(event.target.value)}
          />
        </div>
      </article>

      <article className="card" style={{ marginBottom: 14 }}>
        <div style={{ display: "grid", gap: 10, gridTemplateColumns: "repeat(auto-fit, minmax(160px, 1fr))" }}>
          <select
            className="search-input"
            value={type}
            onChange={(event) => {
              const nextType = event.target.value as TransactionKind;
              setType(nextType);
              if (nextType !== "Transfer") {
                setDestinationAccountId("");
              }
            }}
          >
            <option value="Expense">Expense</option>
            <option value="Income">Income</option>
            <option value="Transfer">Transfer</option>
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
          <input className="search-input" type="date" value={date} onChange={(event) => setDate(event.target.value)} />
          <select className="search-input" value={accountId} onChange={(event) => setAccountId(event.target.value)}>
            <option value="">Select Account</option>
            {(accountsQuery.data ?? []).map((account) => (
              <option key={account.id} value={account.id}>
                {account.name}
              </option>
            ))}
          </select>
          {type === "Transfer" ? (
            <select
              className="search-input"
              value={destinationAccountId}
              onChange={(event) => setDestinationAccountId(event.target.value)}
            >
              <option value="">Select Destination Account</option>
              {(accountsQuery.data ?? []).map((account) => (
                <option key={account.id} value={account.id}>
                  {account.name}
                </option>
              ))}
            </select>
          ) : null}
          <select
            className="search-input"
            value={categoryId}
            onChange={(event) => setCategoryId(event.target.value)}
            disabled={type === "Transfer"}
          >
            <option value="">{type === "Transfer" ? "Category not required for transfer" : "Select Category"}</option>
            {filteredCategories.map((category) => (
              <option key={category.id} value={category.id}>
                {category.name}
              </option>
            ))}
          </select>
          <input
            className="search-input"
            value={merchant}
            onChange={(event) => setMerchant(event.target.value)}
            placeholder="Merchant"
          />
          <input className="search-input" value={note} onChange={(event) => setNote(event.target.value)} placeholder="Note" />
          <button
            type="button"
            className="primary-btn"
            onClick={handleCreateTransaction}
            disabled={createMutation.isPending || updateMutation.isPending}
          >
            {editingId
              ? updateMutation.isPending
                ? "Updating..."
                : "Update Transaction"
              : createMutation.isPending
                ? "Saving..."
                : "Save Transaction"}
          </button>
          {editingId ? (
            <button
              type="button"
              className="primary-btn"
              style={{ backgroundColor: "#6a7891" }}
              onClick={resetFormAfterEditCancel}
            >
              Cancel Edit
            </button>
          ) : null}
        </div>
        {isSubmitAttempted && validationError ? <p className="validation-error">{validationError}</p> : null}
      </article>

      {transactionsQuery.isLoading ? <p className="page-subtitle">Loading transactions...</p> : null}
      {transactionsQuery.isError ? <p className="status-danger">Failed to load transactions.</p> : null}

      <TransactionTable
        rows={transactionsQuery.data?.items ?? []}
        onEdit={startEdit}
        onDelete={(id) => {
          deleteMutation.mutate(id);
        }}
        isDeleting={deleteMutation.isPending}
      />
    </>
  );
}
