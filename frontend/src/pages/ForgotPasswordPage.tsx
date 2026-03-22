import { useState } from "react";
import type { FormEvent } from "react";
import { Link } from "react-router-dom";
import { apiClient } from "../services/apiClient";
import { useToast } from "../hooks/useToast";

export function ForgotPasswordPage() {
  const { addToast } = useToast();
  const [email, setEmail] = useState("");
  const [message, setMessage] = useState<string | null>(null);
  const [token, setToken] = useState<string | null>(null);
  const [isSubmitted, setIsSubmitted] = useState(false);
  const validationError = !email.trim() ? "Email is required." : null;

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setIsSubmitted(true);
    if (validationError) {
      return;
    }
    setMessage(null);
    setToken(null);
    try {
      const response = await apiClient.post<{ message: string; resetToken?: string }>("/auth/forgot-password", { email });
      setMessage(response.data.message);
      if (response.data.resetToken) {
        setToken(response.data.resetToken);
      }
      addToast({
        type: "success",
        title: "Reset Token Generated",
      });
    } catch {
      setMessage("Unable to generate reset token.");
      addToast({
        type: "error",
        title: "Request Failed",
      });
    }
  }

  return (
    <section className="auth-shell">
      <form onSubmit={handleSubmit} className="auth-card card">
        <h1 className="page-title">Forgot Password</h1>
        <label className="field">
          <span>Email</span>
          <input type="email" required value={email} onChange={(event) => setEmail(event.target.value)} />
        </label>
        <button type="submit" className="primary-btn">
          Generate Reset Token
        </button>
        {isSubmitted && validationError ? <p className="validation-error">{validationError}</p> : null}
        {message ? <p className="page-subtitle" style={{ marginTop: 10 }}>{message}</p> : null}
        {token ? <p className="status-warning">Reset Token: {token}</p> : null}
        <p className="page-subtitle" style={{ marginTop: 10 }}>
          <Link to="/reset-password">Go to reset page</Link>
        </p>
      </form>
    </section>
  );
}
