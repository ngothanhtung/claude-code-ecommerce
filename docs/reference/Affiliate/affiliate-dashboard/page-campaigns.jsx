/* ============================================================
   Page — Chiến dịch (Campaigns)
   ============================================================ */
function CampaignCard({ c }) {
  return (
    <div className="card camp-card">
      <div className="camp-banner" style={{ background: `linear-gradient(135deg, ${c.color}, ${c.color}99)` }}>
        <span className="camp-code">{c.code}</span>
        <span style={{ marginLeft: 'auto', position: 'relative', zIndex: 1 }}><StatusChip status={c.status} /></span>
      </div>

      <div style={{ display: 'flex', alignItems: 'flex-start', justifyContent: 'space-between', gap: 10 }}>
        <div>
          <h3 className="sec-title">{c.name}</h3>
          <p className="card-sub" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <Icon name="calendar" size={13} color="rgba(255,255,255,0.4)" />{c.period}
            <span style={{ color: 'var(--panel-border)' }}>·</span>
            <PlatformPill name={c.platform} />
          </p>
        </div>
        <RowMenu />
      </div>

      <div className="camp-stat-row">
        <div className="camp-stat"><div className="l">Click</div><div className="v">{c.clicks ? c.clicks.toLocaleString('vi-VN') : '—'}</div></div>
        <div className="camp-stat"><div className="l">Conversion</div><div className="v">{c.conv ? c.conv.toLocaleString('vi-VN') : '—'}</div></div>
        <div className="camp-stat"><div className="l">Hoa hồng</div><div className="v" style={{ color: '#A68BFF' }}>{c.commission}</div></div>
      </div>

      <div>
        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11.5, color: 'var(--faint)', marginBottom: 6 }}>
          <span>{c.status === 'scheduled' ? c.scheduledIn : c.status === 'ended' ? 'Đã hoàn tất' : `Còn ${c.daysLeft} ngày`}</span>
          <span>{c.ctv} CTV · {c.rate}</span>
        </div>
        <ProgressBar pct={c.progress} color={c.color} />
      </div>
    </div>
  );
}

function FeaturedCampaign({ c }) {
  return (
    <div className="card feat-card">
      <div className="feat-left">
        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          <span className="camp-code" style={{ background: 'rgba(255,155,94,0.18)', color: '#FF9B5E' }}>{c.code}</span>
          <StatusChip status={c.status} />
          <span className="card-sub" style={{ marginLeft: 'auto' }}>Còn {c.daysLeft} ngày</span>
        </div>
        <div>
          <h2 className="page-title" style={{ fontSize: 26 }}>{c.name}</h2>
          <p className="page-sub" style={{ maxWidth: 440 }}>{c.sub}</p>
        </div>
        <div className="camp-stat-row" style={{ gridTemplateColumns: 'repeat(4,1fr)' }}>
          <div className="camp-stat"><div className="l">CTV tham gia</div><div className="v">{c.ctv}</div></div>
          <div className="camp-stat"><div className="l">Click</div><div className="v">{c.clicks.toLocaleString('vi-VN')}</div></div>
          <div className="camp-stat"><div className="l">Doanh thu</div><div className="v">{c.revenue}</div></div>
          <div className="camp-stat"><div className="l">Hoa hồng</div><div className="v" style={{ color: '#34d399' }}>{c.commission}</div></div>
        </div>
        <div>
          <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12, color: 'var(--faint)', marginBottom: 7 }}>
            <span>Tiến độ ngân sách hoa hồng</span><span style={{ color: '#fff', fontWeight: 600 }}>{c.budget}%</span>
          </div>
          <ProgressBar pct={c.budget} color="#FF9B5E" height={8} />
        </div>
        <div style={{ display: 'flex', gap: 11 }}>
          <button className="primary-btn"><Icon name="sliders" size={16} />Quản lý chiến dịch</button>
          <button className="ghost-btn"><Icon name="eye" size={16} />Xem chi tiết</button>
        </div>
      </div>
      <div className="feat-art">
        <div style={{ position: 'absolute', right: 24, top: 24, fontFamily: "'Be Vietnam Pro',sans-serif", fontWeight: 800, fontSize: 64, color: 'rgba(255,255,255,0.9)', lineHeight: 1, letterSpacing: '-2px' }}>{c.rate}</div>
        <div style={{ position: 'absolute', right: 26, top: 100, fontSize: 13, color: 'rgba(255,255,255,0.8)' }}>hoa hồng / đơn</div>
        <div style={{ position: 'absolute', left: 26, bottom: 24, fontSize: 12, color: 'rgba(255,255,255,0.75)', fontFamily: 'ui-monospace, monospace' }}>{c.period} · {c.platform}</div>
      </div>
    </div>
  );
}

function CampaignsPage({ role, setRole, gap, navigate }) {
  const [filter, setFilter] = useState('Tất cả');
  const data = AFFP.campaigns;
  const featured = data.find((c) => c.featured) || data[0];
  const map = { 'Tất cả': null, 'Đang chạy': 'active', 'Lên lịch': 'scheduled', 'Kết thúc': 'ended' };
  const rest = data.filter((c) => c !== featured).filter((c) => !map[filter] || c.status === map[filter]);

  const totals = {
    active: data.filter((c) => c.status === 'active').length,
    ctv: data.reduce((s, c) => s + c.ctv, 0),
    rev: '2.481Tr',
    comm: '342,7Tr',
  };

  return (
    <React.Fragment>
      <PageTop title="Chiến dịch" sub="Quản lý & theo dõi hiệu suất các chiến dịch tiếp thị liên kết."
        actions={<TopActions role={role} setRole={setRole}>
          <button className="ghost-btn"><Icon name="download" size={16} />Xuất CSV</button>
          <button className="primary-btn"><Icon name="plus" size={16} />Tạo chiến dịch</button>
        </TopActions>} />

      <div className="kpi-grid" style={{ gridTemplateColumns: 'repeat(4,1fr)' }}>
        <StatTile icon="megaphone" label="Chiến dịch đang chạy" value={totals.active} accent="#A68BFF" sub={`${data.length} chiến dịch tổng cộng`} />
        <StatTile icon="users" label="Lượt tham gia CTV" value={totals.ctv} sub="trên toàn bộ chiến dịch" />
        <StatTile icon="trending" label="Doanh thu tạo ra" value={totals.rev} accent="#81B1FF" sub="GMV ghi nhận kỳ này" />
        <StatTile icon="wallet" label="Hoa hồng chi trả" value={totals.comm} accent="#34d399" sub="đã + đang đối soát" />
      </div>

      <FeaturedCampaign c={featured} />

      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 12 }}>
        <h3 className="sec-title" style={{ fontSize: 16 }}>Tất cả chiến dịch</h3>
        <div className="chip-tab">
          {Object.keys(map).map((k) => (
            <button key={k} className={filter === k ? 'on' : ''} onClick={() => setFilter(k)}>{k}</button>
          ))}
        </div>
      </div>

      <div className="camp-grid" style={{ gap }}>
        {rest.map((c, i) => <CampaignCard key={i} c={c} />)}
      </div>
    </React.Fragment>
  );
}

window.CampaignsPage = CampaignsPage;
