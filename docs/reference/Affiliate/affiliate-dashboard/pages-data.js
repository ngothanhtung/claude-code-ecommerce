/* ============================================================
   Affiliate Dashboard — mock data for sub-pages
   Campaigns · Reports · Links · CTV · Products · Payout
   Vietnamese labels, VND currency. Exposed on window.AFFP
   ============================================================ */
(function () {
  // ---------------- Campaigns ----------------
  const campaigns = [
    {
      name: 'Tết Sum Vầy 2026', code: 'TET26', status: 'active', platform: 'Shopee',
      period: '01/01 – 28/02', daysLeft: 12, ctv: 84, clicks: 48210, conv: 2410,
      revenue: '612,4Tr', commission: '48,9Tr', rate: '8%', budget: 78, color: '#FF9B5E',
      progress: 72, featured: true,
      sub: 'Chiến dịch trọng điểm đầu năm — quà Tết, gia dụng, thời trang.',
    },
    {
      name: 'Hè Rực Rỡ', code: 'SUMMER', status: 'active', platform: 'Lazada',
      period: '15/05 – 31/07', daysLeft: 52, ctv: 61, clicks: 31840, conv: 1620,
      revenue: '388,1Tr', commission: '31,0Tr', rate: '8%', budget: 54, color: '#5E00FF',
      progress: 38,
    },
    {
      name: 'Flash Sale 6/6', code: 'FLASH66', status: 'ended', platform: 'Shopee',
      period: '06/06 – 06/06', daysLeft: 0, ctv: 112, clicks: 89200, conv: 5840,
      revenue: '1.204,0Tr', commission: '96,3Tr', rate: '8%', budget: 100, color: '#FF9B5E',
      progress: 100,
    },
    {
      name: 'Back to School', code: 'BTS26', status: 'scheduled', platform: 'Tiki',
      period: '01/08 – 15/09', daysLeft: 0, ctv: 0, clicks: 0, conv: 0,
      revenue: '—', commission: '—', rate: '7%', budget: 0, color: '#81B1FF',
      progress: 0, scheduledIn: 'Khởi chạy sau 38 ngày',
    },
    {
      name: 'Tài chính 9.9', code: 'FIN99', status: 'active', platform: 'Accesstrade',
      period: '20/05 – 30/09', daysLeft: 113, ctv: 38, clicks: 14920, conv: 880,
      revenue: '—', commission: '22,4Tr', rate: 'Cố định', budget: 41, color: '#A68BFF',
      progress: 24, lead: true,
    },
    {
      name: 'Beauty Week', code: 'BEAUTY', status: 'ended', platform: 'Shopee',
      period: '10/04 – 20/04', daysLeft: 0, ctv: 47, clicks: 22100, conv: 1340,
      revenue: '276,5Tr', commission: '22,1Tr', rate: '8%', budget: 100, color: '#FF9B5E',
      progress: 100,
    },
  ];

  // ---------------- Links ----------------
  const links = [
    { slug: '/r/shopee-airpods', dest: 'shopee.vn/airpods-pro-2-chinh-hang', title: 'AirPods Pro 2', campaign: 'Tết Sum Vầy', platform: 'Shopee', ctv: 'Minh Anh', clicks: 4820, conv: 142, cr: '2,95%', earned: '14,4Tr', status: 'active', created: '02/01' },
    { slug: '/r/laz-noi-chien', dest: 'lazada.vn/noi-chien-khong-dau-8l', title: 'Nồi chiên không dầu 8L', campaign: 'Hè Rực Rỡ', platform: 'Lazada', ctv: 'Thu Hà', clicks: 3140, conv: 96, cr: '3,06%', earned: '9,4Tr', status: 'active', created: '16/05' },
    { slug: '/r/tiki-sach-kd', dest: 'tiki.vn/combo-sach-kinh-doanh', title: 'Combo sách kinh doanh', campaign: 'Back to School', platform: 'Tiki', ctv: 'Đức Huy', clicks: 1980, conv: 58, cr: '2,93%', earned: '5,6Tr', status: 'paused', created: '21/04' },
    { slug: '/r/shopee-serum', dest: 'shopee.vn/serum-the-ordinary', title: 'Serum The Ordinary', campaign: 'Beauty Week', platform: 'Shopee', ctv: 'Lan Phương', clicks: 2740, conv: 89, cr: '3,25%', earned: '8,1Tr', status: 'active', created: '10/04' },
    { slug: '/r/acc-the-tin-dung', dest: 'accesstrade.vn/vib-credit-card', title: 'Mở thẻ tín dụng VIB', campaign: 'Tài chính 9.9', platform: 'Accesstrade', ctv: 'Quốc Bảo', clicks: 1240, conv: 34, cr: '2,74%', earned: '11,9Tr', status: 'active', created: '20/05' },
    { slug: '/r/laz-may-loc', dest: 'lazada.vn/may-loc-khong-khi-xiaomi', title: 'Máy lọc không khí Xiaomi', campaign: 'Hè Rực Rỡ', platform: 'Lazada', ctv: 'Thu Hà', clicks: 1620, conv: 41, cr: '2,53%', earned: '6,8Tr', status: 'active', created: '18/05' },
    { slug: '/r/tiki-tai-nghe', dest: 'tiki.vn/tai-nghe-sony-wh1000', title: 'Tai nghe Sony WH-1000XM5', campaign: 'Flash Sale 6/6', platform: 'Tiki', ctv: 'Đức Huy', clicks: 920, conv: 22, cr: '2,39%', earned: '4,2Tr', status: 'archived', created: '06/06' },
    { slug: '/r/shopee-quat', dest: 'shopee.vn/quat-dieu-hoa-mini', title: 'Quạt điều hòa mini', campaign: 'Hè Rực Rỡ', platform: 'Shopee', ctv: 'Minh Anh', clicks: 760, conv: 18, cr: '2,37%', earned: '1,9Tr', status: 'active', created: '20/05' },
  ];

  // ---------------- CTV (Collaborators) ----------------
  const ctvList = [
    { name: 'Minh Anh', handle: '@minhanh.review', avatar: 'MA', tier: 'Kim cương', joined: '03/2024', channel: 'Facebook', clicks: 24600, conv: 1142, revenue: '152,8Tr', commission: '38,2Tr', status: 'active', pct: 96 },
    { name: 'Quốc Bảo', handle: '@quocbao.tech', avatar: 'QB', tier: 'Vàng', joined: '07/2024', channel: 'TikTok', clicks: 19800, conv: 918, revenue: '126,0Tr', commission: '31,5Tr', status: 'active', pct: 78 },
    { name: 'Thu Hà', handle: '@thuha.homestyle', avatar: 'TH', tier: 'Vàng', joined: '09/2024', channel: 'Lazada Live', clicks: 16200, conv: 742, revenue: '99,2Tr', commission: '24,8Tr', status: 'active', pct: 61 },
    { name: 'Đức Huy', handle: '@duchuy.books', avatar: 'ĐH', tier: 'Bạc', joined: '11/2024', channel: 'YouTube', clicks: 11400, conv: 521, revenue: '76,4Tr', commission: '19,1Tr', status: 'active', pct: 47 },
    { name: 'Lan Phương', handle: '@lanphuong.beauty', avatar: 'LP', tier: 'Bạc', joined: '01/2025', channel: 'Facebook', clicks: 9200, conv: 418, revenue: '58,4Tr', commission: '14,6Tr', status: 'active', pct: 36 },
    { name: 'Tuấn Kiệt', handle: '@tuankiet.gear', avatar: 'TK', tier: 'Đồng', joined: '03/2025', channel: 'TikTok', clicks: 4100, conv: 162, revenue: '21,2Tr', commission: '5,3Tr', status: 'pending', pct: 16 },
    { name: 'Mỹ Linh', handle: '@mylinh.daily', avatar: 'ML', tier: 'Đồng', joined: '04/2025', channel: 'Instagram', clicks: 2800, conv: 98, revenue: '12,8Tr', commission: '3,2Tr', status: 'active', pct: 10 },
    { name: 'Hoàng Nam', handle: '@hoangnam.deals', avatar: 'HN', tier: 'Đồng', joined: '05/2025', channel: 'Zalo', clicks: 1200, conv: 31, revenue: '4,1Tr', commission: '1,0Tr', status: 'suspended', pct: 4 },
  ];

  // ---------------- Products ----------------
  const products = [
    { name: 'AirPods Pro 2 (USB-C)', platform: 'Shopee', cat: 'Công nghệ', price: '5.990.000₫', rate: '5%', payout: '299.500₫', ctv: 48, conv: 412, hot: true, color: '#FF9B5E' },
    { name: 'Serum The Ordinary Niacinamide', platform: 'Shopee', cat: 'Làm đẹp', price: '650.000₫', rate: '8%', payout: '52.000₫', ctv: 62, conv: 389, hot: true, color: '#FF9B5E' },
    { name: 'Nồi chiên không dầu 8L', platform: 'Lazada', cat: 'Gia dụng', price: '1.890.000₫', rate: '8%', payout: '151.200₫', ctv: 34, conv: 248, color: '#5E00FF' },
    { name: 'Tai nghe Sony WH-1000XM5', platform: 'Tiki', cat: 'Công nghệ', price: '7.490.000₫', rate: '6%', payout: '449.400₫', ctv: 21, conv: 132, color: '#81B1FF' },
    { name: 'Combo sách kinh doanh', platform: 'Tiki', cat: 'Sách', price: '420.000₫', rate: '8%', payout: '33.600₫', ctv: 28, conv: 196, color: '#81B1FF' },
    { name: 'Máy lọc không khí Xiaomi 4', platform: 'Lazada', cat: 'Gia dụng', price: '3.290.000₫', rate: '8%', payout: '263.200₫', ctv: 19, conv: 88, color: '#5E00FF' },
    { name: 'Mở thẻ tín dụng VIB', platform: 'Accesstrade', cat: 'Tài chính', price: 'CPA', rate: 'Cố định', payout: '350.000₫', ctv: 38, conv: 174, color: '#A68BFF' },
    { name: 'Quạt điều hòa mini', platform: 'Shopee', cat: 'Gia dụng', price: '590.000₫', rate: '6%', payout: '35.400₫', ctv: 14, conv: 64, color: '#FF9B5E' },
  ];

  // ---------------- Payout ----------------
  const payoutRequests = [
    { id: 'PO-2606-018', ctv: 'Minh Anh', avatar: 'MA', method: 'Vietcombank', acct: '•••• 4821', amount: '38.200.000₫', requested: '08/06', status: 'pending' },
    { id: 'PO-2606-017', ctv: 'Quốc Bảo', avatar: 'QB', method: 'Techcombank', acct: '•••• 1190', amount: '31.500.000₫', requested: '08/06', status: 'pending' },
    { id: 'PO-2606-016', ctv: 'Thu Hà', avatar: 'TH', method: 'MoMo', acct: '•••• 7733', amount: '24.800.000₫', requested: '07/06', status: 'processing' },
    { id: 'PO-2606-015', ctv: 'Đức Huy', avatar: 'ĐH', method: 'MB Bank', acct: '•••• 5520', amount: '19.100.000₫', requested: '06/06', status: 'paid' },
    { id: 'PO-2606-014', ctv: 'Lan Phương', avatar: 'LP', method: 'MoMo', acct: '•••• 0148', amount: '14.600.000₫', requested: '05/06', status: 'paid' },
    { id: 'PO-2606-013', ctv: 'Tuấn Kiệt', avatar: 'TK', method: 'Vietcombank', acct: '•••• 9902', amount: '5.300.000₫', requested: '04/06', status: 'paid' },
    { id: 'PO-2606-012', ctv: 'Mỹ Linh', avatar: 'ML', method: 'ZaloPay', acct: '•••• 6611', amount: '3.200.000₫', requested: '03/06', status: 'rejected' },
  ];

  const payoutMonthly = [
    { m: 'T12', v: 142 }, { m: 'T1', v: 168 }, { m: 'T2', v: 224 },
    { m: 'T3', v: 196 }, { m: 'T4', v: 248 }, { m: 'T5', v: 286 },
  ];

  // ---------------- Reports ----------------
  const reportTemplates = [
    { name: 'Hiệu suất tổng hợp', desc: 'Click, conversion, hoa hồng toàn hệ thống', icon: 'chart', range: 'Tháng 6/2026' },
    { name: 'Báo cáo theo CTV', desc: 'Xếp hạng & hiệu suất từng cộng tác viên', icon: 'users', range: 'Tháng 6/2026' },
    { name: 'Báo cáo theo nền tảng', desc: 'Phân bổ doanh thu Shopee · Lazada · Tiki', icon: 'layers', range: 'Tháng 6/2026' },
    { name: 'Đối soát hoa hồng', desc: 'Confirmed · pending · rejected chi tiết', icon: 'wallet', range: 'Tháng 6/2026' },
  ];

  const reportHistory = [
    { name: 'Hiệu suất tổng hợp — T5/2026', type: 'PDF', size: '2,4 MB', by: 'Hệ thống', date: '01/06 · 00:05', status: 'ready' },
    { name: 'Đối soát hoa hồng — T5/2026', type: 'XLSX', size: '880 KB', by: 'Quản trị viên', date: '31/05 · 18:22', status: 'ready' },
    { name: 'Báo cáo theo CTV — Q2', type: 'PDF', size: '3,1 MB', by: 'Quản trị viên', date: '28/05 · 09:40', status: 'ready' },
    { name: 'Báo cáo nền tảng — T6 (đang tạo)', type: 'XLSX', size: '—', by: 'Hệ thống', date: '09/06 · 14:30', status: 'processing' },
  ];

  const reportTraffic = [
    { name: 'Facebook', value: 38, color: '#5E00FF' },
    { name: 'TikTok', value: 29, color: '#A68BFF' },
    { name: 'YouTube', value: 18, color: '#81B1FF' },
    { name: 'Khác', value: 15, color: '#FF9B5E' },
  ];

  window.AFFP = {
    campaigns, links, ctvList, products,
    payoutRequests, payoutMonthly,
    reportTemplates, reportHistory, reportTraffic,
    tiers: {
      'Kim cương': '#81B1FF', 'Vàng': '#FF9B5E', 'Bạc': '#D4D4D4', 'Đồng': '#A68BFF',
    },
  };
})();
