/* ============================================================
   Page — Báo cáo (Reports & analytics)
   ============================================================ */
function ReportTemplate({ tpl }) {
  return (
    <div className="card rep-tpl">
      <span className="rep-tpl-icon"><Icon name={tpl.icon} size={22} color="#fff" /></span>
      <div style={{ flex: 1, minWidth: 0 }}>
        <h3 className="sec-title" style={{ fontSize: 14.5 }}>{tpl.name}</h3>
        <p className="card-sub" style={{ margin: '2px 0 0' }}>{tpl.desc}</p>
        <div style={{ display: 'flex', alignItems: 'center', gap: 6, marginTop: 8, fontSize: 11.5, color: 'var(--faint)' }}>
          <Icon name="calendar" size={12} color="rgba(255,255,255,0.4)" />{tpl.range}
        </div>
      </div>
      <button className="icon-btn"><Icon name="download" size={16} color="#A68BFF" /></button>
    </div>
  );
}

function ReportsPage({ role, setRole, gap }) {
  const [range, setRange] = useState('30 ngày');
  const D = role === 'admin' ? AFF.admin : AFF.ctv;

  const compare = [
    { label: 'Click', cur: '12.480', prev: '11.102', delta: +12.4 },
    { label: 'Conversion', cur: '624', prev: '577', delta: +8.1 },
    { label: 'Tỷ lệ chuyển đổi', cur: '5,00%', prev: '4,98%', delta: +0.4 },
    { label: 'Doanh thu (GMV)', cur: '2.481Tr', prev: '2.190Tr', delta: +13.3 },
    { label: 'Hoa hồng confirmed', cur: '184,6Tr', prev: '160,2Tr', delta: +15.2 },
    { label: 'EPC trung bình', cur: '14.800₫', prev: '15.210₫', delta: -2.7 },
  ];

  return (
    <React.Fragment>
      <PageTop title="Báo cáo" sub="Phân tích hiệu suất, đối soát hoa hồng và xuất báo cáo định kỳ."
        actions={<TopActions role={role} setRole={setRole}>
          <button className="ghost-btn"><Icon name="calendar" size={16} />Tùy chỉnh kỳ</button>
          <button className="primary-btn"><Icon name="download" size={16} />Tạo báo cáo</button>
        </TopActions>} />

      <div className="filterbar">
        <Segmented small options={AFF.ranges} value={range} onChange={setRange} />
        <div style={{ width: 1, height: 22, background: 'rgba(255,255,255,0.1)' }} />
        <Dropdown icon="layers" options={AFF.platformsFilter} value="Tất cả nền tảng" onChange={() => {}} />
        <Dropdown icon="users" options={AFF.ctvFilter} value="Tất cả CTV" onChange={() => {}} />
        <span className="filter-note"><Icon name="refresh" size={14} color="rgba(255,255,255,0.4)" /> So sánh với kỳ trước</span>
      </div>

      <div className="rep-grid" style={{ gap }}>
        {AFFP.reportTemplates.map((tpl, i) => <ReportTemplate key={i} tpl={tpl} />)}
      </div>

      <div className="grid-main" style={{ gap }}>
        <Card title="Xu hướng click & conversion" sub={`Kỳ ${range} · đường liền click, nét đứt conversion`}
          right={<Legend />} className="span8">
          <AreaLineChart data={D.series} />
        </Card>
        <Card title="So sánh kỳ" sub="Hiện tại vs kỳ trước" className="span4">
          <div style={{ display: 'flex', flexDirection: 'column' }}>
            {compare.map((m, i) => {
              const up = m.delta >= 0;
              return (
                <div key={i} className="insight-row">
                  <div style={{ flex: 1 }}>
                    <div style={{ fontSize: 12.5, color: 'var(--muted)' }}>{m.label}</div>
                    <div style={{ fontFamily: "'Be Vietnam Pro',sans-serif", fontWeight: 700, fontSize: 17, marginTop: 1 }}>{m.cur}</div>
                  </div>
                  <div style={{ textAlign: 'right' }}>
                    <span className={'kpi-delta ' + (up ? 'pos' : 'neg')}>
                      <Icon name={up ? 'arrowUp' : 'arrowDown'} size={12} />{Math.abs(m.delta).toLocaleString('vi-VN')}%
                    </span>
                    <div className="top-meta" style={{ marginTop: 3 }}>trước: {m.prev}</div>
                  </div>
                </div>
              );
            })}
          </div>
        </Card>
      </div>

      <div className="grid-sec" style={{ gap }}>
        <Card title="Hoa hồng theo nền tảng" sub="Triệu VND · kỳ hiện tại" className="span5">
          <BarChart data={D.platformCommission} />
        </Card>
        <Card title="Nguồn truy cập" sub="Tỷ trọng click theo kênh" className="span3">
          <Donut data={AFFP.reportTraffic} />
        </Card>
        <Card title="Đối soát hoa hồng" sub="Phân bổ trạng thái kỳ này" className="span4">
          <div style={{ display: 'flex', flexDirection: 'column', gap: 14, paddingTop: 4 }}>
            {[
              { l: 'Đã chốt (confirmed)', v: '184,6Tr', pct: 76, c: '#34d399' },
              { l: 'Chờ duyệt (pending)', v: '46,2Tr', pct: 19, c: '#FF9B5E' },
              { l: 'Từ chối (rejected)', v: '12,1Tr', pct: 5, c: '#fb7185' },
            ].map((r, i) => (
              <div key={i}>
                <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 7, fontSize: 13 }}>
                  <span style={{ display: 'flex', alignItems: 'center', gap: 8, color: 'rgba(255,255,255,0.82)' }}>
                    <span style={{ width: 9, height: 9, borderRadius: 3, background: r.c }}></span>{r.l}
                  </span>
                  <span style={{ fontWeight: 700 }}>{r.v}</span>
                </div>
                <ProgressBar pct={r.pct} color={r.c} />
              </div>
            ))}
          </div>
        </Card>
      </div>

      <Card pad={0} className="table-card">
        <div className="table-head">
          <h3 className="card-title">Báo cáo đã tạo</h3>
          <button className="ghost-btn" style={{ height: 38 }}><Icon name="refresh" size={15} />Làm mới</button>
        </div>
        <div className="table-scroll">
          <table className="dt">
            <thead>
              <tr><th>Tên báo cáo</th><th>Định dạng</th><th>Dung lượng</th><th>Người tạo</th><th>Thời gian</th><th>Trạng thái</th><th></th></tr>
            </thead>
            <tbody>
              {AFFP.reportHistory.map((r, i) => (
                <tr key={i}>
                  <td>
                    <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                      <span className="kpi-icon" style={{ width: 30, height: 30, borderRadius: 9 }}><Icon name="file" size={14} color="#C9B6FF" /></span>
                      <span className="strong">{r.name}</span>
                    </div>
                  </td>
                  <td><span className="cat-pill">{r.type}</span></td>
                  <td className="dim">{r.size}</td>
                  <td className="dim">{r.by}</td>
                  <td className="dim">{r.date}</td>
                  <td><StatusChip status={r.status} /></td>
                  <td>{r.status === 'ready' ? <button className="row-menu"><Icon name="download" size={15} color="#A68BFF" /></button> : <RowMenu />}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Card>
    </React.Fragment>
  );
}

window.ReportsPage = ReportsPage;
