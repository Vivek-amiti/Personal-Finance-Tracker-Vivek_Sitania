import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "../components/PageHeader";
import { createBudget, deleteBudget, duplicateLastMonthBudgets, getBudgets } from "../services/budgetsApi";
import { getCategories } from "../services/categoriesApi";
import { useToast } from "../hooks/useToast";
import { formatCurrency } from "../utils/currency";

export function BudgetsPage() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();
  const currentDate = new Date();
  const [month, setMonth] = useState(currentDate.getMonth() + 1);
  const [year, setYear] = useState(currentDate.getFullYear());
  const [categoryId, setCategoryId] = useState("");
  const [amount, setAmount] = useState("0");
  const [alertThresholdPercent, setAlertThresholdPercent] = useState("80");
  const [isCreateAttempted, setIsCreateAttempted] = useState(false);

  const budgetsQuery = useQuery({
    queryKey: ["budgets", month, year],
    queryFn: () => getBudgets(month, year),
  });

  const categoriesQuery = useQuery({
    queryKey: ["categories"],
    queryFn: getCategories,
  });

  const createMutation = useMutation({
    mutationFn: createBudget,
    onSuccess: () => {
      setIsCreateAttempted(false);
      setAmount("0");
      queryClient.invalidateQueries({ queryKey: ["budgets"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Budget Saved",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Save Failed",
        message: "Could not create budget.",
      });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: deleteBudget,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["budgets"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Budget Deleted",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Delete Failed",
      });
    },
  });

  const duplicateMutation = useMutation({
    mutationFn: () => duplicateLastMonthBudgets(month, year),
    onSuccess: (result) => {
      queryClient.invalidateQueries({ queryKey: ["budgets"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Budgets Duplicated",
        message: `Copied ${result.createdCount} budget(s), skipped ${result.skippedCount}.`,
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Duplicate Failed",
      });
    },
  });

  const expenseCategories = (categoriesQuery.data ?? []).filter((category) => category.type === "Expense");
  const validationError = !categoryId
    ? "Select an expense category."
    : Number(amount) <= 0
      ? "Budget amount must be greater than zero."
      : null;

  function handleCreateBudget() {
    setIsCreateAttempted(true);
    if (validationError) {
      return;
    }

    createMutation.mutate({
      categoryId,
      month,
      year,
      amount: Number(amount),
      alertThresholdPercent: Number(alertThresholdPercent),
    });
  }

  return (
    <>
      <PageHeader title="Budgets" subtitle="Plan monthly spending per category and track utilization." />

      <article className="card" style={{ marginBottom: 14 }}>
        <div style={{ display: "grid", gap: 10, gridTemplateColumns: "repeat(auto-fit, minmax(150px, 1fr))" }}>
          <select className="search-input" value={month} onChange={(event) => setMonth(Number(event.target.value))}>
            {Array.from({ length: 12 }, (_, index) => index + 1).map((value) => (
              <option key={value} value={value}>
                Month {value}
              </option>
            ))}
          </select>
          <input
            className="search-input"
            type="number"
            min="2024"
            value={year}
            onChange={(event) => setYear(Number(event.target.value))}
          />
          <select className="search-input" value={categoryId} onChange={(event) => setCategoryId(event.target.value)}>
            <option value="">Select Expense Category</option>
            {expenseCategories.map((category) => (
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
            value={amount}
            onChange={(event) => setAmount(event.target.value)}
            placeholder="Budget Amount"
          />
          <input
            className="search-input"
            type="number"
            min="1"
            max="200"
            value={alertThresholdPercent}
            onChange={(event) => setAlertThresholdPercent(event.target.value)}
            placeholder="Alert %"
          />
          <button
            type="button"
            className="primary-btn"
            disabled={createMutation.isPending}
            onClick={handleCreateBudget}
          >
            {createMutation.isPending ? "Saving..." : "Set Budget"}
          </button>
          <button
            type="button"
            className="primary-btn"
            style={{ backgroundColor: "#1b5f34" }}
            disabled={duplicateMutation.isPending}
            onClick={() => {
              duplicateMutation.mutate();
            }}
          >
            {duplicateMutation.isPending ? "Duplicating..." : "Duplicate Last Month"}
          </button>
        </div>
        {isCreateAttempted && validationError ? <p className="validation-error">{validationError}</p> : null}
      </article>

      <div className="card table-wrap">
        <table className="table">
          <thead>
            <tr>
              <th>Category</th>
              <th>Budget</th>
              <th>Spent</th>
              <th>Usage</th>
              <th>Action</th>
            </tr>
          </thead>
          <tbody>
            {(budgetsQuery.data ?? []).map((budget) => (
              <tr key={budget.id}>
                <td>{budget.categoryName}</td>
                <td>{formatCurrency(budget.amount)}</td>
                <td>{formatCurrency(budget.spentAmount)}</td>
                <td className={budget.usagePercent > 100 ? "status-danger" : budget.usagePercent >= 80 ? "status-warning" : ""}>
                  {budget.usagePercent}%
                </td>
                <td>
                  <button
                    type="button"
                    className="primary-btn"
                    style={{ padding: "6px 10px", backgroundColor: "#8b2d25" }}
                    onClick={() => {
                      deleteMutation.mutate(budget.id);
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
