/* ============================================================
   Affiliate Dashboard — SVG chart components
   Exports to window: AreaLineChart, BarChart, Funnel, Donut, Sparkline
   ============================================================ */

// smooth cubic path through points
function smoothPath(pts) {
  if (pts.length < 2) return '';
  const d = [`M ${pts[0].x} ${pts[0].y}`];
  for (let i = 0; i < pts.length - 1; i++) {
    const p0 = pts[i === 0 ? 0 : i - 1];
    const p1 = pts[i];
    const p2 = pts[i + 1];
    const p3 = pts[i + 2 > pts.length - 1 ? pts.length - 1 : i + 2];
    const cp1x = p1.x + (p2.x - p0.x) / 6;
    const cp1y = p1.y + (p2.y - p0.y) / 6;
    const cp2x = p2.x - (p3.x - p1.x) / 6;
    const cp2y = p2.y - (p3.y - p1.y) / 6;
    d.push(`C ${cp1x} ${cp1y}, ${cp2x} ${cp2y}, ${p2.x} ${p2.y}`);
  }
  return d.join(' ');
}

function fmt(n) {
  return n.toLocaleString('vi-VN');
}

/* ---------------- Area + Line dual series ---------------- */
function AreaLineChart({ data, height = 280 }) {
  const wrapRef = React.useRef(null);
  const [w, setW] = React.useState(720);
  const [hover, setHover] = React.useState(null);

  React.useEffect(() => {
    const ro = new ResizeObserver((e) => setW(e[0].contentRect.width));
    if (wrapRef.current) ro.observe(wrapRef.current);
    return () => ro.disconnect();
  }, []);

  const padL = 44, padR = 16, padT = 18, padB = 28;
  const iw = Math.max(10, w - padL - padR);
  const ih = height - padT - padB;

  const maxClick = Math.max(...data.map((d) => d.click)) * 1.15;
  const maxConv = Math.max(...data.map((d) => d.conv)) * 1.6;

  const xs = (i) => padL + (iw * i) / (data.length - 1);
  const yClick = (v) => padT + ih - (ih * v) / maxClick;
  const yConv = (v) => padT + ih - (ih * v) / maxConv;

  const clickPts = data.map((d, i) => ({ x: xs(i), y: yClick(d.click) }));
  const convPts = data.map((d, i) => ({ x: xs(i), y: yConv(d.conv) }));

  const clickLine = smoothPath(clickPts);
  const convLine = smoothPath(convPts);
  const area = `${clickLine} L ${xs(data.length - 1)} ${padT + ih} L ${padL} ${padT + ih} Z`;

  const gridVals = [0, 0.25, 0.5, 0.75, 1];

  const onMove = (e) => {
    const rect = e.currentTarget.getBoundingClientRect();
    const x = e.clientX - rect.left;
    const i = Math.round(((x - padL) / iw) * (data.length - 1));
    if (i >= 0 && i < data.length) setHover(i);
  };

  const ticks = data.map((d, i) => i).filter((i) => i % 5 === 0 || i === data.length - 1);

  return (
    <div ref={wrapRef} style={{ width: '100%', position: 'relative' }}>
      <svg width={w} height={height} style={{ display: 'block', overflow: 'visible' }}
        onMouseMove={onMove} onMouseLeave={() => setHover(null)}>
        <defs>
          <linearGradient id="areaFill" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0%" stopColor="#5E00FF" stopOpacity="0.42" />
            <stop offset="55%" stopColor="#5E00FF" stopOpacity="0.10" />
            <stop offset="100%" stopColor="#5E00FF" stopOpacity="0" />
          </linearGradient>
          <linearGradient id="clickStroke" x1="0" y1="0" x2="1" y2="0">
            <stop offset="0%" stopColor="#A68BFF" />
            <stop offset="60%" stopColor="#5E00FF" />
            <stop offset="100%" stopColor="#FF9B5E" />
          </linearGradient>
        </defs>

        {gridVals.map((g, i) => {
          const y = padT + ih - ih * g;
          const val = Math.round((maxClick * g) / 10) * 10;
          return (
            <g key={i}>
              <line x1={padL} y1={y} x2={w - padR} y2={y} stroke="rgba(255,255,255,0.06)" strokeDasharray="3 4" />
              <text x={padL - 10} y={y + 4} fontSize="10.5" textAnchor="end" fill="rgba(255,255,255,0.32)">{fmt(val)}</text>
            </g>
          );
        })}

        <path d={area} fill="url(#areaFill)" />
        <path d={clickLine} fill="none" stroke="url(#clickStroke)" strokeWidth="2.6" strokeLinecap="round" />
        <path d={convLine} fill="none" stroke="#81B1FF" strokeWidth="2" strokeLinecap="round" strokeDasharray="1 5" opacity="0.9" />

        {ticks.map((i) => (
          <text key={i} x={xs(i)} y={height - 6} fontSize="10.5" textAnchor="middle" fill="rgba(255,255,255,0.34)">{data[i].label}</text>
        ))}

        {hover != null && (
          <g>
            <line x1={xs(hover)} y1={padT} x2={xs(hover)} y2={padT + ih} stroke="rgba(166,139,255,0.5)" strokeWidth="1" />
            <circle cx={xs(hover)} cy={yClick(data[hover].click)} r="4.5" fill="#fff" stroke="#5E00FF" strokeWidth="2.5" />
            <circle cx={xs(hover)} cy={yConv(data[hover].conv)} r="3.5" fill="#81B1FF" stroke="#0b0816" strokeWidth="1.5" />
          </g>
        )}
      </svg>

      {hover != null && (
        <div style={{
          position: 'absolute', left: Math.min(Math.max(xs(hover) - 60, 4), w - 130), top: 6,
          background: 'linear-gradient(135deg,#7A2BFF,#5E00FF)', borderRadius: 12, padding: '8px 12px',
          boxShadow: '0 10px 30px rgba(94,0,255,0.45)', pointerEvents: 'none', minWidth: 118,
        }}>
          <div style={{ fontSize: 10.5, color: 'rgba(255,255,255,0.7)', marginBottom: 3 }}>Ngày {data[hover].label}</div>
          <div style={{ fontSize: 12.5, color: '#fff', display: 'flex', justifyContent: 'space-between', gap: 14 }}>
            <span>Click</span><b>{fmt(data[hover].click)}</b>
          </div>
          <div style={{ fontSize: 12.5, color: '#cfe0ff', display: 'flex', justifyContent: 'space-between', gap: 14 }}>
            <span>Conversion</span><b>{fmt(data[hover].conv)}</b>
          </div>
        </div>
      )}
    </div>
  );
}

/* ---------------- Horizontal bar chart (commission by platform) ---------------- */
function BarChart({ data, unit = 'Tr' }) {
  const max = Math.max(...data.map((d) => d.value));
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 16, paddingTop: 4 }}>
      {data.map((d, i) => (
        <div key={i}>
          <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 7 }}>
            <span style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13, color: 'rgba(255,255,255,0.82)' }}>
              <span style={{ width: 9, height: 9, borderRadius: 3, background: d.color }}></span>{d.name}
            </span>
            <span style={{ fontSize: 13, fontWeight: 700, color: '#fff' }}>{d.value.toLocaleString('vi-VN')}{unit}</span>
          </div>
          <div style={{ height: 9, borderRadius: 6, background: 'rgba(255,255,255,0.06)', overflow: 'hidden' }}>
            <div style={{
              width: `${(d.value / max) * 100}%`, height: '100%', borderRadius: 6,
              background: `linear-gradient(90deg, ${d.color}, ${d.color}cc)`,
              boxShadow: `0 0 16px ${d.color}66`, transition: 'width .8s cubic-bezier(.2,.8,.2,1)',
            }}></div>
          </div>
        </div>
      ))}
    </div>
  );
}

/* ---------------- Funnel (3 tapering stages) ---------------- */
function Funnel({ data }) {
  const colors = ['#5E00FF', '#8A4BFF', '#A68BFF'];
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 12, paddingTop: 6 }}>
      {data.map((d, i) => {
        const widthPct = 100 - i * 22;
        return (
          <div key={i} style={{ display: 'flex', alignItems: 'center', gap: 14 }}>
            <div style={{ flex: 1, display: 'flex', justifyContent: 'center' }}>
              <div style={{
                width: `${widthPct}%`, padding: '14px 18px', borderRadius: 14,
                background: `linear-gradient(135deg, ${colors[i]}, ${colors[i]}aa)`,
                boxShadow: `0 8px 26px ${colors[i]}40`, color: '#fff',
                display: 'flex', alignItems: 'center', justifyContent: 'space-between',
              }}>
                <span style={{ fontSize: 12.5, fontWeight: 600, opacity: 0.92 }}>{d.label}</span>
                <span style={{ fontSize: 17, fontWeight: 800, fontFamily: "'Be Vietnam Pro', sans-serif" }}>{d.value.toLocaleString('vi-VN')}</span>
              </div>
            </div>
            <div style={{ width: 52, textAlign: 'right' }}>
              <span style={{ fontSize: 13, fontWeight: 700, color: i === 0 ? '#A68BFF' : '#FF9B5E' }}>{d.pct}%</span>
            </div>
          </div>
        );
      })}
    </div>
  );
}

/* ---------------- Donut ---------------- */
function Donut({ data, size = 150 }) {
  const total = data.reduce((s, d) => s + d.value, 0);
  const r = size / 2 - 12;
  const c = 2 * Math.PI * r;
  let off = 0;
  const cx = size / 2, cy = size / 2;
  const main = data[0];
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 18 }}>
      <svg width={size} height={size} style={{ flexShrink: 0 }}>
        <circle cx={cx} cy={cy} r={r} fill="none" stroke="rgba(255,255,255,0.06)" strokeWidth="13" />
        {data.map((d, i) => {
          const len = (d.value / total) * c;
          const el = (
            <circle key={i} cx={cx} cy={cy} r={r} fill="none" stroke={d.color} strokeWidth="13"
              strokeDasharray={`${len} ${c - len}`} strokeDashoffset={-off}
              strokeLinecap="round" transform={`rotate(-90 ${cx} ${cy})`}
              style={{ transition: 'stroke-dasharray .8s ease' }} />
          );
          off += len;
          return el;
        })}
        <text x={cx} y={cy - 4} textAnchor="middle" fontSize="22" fontWeight="800" fill="#fff" fontFamily="'Be Vietnam Pro', sans-serif">{main.value}%</text>
        <text x={cx} y={cy + 14} textAnchor="middle" fontSize="10.5" fill="rgba(255,255,255,0.5)">{main.name}</text>
      </svg>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 9 }}>
        {data.map((d, i) => (
          <div key={i} style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 12.5 }}>
            <span style={{ width: 9, height: 9, borderRadius: 3, background: d.color }}></span>
            <span style={{ color: 'rgba(255,255,255,0.7)' }}>{d.name}</span>
            <span style={{ color: '#fff', fontWeight: 700, marginLeft: 'auto' }}>{d.value}%</span>
          </div>
        ))}
      </div>
    </div>
  );
}

/* ---------------- Mini sparkline for KPI cards ---------------- */
function Sparkline({ up = true, seed = 1, w = 76, h = 30 }) {
  const pts = React.useMemo(() => {
    let s = seed * 9301 + 49297;
    const r = () => { s = (s * 9301 + 49297) % 233280; return s / 233280; };
    const arr = [];
    let v = 0.5;
    for (let i = 0; i < 9; i++) { v = Math.min(0.95, Math.max(0.1, v + (r() - (up ? 0.38 : 0.62)) * 0.4)); arr.push(v); }
    if (up) arr[8] = Math.max(arr[8], 0.78); else arr[8] = Math.min(arr[8], 0.25);
    return arr;
  }, [up, seed]);
  const mapped = pts.map((v, i) => ({ x: (w * i) / (pts.length - 1), y: h - v * (h - 4) - 2 }));
  const color = up ? '#34d399' : '#fb7185';
  const path = smoothPath(mapped);
  return (
    <svg width={w} height={h}>
      <defs>
        <linearGradient id={`sp${seed}${up}`} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stopColor={color} stopOpacity="0.28" />
          <stop offset="100%" stopColor={color} stopOpacity="0" />
        </linearGradient>
      </defs>
      <path d={`${path} L ${w} ${h} L 0 ${h} Z`} fill={`url(#sp${seed}${up})`} />
      <path d={path} fill="none" stroke={color} strokeWidth="1.8" strokeLinecap="round" />
    </svg>
  );
}

Object.assign(window, { AreaLineChart, BarChart, Funnel, Donut, Sparkline });
