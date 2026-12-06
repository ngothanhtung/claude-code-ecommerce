/* ============================================================
   Affiliate Dashboard — mock data (Admin + CTV views)
   All currency in VND. Vietnamese labels.
   Exposed on window.AFF
   ============================================================ */
(function () {
  const rnd = (seed) => {
    // deterministic pseudo-random for stable charts
    let s = seed % 2147483647;
    if (s <= 0) s += 2147483646;
    return () => (s = (s * 16807) % 2147483647) / 2147483647;
  };

  // ---- 30-day time series (click & conversion) ----
  function series(seed, base, convBase) {
    const r = rnd(seed);
    const days = [];
    let click = base;
    let conv = convBase;
    for (let i = 0; i < 30; i++) {
      const wobble = (r() - 0.45);
      click = Math.max(4, Math.round(click + wobble * base * 0.5 + (i > 20 ? base * 0.04 : 0)));
      conv = Math.max(0, Math.round(conv + (r() - 0.45) * convBase * 0.6 + (i > 22 ? 0.3 : 0)));
      const d = new Date(2026, 4, 11 + i); // May 11 -> Jun 9
      days.push({
        label: `${d.getDate()}/${d.getMonth() + 1}`,
        click,
        conv,
      });
    }
    return days;
  }

  const PLATFORMS = [
    { key: 'shopee', name: 'Shopee', color: '#FF9B5E' },
    { key: 'lazada', name: 'Lazada', color: '#5E00FF' },
    { key: 'tiki', name: 'Tiki', color: '#81B1FF' },
    { key: 'accesstrade', name: 'Accesstrade', color: '#A68BFF' },
  ];

  // ============= ADMIN =============
  const admin = {
    greetingName: 'Quản trị viên',
    greetingSub: 'Toàn cảnh hệ thống affiliate — click, conversion và hoa hồng hôm nay.',
    kpis: [
      { key: 'click', label: 'Tổng click', value: '12.480', icon: 'mouse-pointer-click', delta: +12.4, sub: 'vs kỳ trước', spark: 'up' },
      { key: 'conv', label: 'Conversion', value: '624', icon: 'badge-check', delta: +8.1, sub: 'vs kỳ trước', accent: 'violet', spark: 'up' },
      { key: 'cr', label: 'Tỷ lệ chuyển đổi', value: '5,00%', icon: 'percent', delta: +0.4, sub: 'vs kỳ trước', spark: 'up' },
      { key: 'comm', label: 'Hoa hồng confirmed', value: '184,6Tr', icon: 'wallet', delta: +15.2, sub: 'đã chốt kỳ này', accent: 'green', spark: 'up' },
      { key: 'epc', label: 'EPC trung bình', value: '14.800₫', icon: 'zap', delta: -2.7, sub: 'mỗi click', spark: 'down' },
    ],
    pendingCommission: '46,2Tr',
    confirmedCommission: '184,6Tr',
    series: series(7, 420, 21),
    platformCommission: [
      { ...PLATFORMS[0], value: 82.4 },
      { ...PLATFORMS[1], value: 61.2 },
      { ...PLATFORMS[2], value: 28.7 },
      { ...PLATFORMS[3], value: 12.3 },
    ],
    trafficSplit: [
      { name: 'Facebook', value: 38, color: '#5E00FF' },
      { name: 'TikTok', value: 29, color: '#A68BFF' },
      { name: 'YouTube', value: 18, color: '#81B1FF' },
      { name: 'Khác', value: 15, color: '#FF9B5E' },
    ],
    funnel: [
      { label: 'Click', value: 12480, pct: 100 },
      { label: 'Conversion', value: 624, pct: 5.0 },
      { label: 'Confirmed', value: 472, pct: 3.78 },
    ],
    topTitle: 'Top CTV theo doanh thu',
    top: [
      { name: 'Minh Anh', meta: '142 đơn · Shopee', value: '38,2Tr', pct: 92, avatar: 'MA' },
      { name: 'Quốc Bảo', meta: '118 đơn · TikTok', value: '31,5Tr', pct: 78, avatar: 'QB' },
      { name: 'Thu Hà', meta: '96 đơn · Lazada', value: '24,8Tr', pct: 61, avatar: 'TH' },
      { name: 'Đức Huy', meta: '74 đơn · YouTube', value: '19,1Tr', pct: 47, avatar: 'ĐH' },
      { name: 'Lan Phương', meta: '58 đơn · Facebook', value: '14,6Tr', pct: 36, avatar: 'LP' },
    ],
    clicks: [
      { time: '09/06 · 14:32', slug: '/r/shopee-airpods', ctv: 'Minh Anh', platform: 'Shopee', device: 'iPhone 15', os: 'iOS 17', browser: 'Safari', country: 'VN', ref: 'facebook.com' },
      { time: '09/06 · 14:18', slug: '/r/laz-noi-chien', ctv: 'Thu Hà', platform: 'Lazada', device: 'Galaxy S24', os: 'Android 14', browser: 'Chrome', country: 'VN', ref: 'tiktok.com' },
      { time: '09/06 · 13:55', slug: '/r/tiki-sach-kd', ctv: 'Đức Huy', platform: 'Tiki', device: 'MacBook Pro', os: 'macOS', browser: 'Chrome', country: 'VN', ref: 'youtube.com' },
      { time: '09/06 · 13:40', slug: '/r/shopee-serum', ctv: 'Lan Phương', platform: 'Shopee', device: 'iPhone 13', os: 'iOS 16', browser: 'Safari', country: 'VN', ref: 'instagram.com' },
      { time: '09/06 · 13:12', slug: '/r/acc-the-tin-dung', ctv: 'Quốc Bảo', platform: 'Accesstrade', device: 'Redmi Note', os: 'Android 13', browser: 'Chrome', country: 'VN', ref: 'tiktok.com' },
      { time: '09/06 · 12:48', slug: '/r/shopee-airpods', ctv: 'Minh Anh', platform: 'Shopee', device: 'iPad Air', os: 'iPadOS', browser: 'Safari', country: 'VN', ref: 'zalo.me' },
      { time: '09/06 · 12:30', slug: '/r/laz-may-loc', ctv: 'Thu Hà', platform: 'Lazada', device: 'Galaxy A54', os: 'Android 14', browser: 'Samsung', country: 'VN', ref: 'facebook.com' },
      { time: '09/06 · 12:05', slug: '/r/tiki-tai-nghe', ctv: 'Đức Huy', platform: 'Tiki', device: 'Windows PC', os: 'Windows 11', browser: 'Edge', country: 'VN', ref: 'google.com' },
    ],
    conversions: [
      { date: '09/06', slug: '/r/shopee-airpods', ctv: 'Minh Anh', product: 'AirPods Pro 2', platform: 'Shopee', order: '5.990.000₫', comm: '299.500₫', status: 'confirmed' },
      { date: '09/06', slug: '/r/laz-noi-chien', ctv: 'Thu Hà', product: 'Nồi chiên không dầu', platform: 'Lazada', order: '1.890.000₫', comm: '151.200₫', status: 'pending' },
      { date: '08/06', slug: '/r/shopee-serum', ctv: 'Lan Phương', product: 'Serum The Ordinary', platform: 'Shopee', order: '650.000₫', comm: '52.000₫', status: 'confirmed' },
      { date: '08/06', slug: '/r/acc-the-tin-dung', ctv: 'Quốc Bảo', product: 'Mở thẻ tín dụng VIB', platform: 'Accesstrade', order: '—', comm: '350.000₫', status: 'confirmed' },
      { date: '08/06', slug: '/r/tiki-sach-kd', ctv: 'Đức Huy', product: 'Combo sách kinh doanh', platform: 'Tiki', order: '420.000₫', comm: '33.600₫', status: 'rejected' },
      { date: '07/06', slug: '/r/laz-may-loc', ctv: 'Thu Hà', product: 'Máy lọc không khí', platform: 'Lazada', order: '3.290.000₫', comm: '263.200₫', status: 'pending' },
      { date: '07/06', slug: '/r/shopee-airpods', ctv: 'Minh Anh', product: 'AirPods Pro 2', platform: 'Shopee', order: '5.990.000₫', comm: '299.500₫', status: 'confirmed' },
    ],
  };

  // ============= CTV (Minh Anh) =============
  const ctv = {
    greetingName: 'Minh Anh',
    greetingSub: 'Đây là hiệu suất tiếp thị của riêng bạn — chỉ bạn mới thấy dữ liệu này.',
    kpis: [
      { key: 'click', label: 'Click của tôi', value: '2.146', icon: 'mouse-pointer-click', delta: +18.6, sub: 'vs kỳ trước', spark: 'up' },
      { key: 'conv', label: 'Conversion', value: '142', icon: 'badge-check', delta: +11.2, sub: 'vs kỳ trước', accent: 'violet', spark: 'up' },
      { key: 'cr', label: 'Tỷ lệ chuyển đổi', value: '6,62%', icon: 'percent', delta: +1.1, sub: 'vs kỳ trước', spark: 'up' },
      { key: 'comm', label: 'Hoa hồng confirmed', value: '38,2Tr', icon: 'wallet', delta: +22.4, sub: 'đã chốt kỳ này', accent: 'green', spark: 'up' },
      { key: 'epc', label: 'EPC của tôi', value: '17.800₫', icon: 'zap', delta: +4.3, sub: 'mỗi click', spark: 'up' },
    ],
    pendingCommission: '6,4Tr',
    confirmedCommission: '38,2Tr',
    series: series(31, 72, 4.6),
    platformCommission: [
      { ...PLATFORMS[0], value: 21.6 },
      { ...PLATFORMS[2], value: 9.4 },
      { ...PLATFORMS[1], value: 5.1 },
      { ...PLATFORMS[3], value: 2.1 },
    ],
    trafficSplit: [
      { name: 'Facebook', value: 52, color: '#5E00FF' },
      { name: 'Zalo', value: 24, color: '#A68BFF' },
      { name: 'TikTok', value: 16, color: '#81B1FF' },
      { name: 'Khác', value: 8, color: '#FF9B5E' },
    ],
    funnel: [
      { label: 'Click', value: 2146, pct: 100 },
      { label: 'Conversion', value: 142, pct: 6.62 },
      { label: 'Confirmed', value: 119, pct: 5.54 },
    ],
    topTitle: 'Top sản phẩm của tôi',
    top: [
      { name: 'AirPods Pro 2', meta: '48 đơn · Shopee', value: '14,4Tr', pct: 94, avatar: 'AP' },
      { name: 'Serum The Ordinary', meta: '39 đơn · Shopee', value: '8,1Tr', pct: 64, avatar: 'SE' },
      { name: 'Combo sách KD', meta: '28 đơn · Tiki', value: '5,6Tr', pct: 44, avatar: 'SA' },
      { name: 'Nồi chiên không dầu', meta: '17 đơn · Lazada', value: '4,2Tr', pct: 33, avatar: 'NC' },
      { name: 'Thẻ tín dụng VIB', meta: '10 đơn · Accesstrade', value: '3,5Tr', pct: 27, avatar: 'TT' },
    ],
    clicks: admin.clicks.filter((c) => c.ctv === 'Minh Anh').concat([
      { time: '09/06 · 11:20', slug: '/r/shopee-serum', ctv: 'Minh Anh', platform: 'Shopee', device: 'iPhone 15', os: 'iOS 17', browser: 'Safari', country: 'VN', ref: 'facebook.com' },
      { time: '09/06 · 10:48', slug: '/r/tiki-sach-kd', ctv: 'Minh Anh', platform: 'Tiki', device: 'MacBook Air', os: 'macOS', browser: 'Chrome', country: 'VN', ref: 'zalo.me' },
      { time: '08/06 · 22:10', slug: '/r/shopee-airpods', ctv: 'Minh Anh', platform: 'Shopee', device: 'iPhone 15', os: 'iOS 17', browser: 'Instagram', country: 'VN', ref: 'instagram.com' },
    ]),
    conversions: admin.conversions.filter((c) => c.ctv === 'Minh Anh').concat([
      { date: '06/06', slug: '/r/shopee-serum', ctv: 'Minh Anh', product: 'Serum The Ordinary', platform: 'Shopee', order: '650.000₫', comm: '52.000₫', status: 'confirmed' },
      { date: '05/06', slug: '/r/tiki-sach-kd', ctv: 'Minh Anh', product: 'Combo sách kinh doanh', platform: 'Tiki', order: '420.000₫', comm: '33.600₫', status: 'pending' },
    ]),
  };

  window.AFF = {
    admin, ctv, PLATFORMS,
    campaigns: ['Tất cả chiến dịch', 'Tết 2026', 'Hè rực rỡ', 'Flash Sale 6/6', 'Back to School'],
    platformsFilter: ['Tất cả nền tảng', 'Shopee', 'Lazada', 'Tiki', 'Accesstrade'],
    ctvFilter: ['Tất cả CTV', 'Minh Anh', 'Quốc Bảo', 'Thu Hà', 'Đức Huy', 'Lan Phương'],
    ranges: ['7 ngày', '30 ngày', '90 ngày'],
  };
})();
