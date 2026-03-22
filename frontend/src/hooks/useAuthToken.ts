import { useEffect, useState } from "react";
import { getAuthToken } from "../services/authStorage";

export function useAuthToken() {
  const [token, setToken] = useState<string | null>(null);

  useEffect(() => {
    setToken(getAuthToken());
  }, []);

  return token;
}
