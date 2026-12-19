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

export default function App() {
  const [session, setSession] = useState<Session | null>(null);
  const [checking, setChecking] = useState(true);
  const [page, setPage] = useState<Page>("Dashboard");
  const [loginError, setLoginError] = useState("");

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

  if (checking) return <main className="auth-page"><div className="loading-mark">S</div></main>;
  if (!session) return <LoginPage onLogin={signIn} error={loginError} />;

  const allowed = allowedPages(session.role);
  const activePage = allowed.includes(page) ? page : allowed[0];

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand"><span className="brand-icon">S</span><span>smartpos</span></div>
        <nav>
          {allowed.map((item) => (
            <button key={item} className={activePage === item ? "nav-active" : ""} onClick={() => setPage(item)}>
              {item}
            </button>
          ))}
        </nav>
        <div className="sidebar-user">
          <div className="avatar">{(session.displayName || "U").slice(0, 1).toUpperCase()}</div>
          <div className="user-meta"><b>{session.displayName}</b><small>{session.role}</small></div>
          <button title="Sign out" onClick={signOut} className="logout-icon">↪</button>
        </div>
      </aside>
      <main className="main-area">
        <header className="topbar"><div className="breadcrumbs">Workspace <span>/</span> <b>{activePage}</b></div></header>
        <div className="page-content">
          <div className="page-heading"><div><span className="eyebrow">SMARTPOS / {activePage.toUpperCase()}</span><h1>{activePage}</h1></div></div>
          {activePage === "Dashboard" && <Dashboard />}
          {activePage === "Point of Sale" && <POS session={session} />}
          {activePage === "Products" && <Products />}
          {activePage === "Categories" && <Categories />}
          {activePage === "Inventory" && <Inventory />}
          {activePage === "Sales" && <Sales />}
          {activePage === "Payments" && <Payments />}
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
  if (role === "Cashier") return ["Point of Sale", "Sales", "Payments", "Settings"];
  if (role === "Inventory Staff") return ["Products", "Categories", "Inventory", "Settings"];
  return ["Settings"];
}

function LoginPage({ onLogin, error }: { onLogin: (username: string, password: string) => void; error: string }) {
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  return (
    <main className="login-shell">
      <section className="login-panel">
        <form className="login-card" onSubmit={(event) => { event.preventDefault(); onLogin(username, password); }}>
          <h2>Sign in to SmartPOS</h2>
          <label>Username<input value={username} onChange={(event) => setUsername(event.target.value)} required /></label>
          <label>Password<input type="password" value={password} onChange={(event) => setPassword(event.target.value)} required /></label>
          {error && <p className="error">{error}</p>}
          <button className="primary full">Sign in</button>
        </form>
      </section>
    </main>
  );
}
