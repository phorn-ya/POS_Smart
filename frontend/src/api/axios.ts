import axios from "axios";

export const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_URL || "",
});

apiClient.interceptors.request.use((config) => {
  const token = localStorage.getItem("smartpos-token");
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      const token = localStorage.getItem("smartpos-token");
      if (token) {
        localStorage.removeItem("smartpos-token");
        window.dispatchEvent(new Event("smartpos:unauthorized"));
      }
    }
    return Promise.reject(new Error(error.response?.data?.message || error.message));
  },
);
