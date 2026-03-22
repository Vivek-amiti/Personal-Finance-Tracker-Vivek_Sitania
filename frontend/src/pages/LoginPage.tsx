import { AuthForm } from "../features/auth/AuthForm";

export function LoginPage() {
  return (
    <section className="auth-shell">
      <AuthForm mode="login" />
    </section>
  );
}
