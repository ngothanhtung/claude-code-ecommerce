/* ============================================================
   Avatar — initials avatar component
   Props:
     initials : string  — 1–2 ký tự hiển thị (vd "MA")
     size     : number  — cạnh hình vuông, px (mặc định 38)
     color    : string  — màu nền tùy chọn; mặc định gradient tím brand
   ============================================================ */
function Avatar({ initials, size = 38, color }) {
  return (
    <span className="top-avatar" style={{
      width: size, height: size, fontSize: size * 0.34,
      background: color ? `linear-gradient(135deg, ${color}, ${color}aa)` : undefined,
    }}>{initials}</span>
  );
}

window.Avatar = Avatar;
