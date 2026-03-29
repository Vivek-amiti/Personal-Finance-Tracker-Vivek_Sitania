import { NavLink, Outlet, useNavigate } from "react-router-dom";
import { useAuth } from "../auth/useAuth";

const links = [
  { to: "/", label: "Dashboard" },
  { to: "/transactions", label: "Transactions" },
  { to: "/budgets", label: "Budgets" },
  { to: "/goals", label: "Goals" },
  { to: "/reports", label: "Reports" },
  { to: "/insights", label: "Insights" },
  { to: "/rules", label: "Rules" },
  { to: "/recurring", label: "Recurring" },
  { to: "/accounts", label: "Accounts" },
  { to: "/shared-accounts", label: "Shared" },
  { to: "/categories", label: "Categories" },
  { to: "/settings", label: "Settings" },
];

export function AppShell() {
  const navigate = useNavigate();
  const { logout } = useAuth();

  return (
    <div className="layout">
      <aside className="sidebar">
        <div className="brand">Personal Finance Tracker</div>
        <nav>
          {links.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              end={link.to === "/"}
              className={({ isActive }) => `nav-link${isActive ? " active" : ""}`}
            >
              {link.label}
            </NavLink>
          ))}
        </nav>
      </aside>

      <div className="main-column">
        <header className="topbar">
          <input
            className="search-input"
            placeholder="Search transactions, merchants, notes..."
            aria-label="Search"
          />
          <div style={{ display: "flex", gap: 8 }}>
            <button
              type="button"
              className="primary-btn"
              onClick={() => {
                navigate("/transactions");
              }}
            >
              Add Transaction
            </button>
            <button
              type="button"
              className="primary-btn"
              style={{ backgroundColor: "#153865" }}
              onClick={() => {
                logout();
                navigate("/login");
              }}
            >
              Logout
            </button>
          </div>
        </header>
        <main className="content">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
