/* ============================================================
   Affiliate Dashboard — main App + router
   ============================================================ */
const { useState, useMemo } = React;

const TWEAK_DEFAULTS = /*EDITMODE-BEGIN*/{
  "accent": "#5E00FF",
  "headline": "Tổng quan Affiliate",
  "density": "regular",
  "showGlow": true,
  "cornerStyle": "rounded",
  "contentWidth": "full"
}/*EDITMODE-END*/;

/* ---- shared top-bar action cluster ---- */
function TopActions({ role, setRole, children }) {
  return (
    <React.Fragment>
      <Segmented options={['Quản trị', 'Cộng tác viên']} value={role === 'admin' ? 'Quản trị' : 'Cộng tác viên'}
        onChange={(v) => setRole(v === 'Quản trị' ? 'admin' : 'ctv')} />
      <button className="icon-btn"><Icon name="bell" size={18} color="rgba(255,255,255,0.7)" /><span className="dot" /></button>
      {children}
    </React.Fragment>
  );
}

/* ---- Overview (original dashboard) ---- */
function DataTable({ role, clicks, conversions }) {
  const [tab, setTab] = useState('conversions');
  const [q, setQ] = useState('');

  const convFiltered = conversions.filter((c) =>
    [c.product, c.ctv, c.slug, c.platform].join(' ').toLowerCase().includes(q.toLowerCase()));
  const clickFiltered = clicks.filter((c) =>
    [c.slug, c.ctv, c.platform, c.ref].join(' ').toLowerCase().includes(q.toLowerCase()));

  return (
    <Card pad={0} className="table-card">
      <div className="table-head">
        <div style={{ display: 'flex', alignItems: 'center', gap: 18 }}>
          <h3 className="card-title" style={{ marginRight: 4 }}>Dữ liệu chi tiết</h3>
          <div className="tabs">
            <button className={'tab' + (tab === 'conversions' ? ' on' : '')} onClick={() => setTab('conversions')}>
              Conversion <span className="tab-count">{convFiltered.length}</span>
            </button>
            <button className={'tab' + (tab === 'clicks' ? ' on' : '')} onClick={() => setTab('clicks')}>
              Click <span className="tab-count">{clickFiltered.length}</span>
            </button>
          </div>
        </div>
        <div className="table-search">
          <Icon name="search" size={15} color="rgba(255,255,255,0.4)" />
          <input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Tìm sản phẩm, link, CTV..." />
        </div>
      </div>

      <div className="table-scroll">
        {tab === 'conversions' ? (
          <table className="dt">
            <thead>
              <tr>
                <th>Ngày</th><th>Link</th>{role === 'admin' && <th>CTV</th>}
                <th>Sản phẩm</th><th>Nền tảng</th><th className="num">Giá trị đơn</th>
                <th className="num">Hoa hồng</th><th>Trạng thái</th>
              </tr>
            </thead>
            <tbody>
              {convFiltered.map((c, i) => (
                <tr key={i}>
                  <td className="dim">{c.date}</td>
                  <td><code className="slug">{c.slug}</code></td>
                  {role === 'admin' && <td>{c.ctv}</td>}
                  <td className="strong">{c.product}</td>
                  <td><PlatformPill name={c.platform} /></td>
                  <td className="num dim">{c.order}</td>
                  <td className="num strong" style={{ color: '#A68BFF' }}>{c.comm}</td>
                  <td><StatusChip status={c.status} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : (
          <table className="dt">
            <thead>
              <tr>
                <th>Thời gian</th><th>Link</th>{role === 'admin' && <th>CTV</th>}
                <th>Nền tảng</th><th>Nguồn</th><th>Thiết bị</th><th>OS</th><th>Trình duyệt</th><th>QG</th>
              </tr>
            </thead>
            <tbody>
              {clickFiltered.map((c, i) => (
                <tr key={i}>
                  <td className="dim">{c.time}</td>
                  <td><code className="slug">{c.slug}</code></td>
                  {role === 'admin' && <td>{c.ctv}</td>}
                  <td><PlatformPill name={c.platform} /></td>
                  <td className="dim">{c.ref}</td>
                  <td className="strong">{c.device}</td>
                  <td className="dim">{c.os}</td>
                  <td className="dim">{c.browser}</td>
                  <td><span className="flag">🇻🇳 {c.country}</span></td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </Card>
  );
}

function Legend() {
  return (
    <div style={{ display: 'flex', gap: 16, alignItems: 'center' }}>
      <span className="lg-item"><span className="lg-dot" style={{ background: 'linear-gradient(90deg,#A68BFF,#5E00FF)' }}></span>Click</span>
      <span className="lg-item"><span className="lg-dash"></span>Conversion</span>
    </div>
  );
}

function OverviewPage({ role, setRole, t, gap }) {
  const [range, setRange] = useState('30 ngày');
  const [platform, setPlatform] = useState('Tất cả nền tảng');
  const [campaign, setCampaign] = useState('Tất cả chiến dịch');
  const [ctvFilter, setCtvFilter] = useState('Tất cả CTV');
  const D = role === 'admin' ? AFF.admin : AFF.ctv;

  return (
    <React.Fragment>
      <PageTop
        title={role === 'admin' ? t.headline : `Xin chào, ${D.greetingName}`}
        sub={D.greetingSub}
        actions={<TopActions role={role} setRole={setRole}>
          <button className="ghost-btn"><Icon name="download" size={16} />Xuất báo cáo</button>
          <button className="primary-btn"><Icon name="plus" size={16} />Tạo link mới</button>
        </TopActions>}
      />

      <div className="filterbar">
        <Segmented small options={AFF.ranges} value={range} onChange={setRange} />
        <div style={{ width: 1, height: 22, background: 'rgba(255,255,255,0.1)' }} />
        <Dropdown icon="layers" options={AFF.platformsFilter} value={platform} onChange={setPlatform} />
        <Dropdown icon="megaphone" options={AFF.campaigns} value={campaign} onChange={setCampaign} />
        {role === 'admin' && <Dropdown icon="users" options={AFF.ctvFilter} value={ctvFilter} onChange={setCtvFilter} />}
        <span className="filter-note">
          <Icon name="calendar" size={14} color="rgba(255,255,255,0.4)" /> Cập nhật 09/06/2026 · 14:35
        </span>
      </div>

      <div className="kpi-grid">
        {D.kpis.map((k, i) => <KpiCard key={k.key} kpi={k} idx={i} />)}
      </div>

      <div className="grid-main" style={{ gap }}>
        <Card title="Click & Conversion theo thời gian"
          sub="Đường liền: click · đường nét đứt: conversion"
          right={<Legend />} className="span8">
          <AreaLineChart data={D.series} />
        </Card>
        <Card title="Phễu chuyển đổi" sub="Click → Conversion → Confirmed" className="span4">
          <Funnel data={D.funnel} />
          <div className="funnel-foot">
            <div>
              <span className="ff-label">Hoa hồng chờ duyệt</span>
              <span className="ff-val" style={{ color: '#FF9B5E' }}>{D.pendingCommission}</span>
            </div>
            <div>
              <span className="ff-label">Hoa hồng đã chốt</span>
              <span className="ff-val" style={{ color: '#34d399' }}>{D.confirmedCommission}</span>
            </div>
          </div>
        </Card>
      </div>

      <div className="grid-sec" style={{ gap }}>
        <Card title="Hoa hồng theo nền tảng" sub="Triệu VND · kỳ hiện tại" className="span5">
          <BarChart data={D.platformCommission} />
        </Card>
        <Card title="Nguồn truy cập" sub="Tỷ trọng click theo kênh" className="span3">
          <Donut data={D.trafficSplit} />
        </Card>
        <Card title={D.topTitle} sub="Theo hoa hồng đã ghi nhận" className="span4">
          <TopList items={D.top} />
        </Card>
      </div>

      <DataTable role={role} clicks={D.clicks} conversions={D.conversions} />
    </React.Fragment>
  );
}

/* ---- Router ---- */
const PAGE_FOOT = {
  overview: 'Module B — Dashboard Tracking',
  campaigns: 'Module C — Quản lý chiến dịch',
  reports: 'Module D — Báo cáo & phân tích',
  links: 'Module A — Quản lý link affiliate',
  ctv: 'Module E — Mạng lưới cộng tác viên',
  products: 'Module F — Catalog sản phẩm',
  payout: 'Module G — Đối soát & chi trả',
  settings: 'Module H — Cấu hình hệ thống',
  help: 'Trung tâm hỗ trợ & tài liệu',
};

function App() {
  const [t, setTweak] = useTweaks(TWEAK_DEFAULTS);
  const [role, setRole] = useState('admin');
  const [page, setPage] = useState(() => {
    try { return localStorage.getItem('aff_page') || 'overview'; } catch (e) { return 'overview'; }
  });

  const gap = t.density === 'compact' ? 14 : t.density === 'comfy' ? 24 : 18;

  const navigate = (p) => {
    setPage(p);
    try { localStorage.setItem('aff_page', p); } catch (e) {}
    window.scrollTo({ top: 0 });
  };

  React.useEffect(() => {
    document.documentElement.style.setProperty('--accent', t.accent);
    document.documentElement.style.setProperty('--radius', t.cornerStyle === 'sharp' ? '8px' : t.cornerStyle === 'pill' ? '26px' : '18px');
  }, [t.accent, t.cornerStyle]);

  const pageProps = { role, setRole, t, gap, navigate };
  const PAGES = {
    overview: <OverviewPage {...pageProps} />,
    campaigns: <CampaignsPage {...pageProps} />,
    reports: <ReportsPage {...pageProps} />,
    links: <LinksPage {...pageProps} />,
    ctv: <CtvPage {...pageProps} />,
    products: <ProductsPage {...pageProps} />,
    payout: <PayoutPage {...pageProps} />,
    settings: <SettingsPage {...pageProps} />,
    help: <HelpPage {...pageProps} />,
  };

  return (
    <div className="shell">
      {t.showGlow && <div className="bg-glow" />}
      <NavRail active={page} onNavigate={navigate} />

      <main className="main" style={{ gap, maxWidth: t.contentWidth === 'full' ? 'none' : 1440 }}>
        {PAGES[page] || PAGES.overview}
        <footer className="foot">
          Affiliate Link &amp; Commission Manager · {PAGE_FOOT[page]} · Next.js 14 · Firebase · Recharts
        </footer>
      </main>

      <TweaksPanel>
        <TweakSection label="Thương hiệu" />
        <TweakColor label="Màu nhấn" value={t.accent}
          options={['#5E00FF', '#7C3AED', '#2563EB', '#0EA5E9', '#DB2777']}
          onChange={(v) => setTweak('accent', v)} />
        <TweakText label="Tiêu đề trang" value={t.headline} onChange={(v) => setTweak('headline', v)} />
        <TweakSection label="Bố cục" />
        <TweakRadio label="Mật độ" value={t.density} options={['compact', 'regular', 'comfy']}
          onChange={(v) => setTweak('density', v)} />
        <TweakRadio label="Độ rộng nội dung" value={t.contentWidth} options={['container', 'full']}
          onChange={(v) => setTweak('contentWidth', v)} />
        <TweakRadio label="Bo góc" value={t.cornerStyle} options={['sharp', 'rounded', 'pill']}
          onChange={(v) => setTweak('cornerStyle', v)} />
        <TweakToggle label="Hiệu ứng glow nền" value={t.showGlow} onChange={(v) => setTweak('showGlow', v)} />
      </TweaksPanel>
    </div>
  );
}

ReactDOM.createRoot(document.getElementById('root')).render(<App />);
