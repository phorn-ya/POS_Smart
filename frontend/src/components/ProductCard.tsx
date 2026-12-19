interface ProductCardProps {
  name: string;
  price: number;
}

export default function ProductCard({ name, price }: ProductCardProps) {
  return (
    <article className="metric-card">
      <h3>{name}</h3>
      <strong>${Number(price).toFixed(2)}</strong>
    </article>
  );
}
