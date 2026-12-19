import type { SVGProps } from "react";

type IconName =
  | "grid"
  | "cart"
  | "box"
  | "layers"
  | "warehouse"
  | "receipt"
  | "credit"
  | "chart"
  | "store"
  | "devices"
  | "users"
  | "settings"
  | "bell"
  | "search"
  | "chevron"
  | "arrow"
  | "plus"
  | "download"
  | "calendar"
  | "more"
  | "clock"
  | "menu"
  | "close"
  | "sparkle"
  | "trend"
  | "package";

const paths: Record<IconName, string> = {
  grid: "M3 3h7v7H3zM14 3h7v7h-7zM14 14h7v7h-7zM3 14h7v7H3z",
  cart: "M3 3h2l2.4 11.2a2 2 0 0 0 2 1.6h8.9a2 2 0 0 0 1.9-1.5L22 8H6M10 20a1 1 0 1 0 0 .01M18 20a1 1 0 1 0 0 .01",
  box: "m12 3 9 5-9 5-9-5 9-5ZM3 8v9l9 5 9-5V8M12 13v9M7.5 5.5l9 5",
  layers: "m12 3 9 5-9 5-9-5 9-5ZM3 12l9 5 9-5M3 16l9 5 9-5",
  warehouse:
    "M3 10 12 4l9 6v10h-6v-6H9v6H3zM9 20v-6h6v6M8 10h.01M12 10h.01M16 10h.01",
  receipt: "M5 3h14v18l-3-2-4 2-4-2-3 2zM8 8h8M8 12h8M8 16h4",
  credit: "M3 6h18v13H3zM3 10h18M7 15h3",
  chart: "M3 3v18h18M7 14l4-4 4 3 6-7",
  store: "M3 10h18M5 10v10h14V10M3 10l2-6h14l2 6M9 20v-6h6v6",
  devices: "M4 5h16v12H4zM2 21h20M9 17v4M15 17v4",
  users:
    "M16 21v-2a4 4 0 0 0-4-4H7a4 4 0 0 0-4 4v2M9.5 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8ZM20 8v6M23 11h-6",
  settings:
    "M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8ZM19.4 15a1.7 1.7 0 0 0 .3 1.9l.1.1-1.6 2.8-.2-.1a1.7 1.7 0 0 0-1.8.3l-.1.1h-3.2l-.1-.2a1.7 1.7 0 0 0-1.5-1h-.2l-.2.1-2.8-1.6.1-.2a1.7 1.7 0 0 0-.3-1.8l-.1-.1v-3.2l.2-.1a1.7 1.7 0 0 0 1-1.5v-.2l-.1-.2 1.6-2.8.2.1a1.7 1.7 0 0 0 1.8-.3l.1-.1h3.2l.1.2a1.7 1.7 0 0 0 1.5 1h.2l.2-.1 2.8 1.6-.1.2a1.7 1.7 0 0 0 .3 1.8l.1.1v3.2Z",
  bell: "M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M10 21h4",
  search: "m20 20-4.5-4.5M18 10.5a7.5 7.5 0 1 1-15 0 7.5 7.5 0 0 1 15 0Z",
  chevron: "m9 18 6-6-6-6",
  arrow: "M7 17 17 7M7 7h10v10",
  plus: "M12 5v14M5 12h14",
  download: "M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4M7 10l5 5 5-5M12 15V3",
  calendar: "M8 2v4M16 2v4M3 10h18M5 4h14a2 2 0 0 1 2 2v14H3V6a2 2 0 0 1 2-2Z",
  more: "M5 12h.01M12 12h.01M19 12h.01",
  clock: "M12 8v4l3 2M22 12a10 10 0 1 1-20 0 10 10 0 0 1 20 0Z",
  menu: "M4 6h16M4 12h16M4 18h16",
  close: "M18 6 6 18M6 6l12 12",
  sparkle:
    "m12 3 1.9 5.8L20 11l-6.1 2.2L12 19l-1.9-5.8L4 11l6.1-2.2L12 3ZM19 14l1.1 2.9L23 18l-2.9 1.1L19 22l-1.1-2.9L15 18l2.9-1.1L19 14Z",
  trend: "m3 17 6-6 4 4 8-8M15 7h6v6",
  package: "m12 3 9 5-9 5-9-5 9-5ZM3 8v9l9 5 9-5V8",
};

export default function Icon({
  name,
  size = 18,
  ...props
}: SVGProps<SVGSVGElement> & { name: IconName; size?: number }) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.7"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      {...props}
    >
      <path d={paths[name]} />
    </svg>
  );
}
