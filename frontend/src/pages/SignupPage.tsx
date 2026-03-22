import { AuthForm } from "../features/auth/AuthForm";

export function SignupPage() {
  return (
    <section className="auth-shell">
      <AuthForm mode="signup" />
    </section>
  );
}
