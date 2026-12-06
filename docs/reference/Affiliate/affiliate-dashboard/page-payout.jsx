/* ============================================================
   Page — Payout (Đối soát & chi trả)
   ============================================================ */
function MiniBars({ data }) {
  const max = Math.max(...data.map((d) => d.v));
  return (
    <div className="mini-bars">
      {data.map((d, i) => (
        <div key={i} className="col">
          <div style={{ fontSize: 11, color: 'var(--muted)', fontWeight: 600 }}>{d.v}</div>
          <div className="bar" style={{ height: `${(d.v / max) * 100}%` }}></div>
          <div className="cap">{d.m}</div>
        </div>
      ))}
    </div>
  );
}

function PayMethodIcon({ method }) {
  const isWallet = ['MoMo', 'ZaloPay'].includes(method);
  return <span className="pay-icon"><Icon name={isWallet ? 'card' : 'bank'} size={16} color="#C9B6FF" /></span>;
}

function PayoutPage({ role, setRole }) {
  const [tab, setTab] = useState('Tất cả');
  const reqs = AFFP.payoutRequests;
  const map = { 'Tất cả': null, 'Chờ duyệt': 'pending', 'Đang xử lý': 'processing', 'Đã trả': 'paid' };
  const rows = reqs.filter((r) => !map[tab] || r.status === map[tab]);
  const pendingCount = reqs.filter((r) => r.status === 'pending').length;

  return (
    <React.Fragment>
      <PageTop title="Payout" sub="Quản lý yêu cầu rút hoa hồng, đối soát và lịch sử chi trả cho CTV."
        actions={<TopActions role={role} setRole={setRole}>
          <button className="ghost-btn"><Icon name="file" size={16} />Sao kê</button>
          <button className="primary-btn"><Icon name="send" size={16} />Duyệt hàng loạt</button>
        </TopActions>} />

      <div className="grid-sec" style={{ gap: 'inherit' }}>
        <div className="span4">
          <div className="card balance-card" style={{ height: '100%' }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 8, color: 'var(--muted)', fontSize: 13 }}>
              <Icon name="wallet" size={16} color="#C9B6FF" />Số dư chờ chi trả
            </div>
            <div style={{ fontFamily: "'Be Vietnam Pro',sans-serif", fontWeight: 800, fontSize: 40, letterSpacing: '-1.5px', margin: '10px 0 4px' }}>46,2Tr</div>
            <p className="card-sub">Tổng hoa hồng đã chốt, sẵn sàng giải ngân cho {pendingCount} CTV.</p>
            <div style={{ display: 'flex', gap: 10, marginTop: 18 }}>
              <div style={{ flex: 1, background: 'rgba(255,255,255,0.04)', border: '1px solid var(--panel-border)', borderRadius: 13, padding: '11px 13px' }}>
                <div className="ff-label">Đã chi trả (T6)</div>
                <div className="ff-val" style={{ color: '#34d399' }}>286Tr</div>
              </div>
              <div style={{ flex: 1, background: 'rgba(255,255,255,0.04)', border: '1px solid var(--panel-border)', borderRadius: 13, padding: '11px 13px' }}>
                <div className="ff-label">Ngưỡng rút tối thiểu</div>
                <div className="ff-val">500K</div>
              </div>
            </div>
          </div>
        </div>
        <div className="span5">
          <Card title="Chi trả theo tháng" sub="Triệu VND · 6 kỳ gần nhất" style={{ height: '100%' }}>
            <MiniBars data={AFFP.payoutMonthly} />
          </Card>
        </div>
        <div className="span3">
          <Card title="Cần xử lý" sub="Hành động đang chờ" style={{ height: '100%' }}>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <div className="insight-row">
                <span className="kpi-icon" style={{ background: 'rgba(255,155,94,0.16)', borderColor: 'rgba(255,155,94,0.3)' }}><Icon name="clock" size={15} color="#FF9B5E" /></span>
                <div style={{ flex: 1 }}><div style={{ fontSize: 13, fontWeight: 600 }}>{pendingCount} yêu cầu chờ duyệt</div><div className="top-meta">69,7Tr tổng giá trị</div></div>
              </div>
              <div className="insight-row">
                <span className="kpi-icon" style={{ background: 'rgba(129,177,255,0.16)', borderColor: 'rgba(129,177,255,0.3)' }}><Icon name="refresh" size={15} color="#81B1FF" /></span>
                <div style={{ flex: 1 }}><div style={{ fontSize: 13, fontWeight: 600 }}>1 đang xử lý</div><div className="top-meta">Chuyển khoản ngân hàng</div></div>
              </div>
              <div className="insight-row">
                <span className="kpi-icon" style={{ background: 'rgba(251,113,133,0.16)', borderColor: 'rgba(251,113,133,0.3)' }}><Icon name="x" size={15} color="#fb7185" /></span>
                <div style={{ flex: 1 }}><div style={{ fontSize: 13, fontWeight: 600 }}>1 bị từ chối</div><div className="top-meta">Sai thông tin tài khoản</div></div>
              </div>
            </div>
          </Card>
        </div>
      </div>

      <Card pad={0} className="table-card">
        <div className="table-head">
          <div style={{ display: 'flex', alignItems: 'center', gap: 14, flexWrap: 'wrap' }}>
            <h3 className="card-title">Yêu cầu chi trả</h3>
            <div className="chip-tab">
              {Object.keys(map).map((k) => (
                <button key={k} className={tab === k ? 'on' : ''} onClick={() => setTab(k)}>{k}</button>
              ))}
            </div>
          </div>
          <button className="ghost-btn" style={{ height: 38 }}><Icon name="download" size={15} />Xuất sao kê</button>
        </div>
        <div className="table-scroll">
          <table className="dt">
            <thead>
              <tr>
                <th>Mã yêu cầu</th>{role === 'admin' && <th>CTV</th>}
                <th>Phương thức</th><th className="num">Số tiền</th>
                <th>Ngày yêu cầu</th><th>Trạng thái</th><th></th>
              </tr>
            </thead>
            <tbody>
              {rows.map((r, i) => (
                <tr key={i}>
                  <td><code className="slug">{r.id}</code></td>
                  {role === 'admin' && (
                    <td>
                      <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                        <Avatar initials={r.avatar} size={32} />
                        <span className="strong">{r.ctv}</span>
                      </div>
                    </td>
                  )}
                  <td>
                    <div className="pay-method">
                      <PayMethodIcon method={r.method} />
                      <div><div style={{ fontSize: 12.5, fontWeight: 600 }}>{r.method}</div><div className="top-meta">{r.acct}</div></div>
                    </div>
                  </td>
                  <td className="num strong" style={{ color: '#fff', fontSize: 14 }}>{r.amount}</td>
                  <td className="dim">{r.requested}</td>
                  <td><StatusChip status={r.status} /></td>
                  <td>
                    {r.status === 'pending' ? (
                      <div style={{ display: 'flex', gap: 6 }}>
                        <button className="row-menu" style={{ background: 'rgba(52,211,153,0.14)' }}><Icon name="check" size={15} color="#34d399" /></button>
                        <button className="row-menu" style={{ background: 'rgba(251,113,133,0.12)' }}><Icon name="x" size={15} color="#fb7185" /></button>
                      </div>
                    ) : <RowMenu />}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Card>
    </React.Fragment>
  );
}

window.PayoutPage = PayoutPage;
