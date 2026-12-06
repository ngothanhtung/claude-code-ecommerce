/* ============================================================
   Affiliate Dashboard — UI components
   Exports: Icon, NavRail, TopBar, KpiCard, Card, FilterBar,
            TopList, DataTable, StatusChip, Segmented
   ============================================================ */

/* ---- Inline icon set (stroke 24) ---- */
const ICON_PATHS = {
  grid: 'M3 3h7v7H3zM14 3h7v7h-7zM14 14h7v7h-7zM3 14h7v7H3z',
  megaphone: 'M3 11l15-7v16l-15-7zM3 11v4a2 2 0 0 0 2 2h1M9 19l1 3',
  chart: 'M3 3v18h18M8 15v3M13 10v8M18 6v12',
  image: 'M3 3h18v18H3zM8.5 10a1.5 1.5 0 1 0 0-3 1.5 1.5 0 0 0 0 3zM21 15l-5-5L5 21',
  users: 'M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM22 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75',
  layers: 'M12 2l9 5-9 5-9-5zM3 12l9 5 9-5M3 17l9 5 9-5',
  rocket: 'M4.5 16.5c-1.5 1.26-2 5-2 5s3.74-.5 5-2c.71-.84.7-2.13-.09-2.91a2.18 2.18 0 0 0-2.91-.09zM12 15l-3-3a22 22 0 0 1 8-10c2 0 4 2 4 4a22 22 0 0 1-10 8zM9 12H4s.55-3.03 2-4c1.62-1.08 5 0 5 0M12 15v5s3.03-.55 4-2c1.08-1.62 0-5 0-5',
  settings: 'M12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6zM19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-2.82 1.17V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06A1.65 1.65 0 0 0 4.6 15H4.5a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 6 9.4a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06A1.65 1.65 0 0 0 11 4.6V4.5a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 2.82 1.17l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06A1.65 1.65 0 0 0 19.4 11h.1a2 2 0 0 1 0 4z',
  info: 'M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20zM12 16v-4M12 8h.01',
  logout: 'M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4M16 17l5-5-5-5M21 12H9',
  bell: 'M18 8a6 6 0 0 0-12 0c0 7-3 9-3 9h18s-3-2-3-9M13.7 21a2 2 0 0 1-3.4 0',
  calendar: 'M8 2v4M16 2v4M3 10h18M5 4h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z',
  download: 'M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4M7 10l5 5 5-5M12 15V3',
  plus: 'M12 5v14M5 12h14',
  chevron: 'M6 9l6 6 6-6',
  search: 'M11 19a8 8 0 1 0 0-16 8 8 0 0 0 0 16zM21 21l-4.3-4.3',
  filter: 'M22 3H2l8 9.46V19l4 2v-8.54z',
  mouse: 'M9 9l5 12 1.8-5.2L21 14zM7.2 2.2l.8 2.7M3.5 6.5l2.4.8M2.2 13.2l2.7-.8M6.5 18l1.5-2.3',
  badge: 'M12 2l2.4 1.8 3 .2.9 2.9L21 9l-1.7 2.5L21 14l-2.7 2.1-.9 2.9-3 .2L12 21l-2.4-1.8-3-.2-.9-2.9L3 14l1.7-2.5L3 9l2.7-2.1.9-2.9 3-.2zM9 12l2 2 4-4',
  percent: 'M19 5L5 19M7.5 9a2 2 0 1 0 0-4 2 2 0 0 0 0 4zM16.5 19a2 2 0 1 0 0-4 2 2 0 0 0 0 4z',
  wallet: 'M19 7V5a2 2 0 0 0-2-2H5a2 2 0 0 0 0 4h14a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5M16 12h.01',
  zap: 'M13 2L3 14h7l-1 8 10-12h-7z',
  link: 'M10 13a5 5 0 0 0 7 0l3-3a5 5 0 0 0-7-7l-1.5 1.5M14 11a5 5 0 0 0-7 0l-3 3a5 5 0 0 0 7 7l1.5-1.5',
  up: 'M7 17L17 7M7 7h10v10',
  arrowUp: 'M12 19V5M5 12l7-7 7 7',
  arrowDown: 'M12 5v14M5 12l7 7 7-7',
  copy: 'M9 9h11v11H9zM5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1',
  edit: 'M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7M18.5 2.5a2.12 2.12 0 0 1 3 3L12 15l-4 1 1-4z',
  trash: 'M3 6h18M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2M10 11v6M14 11v6',
  more: 'M12 13a1 1 0 1 0 0-2 1 1 0 0 0 0 2zM12 6a1 1 0 1 0 0-2 1 1 0 0 0 0 2zM12 20a1 1 0 1 0 0-2 1 1 0 0 0 0 2z',
  external: 'M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6M15 3h6v6M10 14L21 3',
  qr: 'M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h3v3h-3zM20 14v3M17 20h4M20 20v1',
  check: 'M20 6L9 17l-5-5',
  checkCircle: 'M22 11.08V12a10 10 0 1 1-5.93-9.14M22 4L12 14.01l-3-3',
  x: 'M18 6L6 18M6 6l12 12',
  clock: 'M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20zM12 6v6l4 2',
  eye: 'M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7-10-7-10-7zM12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6z',
  tag: 'M20.59 13.41l-7.17 7.17a2 2 0 0 1-2.83 0L2 12V2h10l8.59 8.59a2 2 0 0 1 0 2.82zM7 7h.01',
  gift: 'M20 12v8a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2v-8M2 7h20v5H2zM12 22V7M12 7H7.5a2.5 2.5 0 0 1 0-5C11 2 12 7 12 7zM12 7h4.5a2.5 2.5 0 0 0 0-5C13 2 12 7 12 7z',
  card: 'M3 5h18a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2zM1 10h22',
  bank: 'M3 21h18M5 21V10M9 21V10M15 21V10M19 21V10M2 9l10-6 10 6z',
  trending: 'M22 7l-9 9-4-4-6 6M22 7h-6M22 7v6',
  sliders: 'M4 21v-7M4 10V3M12 21v-9M12 8V3M20 21v-5M20 12V3M1 14h6M9 8h6M17 16h6',
  file: 'M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8zM14 2v6h6M16 13H8M16 17H8M10 9H8',
  refresh: 'M23 4v6h-6M1 20v-6h6M3.5 9a9 9 0 0 1 14.85-3.36L23 10M1 14l4.64 4.36A9 9 0 0 0 20.5 15',
  pause: 'M6 4h4v16H6zM14 4h4v16h-4z',
  play: 'M5 3l14 9-14 9V3z',
  sparkle: 'M12 3l1.9 5.8L20 10l-6.1 1.2L12 17l-1.9-5.8L4 10l6.1-1.2zM19 3v4M21 5h-4',
  star: 'M12 2l2.9 6.3 6.6.6-5 4.4 1.5 6.5L12 16.9 6 19.8l1.5-6.5-5-4.4 6.6-.6z',
  pkg: 'M21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16zM3.27 7L12 12l8.73-5M12 22V12',
  globe: 'M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20zM2 12h20M12 2a15 15 0 0 1 0 20 15 15 0 0 1 0-20z',
  send: 'M22 2L11 13M22 2l-7 20-4-9-9-4z',
};

/* Map internal icon names → Lucide icon names (pinned lucide@0.453.0) */
const LUCIDE_MAP = {
  grid: 'LayoutGrid', megaphone: 'Megaphone', chart: 'ChartLine', image: 'Image',
  users: 'Users', layers: 'Layers3', rocket: 'Rocket', settings: 'Settings',
  info: 'LifeBuoy', logout: 'LogOut', bell: 'Bell', calendar: 'CalendarDays',
  download: 'Download', plus: 'Plus', chevron: 'ChevronDown', search: 'Search',
  filter: 'Filter', mouse: 'MousePointerClick', 'mouse-pointer-click': 'MousePointerClick',
  badge: 'BadgeCheck', 'badge-check': 'BadgeCheck', percent: 'Percent', wallet: 'Wallet',
  zap: 'Zap', link: 'Link2', up: 'ArrowUpRight', arrowUp: 'ArrowUp', arrowDown: 'ArrowDown',
  copy: 'Copy', edit: 'SquarePen', trash: 'Trash2', more: 'EllipsisVertical',
  external: 'ExternalLink', qr: 'QrCode', check: 'Check', checkCircle: 'CircleCheck',
  x: 'X', clock: 'Clock', eye: 'Eye', tag: 'Tag', gift: 'Gift', card: 'CreditCard',
  bank: 'Landmark', trending: 'TrendingUp', sliders: 'SlidersHorizontal', file: 'FileText',
  refresh: 'RefreshCw', pause: 'Pause', play: 'Play', sparkle: 'Sparkles', star: 'Star',
  pkg: 'Package', globe: 'Globe', send: 'Send',
};

const _ATTR_FIX = {
  'fill-rule': 'fillRule', 'clip-rule': 'clipRule', 'stroke-width': 'strokeWidth',
  'stroke-linecap': 'strokeLinecap', 'stroke-linejoin': 'strokeLinejoin',
  'stroke-dasharray': 'strokeDasharray',
};
function _normAttrs(attrs) {
  const out = {};
  for (const k in attrs) { out[_ATTR_FIX[k] || k] = attrs[k]; }
  return out;
}

/* Extract the inner element tuples from a Lucide icon node.
   Handles both ["svg", attrs, [children]] and [[tag,attrs],...] shapes. */
function _lucideChildren(node) {
  if (!Array.isArray(node) || node.length === 0) return null;
  if (typeof node[0] === 'string') {
    // ["svg", attrs, childrenArray]
    return Array.isArray(node[2]) ? node[2] : null;
  }
  // already an array of [tag, attrs] tuples
  return node;
}

function Icon({ name, size = 18, color = 'currentColor', strokeWidth = 1.9, style }) {
  const root = (typeof window !== 'undefined' && window.lucide) || null;
  const lib = root ? (root.icons || root) : null;
  const lname = LUCIDE_MAP[name];
  const children = _lucideChildren(lib && lname ? lib[lname] : null);

  if (children) {
    return (
      <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color}
        strokeWidth={strokeWidth} strokeLinecap="round" strokeLinejoin="round" style={style}>
        {children.map((child, i) => React.createElement(child[0], { key: i, ..._normAttrs(child[1] || {}) }))}
      </svg>
    );
  }

  // fallback to inline path set
  const d = ICON_PATHS[name];
  if (!d) return null;
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke={color}
      strokeWidth={strokeWidth} strokeLinecap="round" strokeLinejoin="round" style={style}>
      {d.split('M').filter(Boolean).map((seg, i) => <path key={i} d={'M' + seg} />)}
    </svg>
  );
}

/* ---- Brand mark (Medusa-style M) ---- */
function LogoMark({ size = 32 }) {
  return (
    <svg width={size * 150 / 120} height={size} viewBox="0 0 150 120" fill="none">
      <defs>
        <linearGradient id="affLogoV" x1="34" y1="40" x2="74" y2="98" gradientUnits="userSpaceOnUse">
          <stop stopColor="#BC8DFF" /><stop offset="1" stopColor="#6A1FE0" />
        </linearGradient>
        <linearGradient id="affLogoO" x1="72" y1="40" x2="116" y2="98" gradientUnits="userSpaceOnUse">
          <stop stopColor="#E96FA0" /><stop offset="0.55" stopColor="#F47A5A" /><stop offset="1" stopColor="#FF9B5E" />
        </linearGradient>
      </defs>
      <path d="M34 98 L57 40 L74 98" stroke="url(#affLogoV)" strokeWidth="22" strokeLinecap="round" strokeLinejoin="round" />
      <path d="M72 98 L95 40 L116 98" stroke="url(#affLogoO)" strokeWidth="22" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

/* ---- Segmented control (role switch / range) ---- */
function Segmented({ options, value, onChange, small }) {
  return (
    <div className={'segmented' + (small ? ' sm' : '')}>
      {options.map((o) => (
        <button key={o} className={'seg-item' + (o === value ? ' on' : '')} onClick={() => onChange(o)}>{o}</button>
      ))}
    </div>
  );
}

/* ---- Dropdown (filters) ---- */
function Dropdown({ icon, options, value, onChange }) {
  const [open, setOpen] = React.useState(false);
  const ref = React.useRef(null);
  React.useEffect(() => {
    const h = (e) => { if (ref.current && !ref.current.contains(e.target)) setOpen(false); };
    document.addEventListener('mousedown', h);
    return () => document.removeEventListener('mousedown', h);
  }, []);
  return (
    <div className="dropdown" ref={ref}>
      <button className="dd-btn" onClick={() => setOpen(!open)}>
        {icon && <Icon name={icon} size={15} color="rgba(255,255,255,0.55)" />}
        <span>{value}</span>
        <Icon name="chevron" size={14} color="rgba(255,255,255,0.45)" style={{ transform: open ? 'rotate(180deg)' : 'none', transition: '.2s' }} />
      </button>
      {open && (
        <div className="dd-menu">
          {options.map((o) => (
            <button key={o} className={'dd-opt' + (o === value ? ' on' : '')} onClick={() => { onChange(o); setOpen(false); }}>{o}</button>
          ))}
        </div>
      )}
    </div>
  );
}

/* ---- Card shell ---- */
function Card({ title, sub, right, children, pad = 22, style, className }) {
  return (
    <div className={'card' + (className ? ' ' + className : '')} style={{ padding: pad, ...style }}>
      {(title || right) && (
        <div style={{ display: 'flex', alignItems: 'flex-start', justifyContent: 'space-between', marginBottom: 16, gap: 12 }}>
          <div>
            {title && <h3 className="card-title">{title}</h3>}
            {sub && <p className="card-sub">{sub}</p>}
          </div>
          {right}
        </div>
      )}
      {children}
    </div>
  );
}

/* ---- KPI card ---- */
function KpiCard({ kpi, idx }) {
  const up = kpi.delta >= 0;
  const accent = kpi.accent === 'violet' ? '#A68BFF' : kpi.accent === 'green' ? '#34d399' : '#fff';
  return (
    <div className="kpi-card">
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 16 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          <span className="kpi-icon"><Icon name={kpi.icon} size={17} color="#C9B6FF" /></span>
          <span className="kpi-label">{kpi.label}</span>
        </div>
        <Sparkline up={up} seed={idx + 2} />
      </div>
      <div style={{ display: 'flex', alignItems: 'flex-end', justifyContent: 'space-between', gap: 8 }}>
        <span className="kpi-value" style={{ color: accent }}>{kpi.value}</span>
        <span className={'kpi-delta ' + (up ? 'pos' : 'neg')}>
          <Icon name={up ? 'arrowUp' : 'arrowDown'} size={13} />
          {Math.abs(kpi.delta).toLocaleString('vi-VN')}%
        </span>
      </div>
      <p className="kpi-foot">{kpi.sub}</p>
    </div>
  );
}

/* ---- Top list ---- */
function TopList({ items }) {
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
      {items.map((it, i) => (
        <div key={i} className="top-row">
          <span className="top-rank">{i + 1}</span>
          <Avatar initials={it.avatar} size={36} />
          <div style={{ flex: 1, minWidth: 0 }}>
            <div className="top-name">{it.name}</div>
            <div className="top-meta">{it.meta}</div>
          </div>
          <div style={{ textAlign: 'right' }}>
            <div className="top-value">{it.value}</div>
            <div className="top-bar"><span style={{ width: it.pct + '%' }}></span></div>
          </div>
        </div>
      ))}
    </div>
  );
}

/* ---- Platform pill ---- */
function PlatformPill({ name }) {
  const colors = { Shopee: '#FF9B5E', Lazada: '#5E00FF', Tiki: '#81B1FF', Accesstrade: '#A68BFF' };
  const c = colors[name] || '#A68BFF';
  return <span className="plat-pill" style={{ color: c, borderColor: c + '55' }}>{name}</span>;
}

/* ---- Shared page helpers ---- */
function PageTop({ title, sub, actions }) {
  return (
    <header className="topbar">
      <div>
        <h1 className="page-title">{title}</h1>
        <p className="page-sub">{sub}</p>
      </div>
      <div className="topbar-right">{actions}</div>
    </header>
  );
}

function ProgressBar({ pct, color = 'var(--accent)', height = 6 }) {
  return (
    <div className="pbar" style={{ height }}>
      <span style={{ width: Math.min(100, pct) + '%', background: `linear-gradient(90deg, ${color}, ${color}bb)` }}></span>
    </div>
  );
}

function StatTile({ icon, label, value, accent = '#fff', sub, deltaLabel }) {
  return (
    <div className="kpi-card">
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 14 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          <span className="kpi-icon"><Icon name={icon} size={17} color="#C9B6FF" /></span>
          <span className="kpi-label">{label}</span>
        </div>
        {deltaLabel && <span className="kpi-delta pos" style={{ background: 'rgba(255,255,255,0.06)', color: 'rgba(255,255,255,0.6)' }}>{deltaLabel}</span>}
      </div>
      <div className="kpi-value" style={{ color: accent }}>{value}</div>
      {sub && <p className="kpi-foot">{sub}</p>}
    </div>
  );
}

function TierBadge({ tier }) {
  const colors = (window.AFFP && window.AFFP.tiers) || {};
  const c = colors[tier] || '#A68BFF';
  return <span className="tier-badge" style={{ color: c, borderColor: c + '55', background: c + '14' }}>
    <span style={{ width: 6, height: 6, borderRadius: 99, background: c }}></span>{tier}
  </span>;
}

function CatPill({ name }) {
  return <span className="cat-pill">{name}</span>;
}

function RowMenu() {
  return <button className="row-menu"><Icon name="more" size={16} color="rgba(255,255,255,0.45)" /></button>;
}

Object.assign(window, {
  Icon, LogoMark, Segmented, Dropdown, Card, KpiCard, TopList, PlatformPill,
  PageTop, ProgressBar, StatTile, TierBadge, CatPill, RowMenu,
});
