/* ============================================================
   StatusChip — badge trạng thái có chấm màu
   Props:
     status : string — một trong các key bên dưới (mặc định 'pending')
   Dùng tại: bảng đơn hàng (Tổng quan), Chiến dịch, Quản lý link,
   CTV, Báo cáo, Payout.
   ============================================================ */
const STATUS_MAP = {
  confirmed: { t: 'Đã chốt', c: '#34d399', b: 'rgba(52,211,153,0.14)' },
  pending: { t: 'Chờ duyệt', c: '#FF9B5E', b: 'rgba(255,155,94,0.16)' },
  rejected: { t: 'Từ chối', c: '#fb7185', b: 'rgba(251,113,133,0.14)' },
  active: { t: 'Đang chạy', c: '#34d399', b: 'rgba(52,211,153,0.14)' },
  scheduled: { t: 'Lên lịch', c: '#81B1FF', b: 'rgba(129,177,255,0.16)' },
  ended: { t: 'Đã kết thúc', c: 'rgba(255,255,255,0.6)', b: 'rgba(255,255,255,0.08)' },
  paused: { t: 'Tạm dừng', c: '#FF9B5E', b: 'rgba(255,155,94,0.16)' },
  archived: { t: 'Lưu trữ', c: 'rgba(255,255,255,0.55)', b: 'rgba(255,255,255,0.07)' },
  processing: { t: 'Đang xử lý', c: '#81B1FF', b: 'rgba(129,177,255,0.16)' },
  paid: { t: 'Đã chi trả', c: '#34d399', b: 'rgba(52,211,153,0.14)' },
  ready: { t: 'Sẵn sàng', c: '#34d399', b: 'rgba(52,211,153,0.14)' },
  suspended: { t: 'Đã khóa', c: '#fb7185', b: 'rgba(251,113,133,0.14)' },
};

function StatusChip({ status }) {
  const s = STATUS_MAP[status] || STATUS_MAP.pending;
  return <span className="status-chip" style={{ color: s.c, background: s.b }}>
    <span style={{ width: 6, height: 6, borderRadius: 99, background: s.c }}></span>{s.t}
  </span>;
}

window.StatusChip = StatusChip;
