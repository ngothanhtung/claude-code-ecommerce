/* ============================================================
   Page — Cài đặt (Settings)
   ============================================================ */
function Switch({ on, onChange }) {
  return (
    <button className={'switch' + (on ? ' on' : '')} onClick={() => onChange(!on)} role="switch" aria-checked={on}>
      <span className="switch-knob"></span>
    </button>
  );
}

function Field({ label, children, hint }) {
  return (
    <div className="set-field">
      <div className="set-field-l">
        <label className="set-field-label">{label}</label>
        {hint && <p className="set-field-hint">{hint}</p>}
      </div>
      <div className="set-field-c">{children}</div>
    </div>
  );
}

function TextInput({ value, icon, placeholder, prefix }) {
  const [v, setV] = useState(value || '');
  return (
    <div className="form-input">
      {icon && <Icon name={icon} size={15} color="rgba(255,255,255,0.4)" />}
      {prefix && <span style={{ color: 'var(--faint)', fontSize: 13 }}>{prefix}</span>}
      <input value={v} onChange={(e) => setV(e.target.value)} placeholder={placeholder} />
    </div>
  );
}

function SettingsCard({ title, sub, children }) {
  return (
    <Card style={{ padding: 0 }}>
      <div style={{ padding: '18px 24px', borderBottom: '1px solid var(--panel-border)' }}>
        <h3 className="card-title">{title}</h3>
        {sub && <p className="card-sub">{sub}</p>}
      </div>
      <div style={{ padding: '6px 24px 10px' }}>{children}</div>
    </Card>
  );
}

function SettingsProfile() {
  return (
    <React.Fragment>
      <SettingsCard title="Hồ sơ" sub="Thông tin hiển thị công khai trong mạng lưới affiliate.">
        <div className="set-field" style={{ alignItems: 'center' }}>
          <div className="set-field-l">
            <label className="set-field-label">Ảnh đại diện</label>
            <p className="set-field-hint">PNG hoặc JPG, tối đa 2MB.</p>
          </div>
          <div className="set-field-c" style={{ display: 'flex', alignItems: 'center', gap: 14 }}>
            <Avatar initials="MA" size={56} />
            <button className="ghost-btn" style={{ height: 38 }}><Icon name="image" size={15} />Tải ảnh lên</button>
          </div>
        </div>
        <Field label="Họ và tên"><TextInput value="Minh Anh" icon="users" /></Field>
        <Field label="Tên hiển thị (handle)" hint="Dùng trong link & bảng xếp hạng."><TextInput value="minhanh.review" prefix="@" /></Field>
        <Field label="Email"><TextInput value="minhanh@aff.vn" icon="bell" /></Field>
        <Field label="Số điện thoại"><TextInput value="0912 345 678" icon="card" /></Field>
      </SettingsCard>

      <SettingsCard title="Kênh tiếp thị" sub="Nền tảng bạn đang chạy traffic — dùng cho phân tích nguồn.">
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: 10, padding: '14px 0' }}>
          {['Facebook', 'TikTok', 'YouTube', 'Instagram', 'Zalo', 'Website'].map((ch, i) => (
            <span key={ch} className="cat-pill" style={i < 3 ? { color: '#A68BFF', borderColor: '#A68BFF55', background: 'rgba(166,139,255,0.14)' } : {}}>
              {i < 3 && <Icon name="check" size={12} color="#A68BFF" />}{ch}
            </span>
          ))}
        </div>
      </SettingsCard>
    </React.Fragment>
  );
}

function SettingsPayout() {
  return (
    <React.Fragment>
      <SettingsCard title="Phương thức nhận tiền" sub="Tài khoản nhận hoa hồng khi tạo yêu cầu rút.">
        {[
          { m: 'Vietcombank', a: '•••• 4821 · Nguyễn Minh Anh', def: true, icon: 'bank' },
          { m: 'MoMo', a: '•••• 7733 · 0912 345 678', def: false, icon: 'card' },
        ].map((p, i) => (
          <div key={i} className="set-field" style={{ alignItems: 'center' }}>
            <div className="pay-method">
              <span className="pay-icon"><Icon name={p.icon} size={16} color="#C9B6FF" /></span>
              <div><div style={{ fontSize: 13.5, fontWeight: 600 }}>{p.m}</div><div className="top-meta">{p.a}</div></div>
            </div>
            <div className="set-field-c" style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              {p.def
                ? <span className="status-chip" style={{ color: '#34d399', background: 'rgba(52,211,153,0.14)' }}><span style={{ width: 6, height: 6, borderRadius: 99, background: '#34d399' }}></span>Mặc định</span>
                : <button className="ghost-btn" style={{ height: 34, padding: '0 12px' }}>Đặt mặc định</button>}
              <RowMenu />
            </div>
          </div>
        ))}
        <div style={{ padding: '14px 0 6px' }}>
          <button className="ghost-btn" style={{ height: 38 }}><Icon name="plus" size={15} />Thêm phương thức</button>
        </div>
      </SettingsCard>

      <SettingsCard title="Tùy chọn chi trả" sub="Quy tắc rút hoa hồng tự động.">
        <Field label="Ngưỡng rút tối thiểu"><TextInput value="500.000" prefix="₫" /></Field>
        <Field label="Tự động yêu cầu rút" hint="Tạo yêu cầu rút khi số dư vượt ngưỡng vào cuối kỳ.">
          <Switch on={true} onChange={() => {}} />
        </Field>
        <Field label="Chu kỳ đối soát"><div className="chip-tab"><button>Hàng tuần</button><button className="on">Hàng tháng</button><button>Theo quý</button></div></Field>
      </SettingsCard>
    </React.Fragment>
  );
}

function SettingsNotifications() {
  const rows = [
    { l: 'Có conversion mới', h: 'Thông báo realtime khi link tạo đơn.', on: true },
    { l: 'Hoa hồng được duyệt', h: 'Khi đơn chuyển sang trạng thái confirmed.', on: true },
    { l: 'Yêu cầu rút được xử lý', h: 'Cập nhật trạng thái payout.', on: true },
    { l: 'Chiến dịch mới', h: 'Khi có chiến dịch phù hợp để tham gia.', on: false },
    { l: 'Báo cáo định kỳ qua email', h: 'Tổng kết hiệu suất mỗi sáng thứ Hai.', on: true },
  ];
  return (
    <SettingsCard title="Thông báo" sub="Chọn sự kiện bạn muốn nhận thông báo.">
      {rows.map((r, i) => (
        <Field key={i} label={r.l} hint={r.h}><Switch on={r.on} onChange={() => {}} /></Field>
      ))}
    </SettingsCard>
  );
}

function SettingsTracking() {
  return (
    <React.Fragment>
      <SettingsCard title="Tracking & tích hợp" sub="Khóa API và pixel dùng cho hệ thống ghi nhận.">
        <Field label="API Key" hint="Dùng để gọi API tạo link & truy vấn số liệu.">
          <div className="form-input"><Icon name="link" size={15} color="rgba(255,255,255,0.4)" /><input readOnly value="aff_live_8f3a••••••••2c7d" /><button className="row-menu"><Icon name="copy" size={14} color="#A68BFF" /></button></div>
        </Field>
        <Field label="Postback URL" hint="Endpoint nhận thông báo conversion từ nền tảng.">
          <TextInput value="https://aff.vn/api/postback" icon="external" />
        </Field>
        <Field label="Thời gian cookie" hint="Cửa sổ ghi nhận chuyển đổi sau click.">
          <div className="chip-tab"><button>7 ngày</button><button className="on">30 ngày</button><button>60 ngày</button></div>
        </Field>
      </SettingsCard>
      <SettingsCard title="Bảo mật" sub="Bảo vệ tài khoản của bạn.">
        <Field label="Đổi mật khẩu"><button className="ghost-btn" style={{ height: 38 }}><Icon name="refresh" size={15} />Cập nhật mật khẩu</button></Field>
        <Field label="Xác thực 2 lớp (2FA)" hint="Yêu cầu mã OTP khi đăng nhập."><Switch on={false} onChange={() => {}} /></Field>
        <Field label="Phiên đăng nhập" hint="2 thiết bị đang hoạt động."><button className="ghost-btn" style={{ height: 38 }}>Đăng xuất thiết bị khác</button></Field>
      </SettingsCard>
    </React.Fragment>
  );
}

function SettingsPage({ role, setRole, gap }) {
  const [tab, setTab] = useState('profile');
  const tabs = [
    { k: 'profile', label: 'Hồ sơ', icon: 'users' },
    { k: 'payout', label: 'Thanh toán', icon: 'wallet' },
    { k: 'notif', label: 'Thông báo', icon: 'bell' },
    { k: 'tracking', label: 'Tracking & Bảo mật', icon: 'sliders' },
  ];
  const body = {
    profile: <SettingsProfile />, payout: <SettingsPayout />,
    notif: <SettingsNotifications />, tracking: <SettingsTracking />,
  };

  return (
    <React.Fragment>
      <PageTop title="Cài đặt" sub="Quản lý hồ sơ, thanh toán, thông báo và cấu hình tracking."
        actions={<TopActions role={role} setRole={setRole}>
          <button className="ghost-btn"><Icon name="x" size={16} />Hủy</button>
          <button className="primary-btn"><Icon name="check" size={16} />Lưu thay đổi</button>
        </TopActions>} />

      <div className="grid-sec" style={{ gap: 'inherit' }}>
        <div className="span3">
          <div className="card" style={{ padding: 8, position: 'sticky', top: 20 }}>
            <div className="set-nav">
              {tabs.map((t) => (
                <button key={t.k} className={tab === t.k ? 'on' : ''} onClick={() => setTab(t.k)}>
                  <Icon name={t.icon} size={17} />{t.label}
                </button>
              ))}
            </div>
          </div>
        </div>
        <div className="span9" style={{ display: 'flex', flexDirection: 'column', gap }}>
          {body[tab]}
        </div>
      </div>
    </React.Fragment>
  );
}

window.SettingsPage = SettingsPage;
