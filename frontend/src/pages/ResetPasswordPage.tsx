import { useState } from "react";
import type { FormEvent } from "react";
import { Link } from "react-router-dom";
import { apiClient } from "../services/apiClient";
import { useToast } from "../hooks/useToast";

export function ResetPasswordPage() {
  const { addToast } = useToast();
  const [email, setEmail] = useState("");
  const [resetToken, setResetToken] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [message, setMessage] = useState<string | null>(null);
  const [isSubmitted, setIsSubmitted] = useState(false);
  const validationError = !email.trim()
    ? "Email is required."
    : !resetToken.trim()
      ? "Reset token is required."
      : newPassword.length < 8
        ? "Password must have at least 8 characters."
        : null;

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setIsSubmitted(true);
    if (validationError) {
      return;
    }
    setMessage(null);
    try {
      const response = await apiClient.post<{ message: string }>("/auth/reset-password", {
        email,
        resetToken,
        newPassword,
      });
      setMessage(response.data.message);
      addToast({
        type: "success",
        title: "Password Reset Successful",
      });
    } catch {
      setMessage("Reset failed. Verify token and password complexity.");
      addToast({
        type: "error",
        title: "Reset Failed",
      });
    }
  }

  return (
    <section className="auth-shell">
      <form onSubmit={handleSubmit} className="auth-card card">
        <h1 className="page-title">Reset Password</h1>
        <label className="field">
          <span>Email</span>
          <input type="email" required value={email} onChange={(event) => setEmail(event.target.value)} />
        </label>
        <label className="field">
          <span>Reset Token</span>
          <input required value={resetToken} onChange={(event) => setResetToken(event.target.value)} />
        </label>
        <label className="field">
          <span>New Password</span>
          <input type="password" required value={newPassword} onChange={(event) => setNewPassword(event.target.value)} />
        </label>
        <button type="submit" className="primary-btn">
          Reset Password
        </button>
        {isSubmitted && validationError ? <p className="validation-error">{validationError}</p> : null}
        {message ? <p className="page-subtitle" style={{ marginTop: 10 }}>{message}</p> : null}
        <p className="page-subtitle" style={{ marginTop: 10 }}>
          <Link to="/login">Back to login</Link>
        </p>
      </form>
    </section>
  );
}
