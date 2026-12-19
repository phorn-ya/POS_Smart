import { apiClient } from "./axios";

export async function getSales() {
  return (await apiClient.get("/api/sales")).data;
}

export async function getSale(id: string) {
  return (await apiClient.get(`/api/sales/${encodeURIComponent(id)}`)).data;
}
