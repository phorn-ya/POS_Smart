interface NavbarProps {
  title: string;
  onMenu?: () => void;
}

export default function Navbar({ title, onMenu }: NavbarProps) {
  return (
    <header className="topbar">
      {onMenu && (
        <button className="mobile-menu" onClick={onMenu}>
          ☰
        </button>
      )}
      <div className="breadcrumbs">
        Workspace <span>/</span> <b>{title}</b>
      </div>
    </header>
  );
}
