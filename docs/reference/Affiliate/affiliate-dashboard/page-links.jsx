/* ============================================================
   Page — Quản lý link (Affiliate links)
   ============================================================ */
function CreateLinkPanel() {
  const [dest, setDest] = useState('');
  const slug = '/r/' + (dest ? dest.replace(/^https?:\/\//, '').split('/')[0].split('.')[0].slice(0, 12) : 'link-moi');
  return (
    <div className="card balance-card" style={{ padding: 22 }}>
      <h3 className="card-title" style={{ marginBottom: 4 }}>Tạo link rút gọn</h3>
      <p className="card-sub" style={{ marginBottom: 16 }}>Dán URL sản phẩm, hệ thống tự gắn tracking & tạo slug.</p>

      <label className="field-label">URL đích</label>
      <div className="table-search" style={{ height: 44, marginTop: 6, marginBottom: 14 }}>
        <Icon name="link" size={15} color="rgba(255,255,255,0.4)" />
        <input value={dest} onChange={(e) => setDest(e.target.value)} placeholder="https://shopee.vn/san-pham..." />
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 12, marginBottom: 16 }}>
        <div>
          <label className="field-label">Chiến dịch</label>
          <Dropdown icon="megaphone" options={['Tết Sum Vầy', 'Hè Rực Rỡ', 'Tài chính 9.9']} value="Tết Sum Vầy" onChange={() => {}} />
        </div>
        <div>
          <label className="field-label">Nền tảng</label>
          <Dropdown icon="layers" options={['Shopee', 'Lazada', 'Tiki', 'Accesstrade']} value="Shopee" onChange={() => {}} />
        </div>
      </div>

      <div style={{ display: 'flex', alignItems: 'center', gap: 12, padding: '12px 14px', borderRadius: 13, background: 'rgba(94,0,255,0.16)', border: '1px solid rgba(166,139,255,0.25)', marginBottom: 16 }}>
        <div style={{ flex: 1, minWidth: 0 }}>
          <div style={{ fontSize: 11, color: 'var(--faint)' }}>Link xem trước</div>
          <code className="slug" style={{ background: 'none', padding: 0, fontSize: 13.5 }}>aff.vn{slug}</code>
        </div>
        <button className="icon-btn" style={{ width: 36, height: 36 }}><Icon name="copy" size={15} color="#A68BFF" /></button>
        <div style={{ width: 52, height: 52, borderRadius: 10, display: 'grid', placeItems: 'center', background: 'rgba(255,255,255,0.05)', border: '1px solid var(--panel-border)' }}>
          <Icon name="qr" size={28} color="#C9B6FF" />
        </div>
      </div>

      <button className="primary-btn" style={{ width: '100%', justifyContent: 'center' }}><Icon name="plus" size={16} />Tạo link & sao chép</button>
    </div>
  );
}

function LinksPage({ role, setRole }) {
  const [q, setQ] = useState('');
  const [tab, setTab] = useState('Tất cả');
  const map = { 'Tất cả': null, 'Hoạt động': 'active', 'Tạm dừng': 'paused', 'Lưu trữ': 'archived' };
  const links = AFFP.links
    .filter((l) => !map[tab] || l.status === map[tab])
    .filter((l) => [l.slug, l.title, l.ctv, l.platform, l.campaign].join(' ').toLowerCase().includes(q.toLowerCase()));

  const totClicks = AFFP.links.reduce((s, l) => s + l.clicks, 0);
  const totConv = AFFP.links.reduce((s, l) => s + l.conv, 0);

  return (
    <React.Fragment>
      <PageTop title="Quản lý link" sub="Tạo, theo dõi và tối ưu các link affiliate có gắn tracking."
        actions={<TopActions role={role} setRole={setRole}>
          <button className="ghost-btn"><Icon name="qr" size={16} />Mã QR hàng loạt</button>
          <button className="primary-btn"><Icon name="plus" size={16} />Tạo link mới</button>
        </TopActions>} />

      <div className="kpi-grid" style={{ gridTemplateColumns: 'repeat(4,1fr)' }}>
        <StatTile icon="link" label="Tổng số link" value={AFFP.links.length} accent="#A68BFF" sub="đang được quản lý" />
        <StatTile icon="mouse" label="Tổng click" value={totClicks.toLocaleString('vi-VN')} sub="trọn vòng đời" />
        <StatTile icon="badge" label="Conversion" value={totConv.toLocaleString('vi-VN')} accent="#81B1FF" sub="từ các link này" />
        <StatTile icon="percent" label="CR trung bình" value="2,89%" accent="#34d399" sub="click → đơn hàng" />
      </div>

      <div className="grid-sec" style={{ gap: 'inherit' }}>
        <div className="span8">
          <Card pad={0} className="table-card">
            <div className="table-head">
              <div style={{ display: 'flex', alignItems: 'center', gap: 14, flexWrap: 'wrap' }}>
                <h3 className="card-title">Danh sách link</h3>
                <div className="chip-tab">
                  {Object.keys(map).map((k) => (
                    <button key={k} className={tab === k ? 'on' : ''} onClick={() => setTab(k)}>{k}</button>
                  ))}
                </div>
              </div>
              <div className="table-search">
                <Icon name="search" size={15} color="rgba(255,255,255,0.4)" />
                <input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Tìm link, sản phẩm..." />
              </div>
            </div>
            <div className="table-scroll">
              <table className="dt">
                <thead>
                  <tr>
                    <th>Link / Sản phẩm</th>{role === 'admin' && <th>CTV</th>}
                    <th>Nền tảng</th><th className="num">Click</th><th className="num">Conv.</th>
                    <th className="num">CR</th><th className="num">Hoa hồng</th><th>Trạng thái</th><th></th>
                  </tr>
                </thead>
                <tbody>
                  {links.map((l, i) => (
                    <tr key={i}>
                      <td>
                        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                          <span className="kpi-icon" style={{ width: 30, height: 30, borderRadius: 9 }}><Icon name="link" size={14} color="#C9B6FF" /></span>
                          <div>
                            <div className="strong">{l.title}</div>
                            <code className="slug" style={{ background: 'none', padding: 0, fontSize: 11.5 }}>aff.vn{l.slug}</code>
                          </div>
                        </div>
                      </td>
                      {role === 'admin' && <td className="dim">{l.ctv}</td>}
                      <td><PlatformPill name={l.platform} /></td>
                      <td className="num strong">{l.clicks.toLocaleString('vi-VN')}</td>
                      <td className="num dim">{l.conv}</td>
                      <td className="num dim">{l.cr}</td>
                      <td className="num strong" style={{ color: '#A68BFF' }}>{l.earned}</td>
                      <td><StatusChip status={l.status} /></td>
                      <td>
                        <div style={{ display: 'flex', gap: 4 }}>
                          <button className="row-menu"><Icon name="copy" size={15} color="rgba(255,255,255,0.5)" /></button>
                          <RowMenu />
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Card>
        </div>
        <div className="span4">
          <CreateLinkPanel />
        </div>
      </div>
    </React.Fragment>
  );
}

window.LinksPage = LinksPage;
