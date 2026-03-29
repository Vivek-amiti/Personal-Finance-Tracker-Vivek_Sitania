import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "../components/PageHeader";
import { createRule, deleteRule, getRules, updateRule } from "../services/rulesApi";
import { useToast } from "../hooks/useToast";
import type { RuleActionType, RuleField, RuleOperator } from "../types/models";

const fieldOptions: RuleField[] = ["Merchant", "Amount", "Category", "Type", "Note"];
const operatorOptions: RuleOperator[] = ["Equals", "Contains", "StartsWith", "EndsWith", "GreaterThan", "LessThan"];
const actionOptions: RuleActionType[] = ["SetCategory", "AddTag", "TriggerAlert"];

export function RulesPage() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();
  const [editingId, setEditingId] = useState<string | null>(null);
  const [name, setName] = useState("");
  const [field, setField] = useState<RuleField>("Merchant");
  const [operator, setOperator] = useState<RuleOperator>("Contains");
  const [conditionValue, setConditionValue] = useState("");
  const [actionType, setActionType] = useState<RuleActionType>("AddTag");
  const [actionValue, setActionValue] = useState("");
  const [priority, setPriority] = useState("0");
  const [isActive, setIsActive] = useState(true);
  const [isSubmitAttempted, setIsSubmitAttempted] = useState(false);

  const rulesQuery = useQuery({
    queryKey: ["rules"],
    queryFn: getRules,
  });

  const saveMutation = useMutation({
    mutationFn: (payload: Parameters<typeof createRule>[0]) =>
      editingId ? updateRule(editingId, payload) : createRule(payload),
    onSuccess: () => {
      resetForm();
      queryClient.invalidateQueries({ queryKey: ["rules"] });
      addToast({
        type: "success",
        title: editingId ? "Rule Updated" : "Rule Created",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Save Failed",
      });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: deleteRule,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["rules"] });
      addToast({
        type: "success",
        title: "Rule Deleted",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Delete Failed",
      });
    },
  });

  const validationError = !name.trim()
    ? "Rule name is required."
    : !conditionValue.trim()
      ? "Condition value is required."
      : !actionValue.trim()
        ? "Action value is required."
        : null;

  function resetForm() {
    setIsSubmitAttempted(false);
    setEditingId(null);
    setName("");
    setField("Merchant");
    setOperator("Contains");
    setConditionValue("");
    setActionType("AddTag");
    setActionValue("");
    setPriority("0");
    setIsActive(true);
  }

  function submit() {
    setIsSubmitAttempted(true);
    if (validationError) {
      return;
    }

    saveMutation.mutate({
      name: name.trim(),
      condition: {
        field,
        operator,
        value: conditionValue.trim(),
      },
      action: {
        type: actionType,
        value: actionValue.trim(),
      },
      isActive,
      priority: Number(priority) || 0,
    });
  }

  return (
    <>
      <PageHeader
        title="Rules Engine"
        subtitle="Automate categorization, tagging, and alerts on transaction creation."
      />

      <article className="card" style={{ marginBottom: 16 }}>
        <h3 style={{ marginTop: 0 }}>{editingId ? "Edit Rule" : "Create Rule"}</h3>
        <div className="form-grid">
          <label className="field">
            <span>Name</span>
            <input value={name} onChange={(event) => setName(event.target.value)} placeholder="Uber auto-category" />
          </label>
          <label className="field">
            <span>Field</span>
            <select value={field} onChange={(event) => setField(event.target.value as RuleField)}>
              {fieldOptions.map((option) => (
                <option key={option} value={option}>
                  {option}
                </option>
              ))}
            </select>
          </label>
          <label className="field">
            <span>Operator</span>
            <select value={operator} onChange={(event) => setOperator(event.target.value as RuleOperator)}>
              {operatorOptions.map((option) => (
                <option key={option} value={option}>
                  {option}
                </option>
              ))}
            </select>
          </label>
          <label className="field">
            <span>Condition Value</span>
            <input value={conditionValue} onChange={(event) => setConditionValue(event.target.value)} placeholder="Uber or 5000" />
          </label>
          <label className="field">
            <span>Action</span>
            <select value={actionType} onChange={(event) => setActionType(event.target.value as RuleActionType)}>
              {actionOptions.map((option) => (
                <option key={option} value={option}>
                  {option}
                </option>
              ))}
            </select>
          </label>
          <label className="field">
            <span>Action Value</span>
            <input value={actionValue} onChange={(event) => setActionValue(event.target.value)} placeholder="Transport" />
          </label>
          <label className="field">
            <span>Priority</span>
            <input type="number" value={priority} onChange={(event) => setPriority(event.target.value)} />
          </label>
          <label className="field" style={{ alignSelf: "end" }}>
            <span>Status</span>
            <select value={isActive ? "active" : "paused"} onChange={(event) => setIsActive(event.target.value === "active")}>
              <option value="active">Active</option>
              <option value="paused">Disabled</option>
            </select>
          </label>
          <div className="button-row">
            <button type="button" className="primary-btn" onClick={submit} disabled={saveMutation.isPending}>
              {saveMutation.isPending ? "Saving..." : editingId ? "Update Rule" : "Create Rule"}
            </button>
            {editingId ? (
              <button type="button" className="secondary-btn" onClick={resetForm}>
                Cancel
              </button>
            ) : null}
          </div>
        </div>
        {isSubmitAttempted && validationError ? <p className="validation-error">{validationError}</p> : null}
      </article>

      <article className="card table-wrap">
        <h3 style={{ marginTop: 0 }}>Configured Rules</h3>
        {rulesQuery.isLoading ? <p className="page-subtitle">Loading rules...</p> : null}
        {rulesQuery.isError ? <p className="status-danger">Failed to load rules.</p> : null}
        <table className="table">
          <thead>
            <tr>
              <th>Rule</th>
              <th>Condition</th>
              <th>Action</th>
              <th>Priority</th>
              <th>Status</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            {(rulesQuery.data ?? []).map((rule) => (
              <tr key={rule.id}>
                <td>{rule.name}</td>
                <td>
                  {rule.condition.field} {rule.condition.operator} "{rule.condition.value}"
                </td>
                <td>
                  {rule.action.type}: {rule.action.value}
                </td>
                <td>{rule.priority}</td>
                <td>{rule.isActive ? "Active" : "Disabled"}</td>
                <td>
                  <div className="button-row">
                    <button
                      type="button"
                      className="secondary-btn"
                      onClick={() => {
                        setEditingId(rule.id);
                        setName(rule.name);
                        setField(rule.condition.field);
                        setOperator(rule.condition.operator);
                        setConditionValue(rule.condition.value);
                        setActionType(rule.action.type);
                        setActionValue(rule.action.value);
                        setPriority(rule.priority.toString());
                        setIsActive(rule.isActive);
                      }}
                    >
                      Edit
                    </button>
                    <button
                      type="button"
                      className="secondary-btn"
                      onClick={() => {
                        saveMutation.mutate({
                          name: rule.name,
                          condition: rule.condition,
                          action: rule.action,
                          isActive: !rule.isActive,
                          priority: rule.priority,
                        });
                      }}
                    >
                      {rule.isActive ? "Disable" : "Enable"}
                    </button>
                    <button
                      type="button"
                      className="danger-btn"
                      onClick={() => {
                        deleteMutation.mutate(rule.id);
                      }}
                    >
                      Delete
                    </button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </article>
    </>
  );
}
