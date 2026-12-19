import { apiClient } from "./axios";

export async function getProducts() {
  return (await apiClient.get("/api/products")).data;
}

export async function getProductByBarcode(barcode: string) {
  return (await apiClient.get(`/api/products/barcode/${encodeURIComponent(barcode)}`)).data;
}

export async function createProduct(product: Record<string, unknown>) {
  return (await apiClient.post("/api/products", product)).data;
}
