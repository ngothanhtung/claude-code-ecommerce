/* ============================================================
   App Sidebar — left navigation rail
   Props:
     active     : string — page key đang active (vd 'overview')
     onNavigate : (page) => void — callback khi chọn menu
   Trạng thái mở/thu gọn được lưu trong localStorage ('aff_nav_collapsed').
   Phụ thuộc: Icon, LogoMark (components.jsx — load sau file này vẫn ổn
   vì chỉ gọi lúc render).
   ============================================================ */
const NAV_ITEMS = [
  { icon: 'grid', label: 'Tổng quan', page: 'overview' },
  { icon: 'megaphone', label: 'Chiến dịch', page: 'campaigns' },
  { icon: 'chart', label: 'Báo cáo', page: 'reports' },
  { icon: 'link', label: 'Quản lý link', page: 'links' },
  { icon: 'users', label: 'Cộng tác viên', page: 'ctv' },
  { icon: 'layers', label: 'Sản phẩm', page: 'products' },
  { icon: 'rocket', label: 'Payout', page: 'payout' },
];

const NAV_FOOT_ITEMS = [
  { icon: 'settings', label: 'Cài đặt', page: 'settings' },
  { icon: 'info', label: 'Trợ giúp', page: 'help' },
  { icon: 'logout', label: 'Đăng xuất' },
];

function NavRail({ active = 'overview', onNavigate }) {
  const [collapsed, setCollapsed] = React.useState(() => {
    try { return localStorage.getItem('aff_nav_collapsed') === '1'; } catch (e) { return false; }
  });
  const [hover, setHover] = React.useState(null);

  const toggle = () => {
    setCollapsed((c) => {
      const next = !c;
      try { localStorage.setItem('aff_nav_collapsed', next ? '1' : '0'); } catch (e) {}
      return next;
    });
  };

  const btn = (it, i) => (
    <div key={i} style={{ position: 'relative' }}
      onMouseEnter={() => setHover(it.label)} onMouseLeave={() => setHover(null)}>
      <button className={'nav-btn' + (it.page === active ? ' active' : '')}
        onClick={() => it.page && onNavigate && onNavigate(it.page)}>
        <span className="nav-ico"><Icon name={it.icon} size={20} /></span>
        <span className="nav-label">{it.label}</span>
      </button>
      {collapsed && hover === it.label && (
        <div className="nav-tip">{it.label}</div>
      )}
    </div>
  );

  return (
    <aside className={'nav-rail' + (collapsed ? ' collapsed' : '')}>
      <div className="nav-head">
        <div className="nav-logo"><LogoMark size={32} /></div>
        <span className="nav-brand">Affiliate</span>
        <button className="nav-collapse" onClick={toggle}
          title={collapsed ? 'Mở rộng' : 'Thu gọn'} aria-label="Đóng/mở thanh điều hướng">
          <Icon name="chevron" size={18} />
        </button>
      </div>
      <nav className="nav-group" style={{ marginTop: 6 }}>
        {NAV_ITEMS.map((it, i) => btn(it, i))}
      </nav>
      <div className="nav-group" style={{ marginTop: 'auto' }}>
        {NAV_FOOT_ITEMS.map((it, i) => btn(it, i))}
      </div>
    </aside>
  );
}

window.NavRail = NavRail;
