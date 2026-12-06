/* ============================================================
   Page — Trợ giúp (Help center)
   ============================================================ */
function HelpPage({ role, setRole, gap, navigate }) {
  const [q, setQ] = useState('');

  const topics = [
    { icon: 'link', title: 'Bắt đầu nhanh', desc: 'Tạo link đầu tiên & gắn tracking trong 3 bước.', n: 8 },
    { icon: 'wallet', title: 'Hoa hồng & Payout', desc: 'Cách tính, đối soát và rút hoa hồng.', n: 12 },
    { icon: 'megaphone', title: 'Chiến dịch', desc: 'Tham gia chiến dịch và tối ưu hiệu suất.', n: 6 },
    { icon: 'chart', title: 'Báo cáo & phân tích', desc: 'Đọc số liệu click, conversion, EPC.', n: 9 },
    { icon: 'users', title: 'Quản lý CTV', desc: 'Mời, phê duyệt và phân hạng cộng tác viên.', n: 7 },
    { icon: 'sliders', title: 'API & tích hợp', desc: 'Postback, webhook và khóa API.', n: 5 },
  ];

  const faqs = [
    { q: 'Hoa hồng được tính khi nào?', a: 'Hoa hồng ghi nhận ngay khi có conversion (pending), và chuyển sang "đã chốt" sau khi nền tảng xác nhận đơn hợp lệ — thường 7–30 ngày tùy chính sách từng sàn.' },
    { q: 'Mất bao lâu để nhận tiền sau khi rút?', a: 'Yêu cầu rút được duyệt trong 1–2 ngày làm việc; tiền về tài khoản ngân hàng/ví trong vòng 24 giờ sau khi duyệt.' },
    { q: 'Vì sao một số click không tạo conversion?', a: 'Conversion phụ thuộc vào cookie window, người dùng hoàn tất đơn và đơn không bị hủy/hoàn. Kiểm tra nguồn traffic và thời gian cookie trong Cài đặt.' },
    { q: 'Tôi có thể chạy nhiều nền tảng cùng lúc?', a: 'Có. Mỗi link gắn một nền tảng & chiến dịch; số liệu được tách theo nguồn trong báo cáo.' },
    { q: 'Ngưỡng rút tối thiểu là bao nhiêu?', a: 'Mặc định 500.000₫. Bạn có thể điều chỉnh hoặc bật tự động rút trong Cài đặt → Thanh toán.' },
  ];
  const [open, setOpen] = useState(0);
  const fl = faqs.filter((f) => (f.q + f.a).toLowerCase().includes(q.toLowerCase()));

  return (
    <React.Fragment>
      <PageTop title="Trợ giúp" sub="Tài liệu, câu hỏi thường gặp và hỗ trợ trực tiếp."
        actions={<TopActions role={role} setRole={setRole}>
          <button className="primary-btn"><Icon name="send" size={16} />Liên hệ hỗ trợ</button>
        </TopActions>} />

      <div className="card balance-card" style={{ padding: '34px 32px', textAlign: 'center' }}>
        <h2 className="page-title" style={{ fontSize: 26, marginBottom: 8 }}>Chúng tôi có thể giúp gì cho bạn?</h2>
        <p className="page-sub" style={{ marginBottom: 20 }}>Tìm kiếm trong hơn 200 bài viết hướng dẫn & câu hỏi thường gặp.</p>
        <div className="table-search" style={{ height: 50, maxWidth: 560, margin: '0 auto', borderRadius: 14 }}>
          <Icon name="search" size={18} color="rgba(255,255,255,0.5)" />
          <input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Ví dụ: cách rút hoa hồng, gắn tracking..." style={{ fontSize: 14.5 }} />
        </div>
      </div>

      <h3 className="sec-title" style={{ fontSize: 16, marginTop: 4 }}>Chủ đề phổ biến</h3>
      <div className="rep-grid" style={{ gap, gridTemplateColumns: 'repeat(3,1fr)' }}>
        {topics.map((t, i) => (
          <div key={i} className="card rep-tpl">
            <span className="rep-tpl-icon"><Icon name={t.icon} size={22} color="#fff" /></span>
            <div style={{ flex: 1, minWidth: 0 }}>
              <h3 className="sec-title" style={{ fontSize: 14.5 }}>{t.title}</h3>
              <p className="card-sub" style={{ margin: '2px 0 0' }}>{t.desc}</p>
              <div className="top-meta" style={{ marginTop: 7 }}>{t.n} bài viết</div>
            </div>
            <Icon name="chevron" size={16} color="rgba(255,255,255,0.4)" style={{ transform: 'rotate(-90deg)' }} />
          </div>
        ))}
      </div>

      <div className="grid-sec" style={{ gap: 'inherit' }}>
        <div className="span8">
          <Card title="Câu hỏi thường gặp" sub={fl.length + ' kết quả'}>
            <div style={{ display: 'flex', flexDirection: 'column' }}>
              {fl.map((f, i) => (
                <div key={i} className="faq-item">
                  <button className="faq-q" onClick={() => setOpen(open === i ? -1 : i)}>
                    <span>{f.q}</span>
                    <Icon name="chevron" size={16} color="rgba(255,255,255,0.5)" style={{ transform: open === i ? 'rotate(180deg)' : 'none', transition: '.2s', flexShrink: 0 }} />
                  </button>
                  {open === i && <p className="faq-a">{f.a}</p>}
                </div>
              ))}
              {fl.length === 0 && <p className="card-sub" style={{ padding: '14px 0' }}>Không tìm thấy kết quả cho "{q}".</p>}
            </div>
          </Card>
        </div>
        <div className="span4" style={{ display: 'flex', flexDirection: 'column', gap }}>
          <Card title="Hỗ trợ trực tiếp" sub="Phản hồi trong giờ hành chính">
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              {[
                { icon: 'send', l: 'Live chat', h: 'Trực tuyến · ~2 phút', c: '#34d399' },
                { icon: 'bell', l: 'Email hỗ trợ', h: 'support@aff.vn', c: '#A68BFF' },
                { icon: 'card', l: 'Hotline', h: '1900 1234 · 8h–18h', c: '#81B1FF' },
              ].map((s, i) => (
                <div key={i} className="insight-row" style={{ cursor: 'pointer' }}>
                  <span className="kpi-icon"><Icon name={s.icon} size={16} color="#C9B6FF" /></span>
                  <div style={{ flex: 1 }}>
                    <div style={{ fontSize: 13.5, fontWeight: 600 }}>{s.l}</div>
                    <div className="top-meta" style={{ color: s.c }}>{s.h}</div>
                  </div>
                  <Icon name="external" size={15} color="rgba(255,255,255,0.35)" />
                </div>
              ))}
            </div>
          </Card>
          <Card title="Trạng thái hệ thống">
            <div style={{ display: 'flex', alignItems: 'center', gap: 10, padding: '6px 0' }}>
              <span style={{ width: 9, height: 9, borderRadius: 99, background: '#34d399', boxShadow: '0 0 0 4px rgba(52,211,153,0.18)' }}></span>
              <span style={{ fontSize: 13.5, fontWeight: 600 }}>Tất cả hệ thống hoạt động bình thường</span>
            </div>
            <p className="card-sub" style={{ marginTop: 6 }}>Tracking, API và payout đều ổn định. Cập nhật 09/06 · 14:35.</p>
          </Card>
        </div>
      </div>
    </React.Fragment>
  );
}

window.HelpPage = HelpPage;
