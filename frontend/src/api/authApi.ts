import { apiClient } from "./axios";

export async function login(username: string, password: string) {
  return (await apiClient.post("/api/auth/login", { username, password })).data;
}

export async function me() {
  return (await apiClient.get("/api/auth/me")).data;
}

export async function logout() {
  return (await apiClient.post("/api/auth/logout")).data;
}
