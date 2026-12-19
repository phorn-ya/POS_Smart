export async function findProduct(barcode) {
  const response = await fetch(
    `/api/products/barcode/${encodeURIComponent(barcode)}`,
  );
  if (!response.ok)
    throw new Error(
      response.status === 404 ? "Product not found" : "API request failed",
    );
  return response.json();
}
