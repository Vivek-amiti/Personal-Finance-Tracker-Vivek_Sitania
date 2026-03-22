import { useToastStore } from "../store/toastStore";

export function useToast() {
  const addToast = useToastStore((state) => state.addToast);
  const removeToast = useToastStore((state) => state.removeToast);

  return { addToast, removeToast };
}
