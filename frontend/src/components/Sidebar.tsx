interface SidebarProps {
  pages: string[];
  activePage: string;
  onNavigate: (page: string) => void;
}

export default function Sidebar({
  pages,
  activePage,
  onNavigate,
}: SidebarProps) {
  return (
    <aside className="sidebar">
      <div className="brand">
        <span className="brand-icon">S</span>
        <span>smartpos</span>
      </div>
      <nav>
        {pages.map((page) => (
          <button
            key={page}
            className={activePage === page ? "nav-active" : ""}
            onClick={() => onNavigate(page)}
          >
            {page}
          </button>
        ))}
      </nav>
    </aside>
  );
}
