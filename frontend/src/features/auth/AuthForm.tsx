import { useState } from "react";
import type { FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";
import { apiClient } from "../../services/apiClient";
import { useAuth } from "../../auth/useAuth";
import { setAuthSession } from "../../services/authStorage";
import { useToast } from "../../hooks/useToast";
import type { AuthResponse } from "../../types/models";

type AuthMode = "login" | "signup";

type AuthFormProps = {
  mode: AuthMode;
};

export function AuthForm({ mode }: AuthFormProps) {
  const navigate = useNavigate();
  const { login } = useAuth();
  const { addToast } = useToast();
  const [displayName, setDisplayName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isSubmitted, setIsSubmitted] = useState(false);

  const isLogin = mode === "login";
  const validationError = !email.trim()
    ? "Email is required."
    : !password
      ? "Password is required."
      : !isLogin && password.length < 8
        ? "Password must have at least 8 characters."
        : !isLogin && !/[A-Z]/.test(password)
          ? "Password must include an uppercase letter."
          : !isLogin && !/[a-z]/.test(password)
            ? "Password must include a lowercase letter."
            : !isLogin && !/[0-9]/.test(password)
              ? "Password must include a number."
              : !isLogin && !displayName.trim()
                ? "Display name is required."
                : null;

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setIsSubmitted(true);
    if (validationError) {
      return;
    }
    setError(null);
    setIsSubmitting(true);
    try {
      const response = await apiClient.post<AuthResponse>(
        isLogin ? "/auth/login" : "/auth/register",
        isLogin
          ? {
              email,
              password,
            }
          : {
              email,
              password,
              displayName,
            },
      );
      const token = response.data?.accessToken;
      if (token) {
        setAuthSession(response.data);
        login(token);
      }
      addToast({
        type: "success",
        title: isLogin ? "Login Successful" : "Registration Successful",
      });
      navigate("/");
    } catch (error) {
      if (typeof error === "object" && error && "response" in error) {
        setError("Authentication failed. Verify email/password and password rules.");
      } else {
        setError("Authentication failed. Please try again.");
      }
      addToast({
        type: "error",
        title: "Authentication Failed",
      });
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <form onSubmit={handleSubmit} className="auth-card card">
      <h1 className="page-title">{isLogin ? "Welcome back" : "Create your account"}</h1>
      <p className="page-subtitle">
        {isLogin
          ? "Track your spending, budgets, and goals."
          : "Start organizing your money in one place."}
      </p>

      {!isLogin ? (
        <label className="field">
          <span>Display Name</span>
          <input
            required
            value={displayName}
            onChange={(event) => setDisplayName(event.target.value)}
            placeholder="Vivek"
          />
        </label>
      ) : null}

      <label className="field">
        <span>Email</span>
        <input
          type="email"
          required
          value={email}
          onChange={(event) => setEmail(event.target.value)}
          placeholder="you@example.com"
        />
      </label>

      <label className="field">
        <span>Password</span>
        <input
          type="password"
          required
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          placeholder="********"
        />
      </label>

      {error ? <p className="status-danger">{error}</p> : null}
      {isSubmitted && validationError ? <p className="validation-error">{validationError}</p> : null}

      <button type="submit" className="primary-btn" disabled={isSubmitting}>
        {isSubmitting ? "Please wait..." : isLogin ? "Log In" : "Sign Up"}
      </button>

      <p className="page-subtitle" style={{ marginTop: 14 }}>
        {isLogin ? (
          <>
            No account? <Link to="/signup">Create one</Link>
            {" • "}
            <Link to="/forgot-password">Forgot password?</Link>
          </>
        ) : (
          <>
            Already registered? <Link to="/login">Log in</Link>
          </>
        )}
      </p>
    </form>
  );
}
