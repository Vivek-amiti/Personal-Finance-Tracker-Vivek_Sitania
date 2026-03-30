import axios from "axios";
import type { AuthResponse } from "../types/models";
import { clearAuthSession, getAuthEmail, getAuthToken, getRefreshToken, setAuthSession } from "./authStorage";

const hostedFallbackApiUrl = window.location.hostname === "localhost" ? "http://localhost:5278/api" : "/api";
const baseURL = import.meta.env.VITE_API_URL?.trim() || hostedFallbackApiUrl;
let refreshPromise: Promise<string | null> | null = null;

export const apiClient = axios.create({
  baseURL,
  headers: {
    "Content-Type": "application/json",
  },
});

apiClient.interceptors.request.use((config) => {
  const token = getAuthToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

async function tryRefreshAccessToken() {
  if (refreshPromise) {
    return refreshPromise;
  }

  refreshPromise = (async () => {
    const email = getAuthEmail();
    const refreshToken = getRefreshToken();
    if (!email || !refreshToken) {
      return null;
    }

    try {
      const response = await axios.post<AuthResponse>(`${baseURL}/auth/refresh`, {
        email,
        refreshToken,
      });
      setAuthSession(response.data);
      return response.data.accessToken;
    } catch {
      clearAuthSession();
      return null;
    } finally {
      refreshPromise = null;
    }
  })();

  return refreshPromise;
}

apiClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error?.config as ({ _retry?: boolean; url?: string; headers?: Record<string, string> } | undefined);
    const isUnauthorized = error?.response?.status === 401;
    const isRefreshRequest = originalRequest?.url?.includes("/auth/refresh");

    if (isUnauthorized && originalRequest && !originalRequest._retry && !isRefreshRequest) {
      originalRequest._retry = true;
      const refreshedAccessToken = await tryRefreshAccessToken();
      if (refreshedAccessToken) {
        originalRequest.headers = {
          ...(originalRequest.headers ?? {}),
          Authorization: `Bearer ${refreshedAccessToken}`,
        };
        return apiClient(originalRequest);
      }
    }

    if (isUnauthorized) {
      clearAuthSession();
      if (window.location.pathname !== "/login") {
        window.location.href = "/login";
      }
    }
    return Promise.reject(error);
  },
);
