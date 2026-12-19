import { useEffect, useState } from "react";
import { me, login, logout } from "./api/authApi";
import Dashboard from "./pages/Dashboard";
import POS from "./pages/POS";
import Products from "./pages/Products";
import Categories from "./pages/Categories";
import Inventory from "./pages/Inventory";
import Sales from "./pages/Sales";
import Payments from "./pages/Payments";
import Reports from "./pages/Reports";
import Stores from "./pages/Stores";
import Hardware from "./pages/Hardware";
import Users from "./pages/Users";
import Settings from "./pages/Settings";
import Icon from "./components/Icon";
import { apiClient } from "./api/axios";

const pages = [
  "Dashboard",
  "Point of Sale",
  "Products",
  "Categories",
  "Inventory",
  "Sales",
  "Payments",
  "Reports",
  "Stores",
  "Hardware",
  "Users",
  "Settings",
] as const;
type Page = (typeof pages)[number];
type Session = { displayName?: string; username?: string; role?: string };
type NavIcon =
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
  | "settings";
const navIcons: Record<Page, NavIcon> = {
  Dashboard: "grid",
  "Point of Sale": "cart",
  Products: "box",
  Categories: "layers",
  Inventory: "warehouse",
  Sales: "receipt",
  Payments: "credit",
  Reports: "chart",
  Stores: "store",
  Hardware: "devices",
  Users: "users",
  Settings: "settings",
};
const navGroups: { label: string; items: Page[] }[] = [
  { label: "OVERVIEW", items: ["Dashboard"] },
  {
    label: "MANAGE",
    items: ["Point of Sale", "Products", "Categories", "Inventory"],
  },
  { label: "INSIGHTS", items: ["Sales", "Reports"] },
  {
    label: "ADMINISTRATION",
    items: ["Stores", "Hardware", "Users", "Payments", "Settings"],
  },
];

export default function App() {
  const [session, setSession] = useState<Session | null>(null);
  const [checking, setChecking] = useState(true);
  const [page, setPage] = useState<Page>("Dashboard");
  const [loginError, setLoginError] = useState("");
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [notificationsOpen, setNotificationsOpen] = useState(false);
  const [stores, setStores] = useState<any[]>([]);
  const [lowStockCount, setLowStockCount] = useState(0);

  useEffect(() => {
    if (!session || !["Admin", "Manager"].includes(session.role || "")) return;
    apiClient.get("/api/stores").then((response) => setStores(response.data)).catch(() => setStores([]));
    apiClient.get("/api/reports/low-stock").then((response) => {
      const products = response.data as { productId: number }[];
      setLowStockCount(new Set(products.map((product) => product.productId)).size);
    }).catch(() => setLowStockCount(0));
  }, [session]);

  useEffect(() => {
    if (!localStorage.getItem("smartpos-token")) {
      setChecking(false);
      return;
    }
    me()
      .then(setSession)
      .catch(() => localStorage.removeItem("smartpos-token"))
      .finally(() => setChecking(false));
  }, []);

  useEffect(() => {
    function handleUnauthorized() {
      setSession(null);
      setLoginError("Your session expired. Please sign in again.");
    }
    window.addEventListener("smartpos:unauthorized", handleUnauthorized);
    return () => window.removeEventListener("smartpos:unauthorized", handleUnauthorized);
  }, []);

  async function signIn(username: string, password: string) {
    setLoginError("");
    try {
      const response = await login(username, password);
      localStorage.setItem("smartpos-token", response.token);
      setSession(response.user);
    } catch (error) {
      setLoginError(error instanceof Error ? error.message : "Sign-in failed");
    }
  }
  async function signOut() {
    await logout().catch(() => undefined);
    localStorage.removeItem("smartpos-token");
    setSession(null);
  }
  if (checking)
    return (
      <main className="auth-page">
        <div className="loading-mark">S</div>
      </main>
    );
  if (!session) return <LoginPage onLogin={signIn} error={loginError} />;

  const allowed = allowedPages(session.role);
  const activePage = allowed.includes(page) ? page : allowed[0];
  function navigate(nextPage: Page) {
    setPage(nextPage);
    setSidebarOpen(false);
  }

  return (
    <div className={`app-shell ${sidebarOpen ? "sidebar-is-open" : ""}`}>
      <button
        className="sidebar-scrim"
        aria-label="Close navigation"
        onClick={() => setSidebarOpen(false)}
      />
      <aside className="sidebar">
        <div className="brand">
          <span className="brand-icon">s</span>
          <span>
            smart<span>pos</span>
          </span>
          <span className="brand-plan">RETAIL</span>
        </div>
        <button className="store-switch">
          <span className="store-symbol">
            <Icon name="store" size={17} />
          </span>
          <span>
            <b>{stores[0]?.name || "Store"}</b>
            <small>{stores[0]?.address || "Store location"}</small>
          </span>
          <span className="chevron">⌄</span>
        </button>
        <nav>
          {navGroups.map((group) => {
            const items = group.items.filter((item) => allowed.includes(item));
            return (
              items.length > 0 && (
                <div className="nav-group" key={group.label}>
                  <div className="nav-label">{group.label}</div>
                  {items.map((item) => (
                    <button
                      key={item}
                      className={activePage === item ? "nav-active" : ""}
                      onClick={() => navigate(item)}
                    >
                      <Icon name={navIcons[item]} size={17} />
                      <span>{item}</span>
                      {item === "Inventory" && (
                        <span className="nav-count">{lowStockCount}</span>
                      )}
                    </button>
                  ))}
                </div>
              )
            );
          })}
        </nav>
        <div className="sidebar-promo">
          <span className="promo-icon">
            <Icon name="sparkle" size={17} />
          </span>
          <b>Need a hand?</b>
          <p>Visit our help center to get the most out of SmartPOS.</p>
          <button>
            Explore help center <Icon name="arrow" size={13} />
          </button>
        </div>
        <div className="sidebar-user">
          <div className="avatar">
            {(session.displayName || "U").slice(0, 1).toUpperCase()}
          </div>
          <div className="user-meta">
            <b>{session.displayName || "Store manager"}</b>
            <small>{session.role || "Administrator"}</small>
          </div>
          <button title="Sign out" onClick={signOut} className="logout-icon">
            <Icon name="more" />
          </button>
        </div>
      </aside>
      <main className="main-area">
        <header className="topbar">
          <button
            className="mobile-menu icon-button"
            aria-label="Open navigation"
            onClick={() => setSidebarOpen(true)}
          >
            <Icon name="menu" />
          </button>
          <div className="breadcrumbs">
            Pages <span>/</span> <b>{activePage}</b>
          </div>
          <div className="top-actions">
            <label className="global-search">
              <Icon name="search" size={17} />
              <input placeholder="Search anything..." />
              <kbd>⌘ K</kbd>
            </label>
            <span className="top-divider" />
            <div className="notification-wrap">
              <button
                className="icon-button notification-button"
                aria-label="Notifications"
                onClick={() => setNotificationsOpen(!notificationsOpen)}
              >
                <Icon name="bell" size={19} />
                <i />
              </button>
              {notificationsOpen && (
                <div className="notification-popover">
                  <b>Notifications</b>
                  {lowStockCount > 0
                    ? <p><span className="notification-dot" />{lowStockCount} products are below their reorder level.</p>
                    : <p>No products are currently below their reorder level.</p>}
                </div>
              )}
            </div>
            <span className="top-divider profile-divider" />
            <button className="header-profile">
              <span className="avatar header-avatar">
                {(session.displayName || "U").slice(0, 1).toUpperCase()}
              </span>
              <span>
                <b>{session.displayName || "Store manager"}</b>
                <small>{session.role || "Administrator"}</small>
              </span>
              <span className="chevron">⌄</span>
            </button>
          </div>
        </header>
        <div className="page-content">
          {activePage !== "Dashboard" && activePage !== "Point of Sale" && (
            <div className="page-heading">
              <div>
                <span className="eyebrow">
                  SMARTPOS / {activePage.toUpperCase()}
                </span>
                <h1>{activePage}</h1>
              </div>
            </div>
          )}
          {activePage === "Dashboard" && (
            <Dashboard
              onNavigate={navigate}
              displayName={session.displayName}
            />
          )}
          {activePage === "Point of Sale" && <POS session={session} />}
          {activePage === "Products" && <Products />}
          {activePage === "Categories" && <Categories />}
          {activePage === "Inventory" && <Inventory />}
          {activePage === "Sales" && <Sales />}
          {activePage === "Payments" && <Payments onNavigate={navigate} />}
          {activePage === "Reports" && <Reports />}
          {activePage === "Stores" && <Stores />}
          {activePage === "Hardware" && <Hardware />}
          {activePage === "Users" && <Users />}
          {activePage === "Settings" && <Settings session={session} />}
        </div>
      </main>
    </div>
  );
}

function allowedPages(role?: string): Page[] {
  if (role === "Admin" || role === "Manager") return [...pages];
  if (role === "Cashier")
    return ["Point of Sale", "Sales", "Payments", "Settings"];
  if (role === "InventoryStaff")
    return ["Products", "Categories", "Inventory", "Settings"];
  return ["Settings"];
}

function LoginPage({
  onLogin,
  error,
}: {
  onLogin: (username: string, password: string) => void;
  error: string;
}) {
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  return (
    <main className="login-shell">
      <section className="login-panel">
        <form
          className="login-card"
          onSubmit={(event) => {
            event.preventDefault();
            onLogin(username, password);
          }}
        >
          <div className="brand">
            <span className="brand-icon">s</span>
            <span>
              smart<span>pos</span>
            </span>
          </div>
          <span className="eyebrow">WELCOME BACK</span>
          <h2>Sign in to SmartPOS</h2>
          <p className="muted">Manage your store, all in one place.</p>
          <label>
            Username
            <input
              value={username}
              onChange={(event) => setUsername(event.target.value)}
              required
            />
          </label>
          <label>
            Password
            <input
              type="password"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              required
            />
          </label>
          {error && <p className="error">{error}</p>}
          <button className="primary full">Sign in</button>
          <p className="login-note">Secure access to your retail workspace</p>
        </form>
      </section>
    </main>
  );
}
