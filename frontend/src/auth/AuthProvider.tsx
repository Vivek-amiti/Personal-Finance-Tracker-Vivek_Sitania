import { createContext, useMemo, useState } from "react";
import type { ReactNode } from "react";
import { clearAuthSession, getAuthToken, setAuthToken } from "../services/authStorage";

type AuthContextValue = {
  token: string | null;
  isAuthenticated: boolean;
  login: (nextToken: string) => void;
  logout: () => void;
};

export const AuthContext = createContext<AuthContextValue | null>(null);

type AuthProviderProps = {
  children: ReactNode;
};

export function AuthProvider({ children }: AuthProviderProps) {
  const [token, setToken] = useState<string | null>(() => getAuthToken());

  const value = useMemo<AuthContextValue>(
    () => ({
      token,
      isAuthenticated: Boolean(token),
      login: (nextToken: string) => {
        setAuthToken(nextToken);
        setToken(nextToken);
      },
      logout: () => {
        clearAuthSession();
        setToken(null);
      },
    }),
    [token],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
