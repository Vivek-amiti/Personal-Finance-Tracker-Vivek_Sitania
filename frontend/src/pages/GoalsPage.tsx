import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "../components/PageHeader";
import { createGoal, contributeToGoal, getGoals, withdrawFromGoal } from "../services/goalsApi";
import { getAccounts } from "../services/accountsApi";
import { useToast } from "../hooks/useToast";
import { formatCurrency } from "../utils/currency";

export function GoalsPage() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();
  const [name, setName] = useState("");
  const [targetAmount, setTargetAmount] = useState("0");
  const [targetDate, setTargetDate] = useState("");
  const [linkedAccountId, setLinkedAccountId] = useState("");
  const [goalChangeAmount, setGoalChangeAmount] = useState("0");
  const [isCreateAttempted, setIsCreateAttempted] = useState(false);

  const goalsQuery = useQuery({
    queryKey: ["goals"],
    queryFn: getGoals,
  });

  const accountsQuery = useQuery({
    queryKey: ["accounts"],
    queryFn: getAccounts,
  });

  const createMutation = useMutation({
    mutationFn: createGoal,
    onSuccess: () => {
      setIsCreateAttempted(false);
      setName("");
      setTargetAmount("0");
      setTargetDate("");
      queryClient.invalidateQueries({ queryKey: ["goals"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Goal Created",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Create Failed",
        message: "Could not create goal.",
      });
    },
  });

  const contributeMutation = useMutation({
    mutationFn: ({ id, amount }: { id: string; amount: number }) =>
      contributeToGoal(id, { amount, accountId: linkedAccountId || undefined }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["goals"] });
      queryClient.invalidateQueries({ queryKey: ["accounts"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Contribution Added",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Contribution Failed",
      });
    },
  });

  const withdrawMutation = useMutation({
    mutationFn: ({ id, amount }: { id: string; amount: number }) =>
      withdrawFromGoal(id, { amount, accountId: linkedAccountId || undefined }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["goals"] });
      queryClient.invalidateQueries({ queryKey: ["accounts"] });
      queryClient.invalidateQueries({ queryKey: ["dashboard-summary"] });
      addToast({
        type: "success",
        title: "Withdrawal Completed",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Withdraw Failed",
      });
    },
  });

  const createValidationError = !name.trim()
    ? "Goal name is required."
    : Number(targetAmount) <= 0
      ? "Target amount must be greater than zero."
      : null;

  function handleCreateGoal() {
    setIsCreateAttempted(true);
    if (createValidationError) {
      return;
    }

    createMutation.mutate({
      name,
      targetAmount: Number(targetAmount),
      currentAmount: 0,
      targetDate: targetDate || undefined,
      linkedAccountId: linkedAccountId || undefined,
      status: "Active",
    });
  }

  return (
    <>
      <PageHeader title="Savings Goals" subtitle="Create goals and track contributions/withdrawals." />

      <article className="card" style={{ marginBottom: 14 }}>
        <div style={{ display: "grid", gap: 10, gridTemplateColumns: "repeat(auto-fit, minmax(150px, 1fr))" }}>
          <input className="search-input" value={name} onChange={(event) => setName(event.target.value)} placeholder="Goal Name" />
          <input
            className="search-input"
            type="number"
            min="0"
            step="0.01"
            value={targetAmount}
            onChange={(event) => setTargetAmount(event.target.value)}
            placeholder="Target Amount"
          />
          <input
            className="search-input"
            type="date"
            value={targetDate}
            onChange={(event) => setTargetDate(event.target.value)}
          />
          <select
            className="search-input"
            value={linkedAccountId}
            onChange={(event) => setLinkedAccountId(event.target.value)}
          >
            <option value="">No Linked Account</option>
            {(accountsQuery.data ?? []).map((account) => (
              <option key={account.id} value={account.id}>
                {account.name}
              </option>
            ))}
          </select>
          <button
            type="button"
            className="primary-btn"
            disabled={createMutation.isPending}
            onClick={handleCreateGoal}
          >
            {createMutation.isPending ? "Saving..." : "Create Goal"}
          </button>
        </div>
        {isCreateAttempted && createValidationError ? <p className="validation-error">{createValidationError}</p> : null}
      </article>

      <article className="card" style={{ marginBottom: 14 }}>
        <div style={{ display: "flex", gap: 10, flexWrap: "wrap", alignItems: "center" }}>
          <input
            className="search-input"
            type="number"
            min="0"
            step="0.01"
            value={goalChangeAmount}
            onChange={(event) => setGoalChangeAmount(event.target.value)}
            placeholder="Contribution/Withdraw Amount"
          />
          <p className="page-subtitle">Use buttons in goal rows to contribute/withdraw this amount.</p>
        </div>
      </article>

      <div className="card table-wrap">
        <table className="table">
          <thead>
            <tr>
              <th>Name</th>
              <th>Target</th>
              <th>Current</th>
              <th>Progress</th>
              <th>Status</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            {(goalsQuery.data ?? []).map((goal) => (
              <tr key={goal.id}>
                <td>{goal.name}</td>
                <td>{formatCurrency(goal.targetAmount)}</td>
                <td>{formatCurrency(goal.currentAmount)}</td>
                <td>{goal.progressPercent}%</td>
                <td>{goal.status}</td>
                <td style={{ display: "flex", gap: 6 }}>
                  <button
                    type="button"
                    className="primary-btn"
                    style={{ padding: "6px 10px", backgroundColor: "#13854a" }}
                    disabled={Number(goalChangeAmount) <= 0 || contributeMutation.isPending}
                    onClick={() => {
                      contributeMutation.mutate({
                        id: goal.id,
                        amount: Number(goalChangeAmount),
                      });
                    }}
                  >
                    Contribute
                  </button>
                  <button
                    type="button"
                    className="primary-btn"
                    style={{ padding: "6px 10px", backgroundColor: "#915e14" }}
                    disabled={Number(goalChangeAmount) <= 0 || withdrawMutation.isPending}
                    onClick={() => {
                      withdrawMutation.mutate({
                        id: goal.id,
                        amount: Number(goalChangeAmount),
                      });
                    }}
                  >
                    Withdraw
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
