import type { AuthResponse } from "../types/models";

const ACCESS_TOKEN_KEY = "pft_access_token";
const REFRESH_TOKEN_KEY = "pft_refresh_token";
const AUTH_EMAIL_KEY = "pft_auth_email";

export function getAuthToken() {
  return localStorage.getItem(ACCESS_TOKEN_KEY);
}

export function setAuthToken(token: string) {
  localStorage.setItem(ACCESS_TOKEN_KEY, token);
}

export function clearAuthToken() {
  localStorage.removeItem(ACCESS_TOKEN_KEY);
}

export function getRefreshToken() {
  return localStorage.getItem(REFRESH_TOKEN_KEY);
}

export function getAuthEmail() {
  return localStorage.getItem(AUTH_EMAIL_KEY);
}

export function setAuthSession(auth: Pick<AuthResponse, "accessToken" | "refreshToken" | "user">) {
  setAuthToken(auth.accessToken);
  localStorage.setItem(REFRESH_TOKEN_KEY, auth.refreshToken);
  localStorage.setItem(AUTH_EMAIL_KEY, auth.user.email);
}

export function clearAuthSession() {
  clearAuthToken();
  localStorage.removeItem(REFRESH_TOKEN_KEY);
  localStorage.removeItem(AUTH_EMAIL_KEY);
}
