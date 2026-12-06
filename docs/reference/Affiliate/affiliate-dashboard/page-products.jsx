/* ============================================================
   Page — Sản phẩm (Products catalog)
   ============================================================ */
function ProductCard({ p }) {
  return (
    <div className="card prod-card">
      <div className="prod-img">
        {p.hot && <span className="hot-tag"><Icon name="sparkle" size={11} color="#fff" />Hot</span>}
        <span className="ph-label">ảnh sản phẩm</span>
        <div style={{ position: 'absolute', top: 10, right: 10, zIndex: 2 }}><PlatformPill name={p.platform} /></div>
      </div>
      <div className="prod-body">
        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <CatPill name={p.cat} />
          <span style={{ marginLeft: 'auto', fontSize: 12, color: 'var(--faint)' }}>{p.price}</span>
        </div>
        <div className="prod-name">{p.name}</div>
        <div style={{ display: 'flex', alignItems: 'flex-end', justifyContent: 'space-between', marginTop: 'auto' }}>
          <div>
            <div style={{ fontSize: 11, color: 'var(--faint)' }}>Hoa hồng {p.rate}</div>
            <div className="prod-payout">{p.payout}</div>
          </div>
          <div style={{ textAlign: 'right' }}>
            <div style={{ fontSize: 11, color: 'var(--faint)' }}>{p.ctv} CTV</div>
            <div style={{ fontSize: 12.5, fontWeight: 600 }}>{p.conv} đơn</div>
          </div>
        </div>
        <button className="ghost-btn" style={{ width: '100%', justifyContent: 'center', height: 38 }}>
          <Icon name="link" size={15} />Lấy link affiliate
        </button>
      </div>
    </div>
  );
}

function ProductsPage({ role, setRole, gap }) {
  const [q, setQ] = useState('');
  const [cat, setCat] = useState('Tất cả');
  const cats = ['Tất cả', ...Array.from(new Set(AFFP.products.map((p) => p.cat)))];
  const items = AFFP.products
    .filter((p) => cat === 'Tất cả' || p.cat === cat)
    .filter((p) => [p.name, p.platform, p.cat].join(' ').toLowerCase().includes(q.toLowerCase()));

  return (
    <React.Fragment>
      <PageTop title="Sản phẩm" sub="Catalog sản phẩm khả dụng để quảng bá — tỷ lệ hoa hồng và mức chi trả."
        actions={<TopActions role={role} setRole={setRole}>
          <button className="ghost-btn"><Icon name="refresh" size={16} />Đồng bộ feed</button>
          <button className="primary-btn"><Icon name="plus" size={16} />Thêm sản phẩm</button>
        </TopActions>} />

      <div className="kpi-grid" style={{ gridTemplateColumns: 'repeat(4,1fr)' }}>
        <StatTile icon="layers" label="Sản phẩm khả dụng" value={AFFP.products.length} accent="#A68BFF" sub={`${cats.length - 1} danh mục`} />
        <StatTile icon="percent" label="Hoa hồng cao nhất" value="8%" accent="#FF9B5E" sub="ngành làm đẹp & gia dụng" />
        <StatTile icon="badge" label="Đơn từ catalog" value="1.703" accent="#81B1FF" sub="trong kỳ hiện tại" />
        <StatTile icon="wallet" label="Payout TB / đơn" value="184.000₫" accent="#34d399" sub="bình quân gia quyền" />
      </div>

      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 12 }}>
        <div className="chip-tab">
          {cats.map((k) => (
            <button key={k} className={cat === k ? 'on' : ''} onClick={() => setCat(k)}>{k}</button>
          ))}
        </div>
        <div className="table-search">
          <Icon name="search" size={15} color="rgba(255,255,255,0.4)" />
          <input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Tìm sản phẩm..." />
        </div>
      </div>

      <div className="prod-grid" style={{ gap }}>
        {items.map((p, i) => <ProductCard key={i} p={p} />)}
      </div>
    </React.Fragment>
  );
}

window.ProductsPage = ProductsPage;
