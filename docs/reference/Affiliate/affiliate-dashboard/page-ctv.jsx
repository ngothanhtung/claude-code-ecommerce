/* ============================================================
   Page — Cộng tác viên (Collaborators)
   ============================================================ */
function CtvSpotlight({ c }) {
  return (
    <div className="card balance-card" style={{ padding: 22 }}>
      <div style={{ display: 'flex', alignItems: 'center', gap: 14, marginBottom: 18 }}>
        <Avatar initials={c.avatar} size={54} />
        <div style={{ flex: 1, minWidth: 0 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <h3 className="sec-title" style={{ fontSize: 17 }}>{c.name}</h3>
            <TierBadge tier={c.tier} />
          </div>
          <p className="card-sub" style={{ margin: '2px 0 0' }}>{c.handle} · Tham gia {c.joined}</p>
        </div>
        <span className="status-chip" style={{ color: '#FF9B5E', background: 'rgba(255,155,94,0.16)' }}>
          <Icon name="star" size={12} color="#FF9B5E" />Top CTV
        </span>
      </div>
      <div className="camp-stat-row" style={{ gridTemplateColumns: 'repeat(4,1fr)' }}>
        <div className="camp-stat"><div className="l">Click</div><div className="v">{c.clicks.toLocaleString('vi-VN')}</div></div>
        <div className="camp-stat"><div className="l">Conversion</div><div className="v">{c.conv.toLocaleString('vi-VN')}</div></div>
        <div className="camp-stat"><div className="l">Doanh thu</div><div className="v" style={{ color: '#81B1FF' }}>{c.revenue}</div></div>
        <div className="camp-stat"><div className="l">Hoa hồng</div><div className="v" style={{ color: '#34d399' }}>{c.commission}</div></div>
      </div>
    </div>
  );
}

function CtvPage({ role, setRole }) {
  const [q, setQ] = useState('');
  const [tab, setTab] = useState('Tất cả');
  const list = AFFP.ctvList;
  const map = { 'Tất cả': null, 'Hoạt động': 'active', 'Chờ duyệt': 'pending', 'Đã khóa': 'suspended' };
  const rows = list
    .filter((c) => !map[tab] || c.status === map[tab])
    .filter((c) => [c.name, c.handle, c.channel, c.tier].join(' ').toLowerCase().includes(q.toLowerCase()));
  const top = list[0];

  return (
    <React.Fragment>
      <PageTop title="Cộng tác viên" sub="Mạng lưới CTV — hiệu suất, hạng thành viên và trạng thái hợp tác."
        actions={<TopActions role={role} setRole={setRole}>
          <button className="ghost-btn"><Icon name="download" size={16} />Xuất danh sách</button>
          <button className="primary-btn"><Icon name="plus" size={16} />Mời CTV mới</button>
        </TopActions>} />

      <div className="kpi-grid" style={{ gridTemplateColumns: 'repeat(4,1fr)' }}>
        <StatTile icon="users" label="Tổng CTV" value={list.length} accent="#A68BFF" sub={`${list.filter(c => c.status === 'active').length} đang hoạt động`} />
        <StatTile icon="badge" label="Chờ duyệt" value={list.filter(c => c.status === 'pending').length} accent="#FF9B5E" sub="cần phê duyệt" />
        <StatTile icon="trending" label="Doanh thu mạng lưới" value="551,3Tr" accent="#81B1FF" sub="đóng góp kỳ này" />
        <StatTile icon="wallet" label="Hoa hồng CTV" value="137,7Tr" accent="#34d399" sub="đã ghi nhận" />
      </div>

      <CtvSpotlight c={top} />

      <Card pad={0} className="table-card">
        <div className="table-head">
          <div style={{ display: 'flex', alignItems: 'center', gap: 14, flexWrap: 'wrap' }}>
            <h3 className="card-title">Danh sách cộng tác viên</h3>
            <div className="chip-tab">
              {Object.keys(map).map((k) => (
                <button key={k} className={tab === k ? 'on' : ''} onClick={() => setTab(k)}>{k}</button>
              ))}
            </div>
          </div>
          <div className="table-search">
            <Icon name="search" size={15} color="rgba(255,255,255,0.4)" />
            <input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Tìm tên, kênh..." />
          </div>
        </div>
        <div className="table-scroll">
          <table className="dt">
            <thead>
              <tr>
                <th>Cộng tác viên</th><th>Hạng</th><th>Kênh chính</th>
                <th className="num">Click</th><th className="num">Conv.</th>
                <th className="num">Doanh thu</th><th className="num">Hoa hồng</th>
                <th>Trạng thái</th><th></th>
              </tr>
            </thead>
            <tbody>
              {rows.map((c, i) => (
                <tr key={i}>
                  <td>
                    <div style={{ display: 'flex', alignItems: 'center', gap: 11 }}>
                      <Avatar initials={c.avatar} size={36} />
                      <div>
                        <div className="strong">{c.name}</div>
                        <div className="top-meta">{c.handle}</div>
                      </div>
                    </div>
                  </td>
                  <td><TierBadge tier={c.tier} /></td>
                  <td className="dim">{c.channel}</td>
                  <td className="num">{c.clicks.toLocaleString('vi-VN')}</td>
                  <td className="num dim">{c.conv}</td>
                  <td className="num dim">{c.revenue}</td>
                  <td className="num strong" style={{ color: '#A68BFF' }}>{c.commission}</td>
                  <td><StatusChip status={c.status} /></td>
                  <td><RowMenu /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Card>
    </React.Fragment>
  );
}

window.CtvPage = CtvPage;
