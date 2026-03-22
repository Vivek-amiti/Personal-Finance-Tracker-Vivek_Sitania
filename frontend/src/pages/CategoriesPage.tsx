import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "../components/PageHeader";
import { createCategory, deleteCategory, getCategories, updateCategory } from "../services/categoriesApi";
import { useToast } from "../hooks/useToast";
import type { CategoryType } from "../types/models";

export function CategoriesPage() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();
  const [editingId, setEditingId] = useState<string | null>(null);
  const [name, setName] = useState("");
  const [type, setType] = useState<CategoryType>("Expense");
  const [color, setColor] = useState("#1e4f99");
  const [icon, setIcon] = useState("tag");
  const [isSubmitAttempted, setIsSubmitAttempted] = useState(false);

  const categoriesQuery = useQuery({
    queryKey: ["categories"],
    queryFn: getCategories,
  });

  const createMutation = useMutation({
    mutationFn: createCategory,
    onSuccess: () => {
      setIsSubmitAttempted(false);
      resetForm();
      queryClient.invalidateQueries({ queryKey: ["categories"] });
      addToast({
        type: "success",
        title: "Category Created",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Create Failed",
      });
    },
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: Parameters<typeof updateCategory>[1] }) =>
      updateCategory(id, payload),
    onSuccess: () => {
      setIsSubmitAttempted(false);
      resetForm();
      queryClient.invalidateQueries({ queryKey: ["categories"] });
      addToast({
        type: "success",
        title: "Category Updated",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Update Failed",
      });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: deleteCategory,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["categories"] });
      addToast({
        type: "success",
        title: "Category Deleted",
      });
    },
    onError: () => {
      addToast({
        type: "error",
        title: "Delete Failed",
      });
    },
  });

  const validationError = !name.trim() ? "Category name is required." : null;

  function resetForm() {
    setIsSubmitAttempted(false);
    setEditingId(null);
    setName("");
    setType("Expense");
    setColor("#1e4f99");
    setIcon("tag");
  }

  function submit() {
    setIsSubmitAttempted(true);
    if (validationError) {
      return;
    }

    const payload = { name, type, color, icon, isArchived: false };
    if (editingId) {
      updateMutation.mutate({ id: editingId, payload });
      return;
    }

    createMutation.mutate(payload);
  }

  return (
    <>
      <PageHeader title="Categories" subtitle="Manage custom income/expense categories." />
      <article className="card" style={{ marginBottom: 14 }}>
        <div style={{ display: "grid", gap: 10, gridTemplateColumns: "repeat(auto-fit, minmax(150px, 1fr))" }}>
          <input className="search-input" value={name} onChange={(event) => setName(event.target.value)} placeholder="Name" />
          <select className="search-input" value={type} onChange={(event) => setType(event.target.value as CategoryType)}>
            <option value="Expense">Expense</option>
            <option value="Income">Income</option>
          </select>
          <input className="search-input" value={color} onChange={(event) => setColor(event.target.value)} placeholder="#1e4f99" />
          <input className="search-input" value={icon} onChange={(event) => setIcon(event.target.value)} placeholder="icon-name" />
          <button
            type="button"
            className="primary-btn"
            disabled={createMutation.isPending || updateMutation.isPending}
            onClick={submit}
          >
            {editingId ? "Update Category" : "Create Category"}
          </button>
          {editingId ? (
            <button type="button" className="primary-btn" style={{ backgroundColor: "#67768f" }} onClick={resetForm}>
              Cancel Edit
            </button>
          ) : null}
        </div>
        {isSubmitAttempted && validationError ? <p className="validation-error">{validationError}</p> : null}
      </article>

      <div className="card table-wrap">
        <table className="table">
          <thead>
            <tr>
              <th>Name</th>
              <th>Type</th>
              <th>Owner</th>
              <th>Action</th>
            </tr>
          </thead>
          <tbody>
            {(categoriesQuery.data ?? []).map((category) => (
              <tr key={category.id}>
                <td>{category.name}</td>
                <td>{category.type}</td>
                <td>{category.userId ? "Custom" : "Default"}</td>
                <td style={{ display: "flex", gap: 6 }}>
                  {category.userId ? (
                    <>
                      <button
                        type="button"
                        className="primary-btn"
                        style={{ padding: "6px 10px", backgroundColor: "#1c5a9e" }}
                        onClick={() => {
                          setEditingId(category.id);
                          setName(category.name);
                          setType(category.type);
                          setColor(category.color ?? "#1e4f99");
                          setIcon(category.icon ?? "tag");
                        }}
                      >
                        Edit
                      </button>
                      <button
                        type="button"
                        className="primary-btn"
                        style={{ padding: "6px 10px", backgroundColor: "#8b2d25" }}
                        onClick={() => {
                          deleteMutation.mutate(category.id);
                        }}
                      >
                        Delete
                      </button>
                    </>
                  ) : (
                    <span className="page-subtitle">System</span>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}
