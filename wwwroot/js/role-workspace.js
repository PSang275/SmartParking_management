/**
 * SmartPark — Dedicated Role Workspaces Controller
 * - TECHNICIAN (/Workspace/technician): 12 VinFast EV chargers (auto-sync maintenance notes),
 *   Maintenance lock/unlock, Fixed 24/7 B1 PCCC monitoring, Live dispatch notifications from Manager
 * - MANAGER (/Workspace/manager): Real-time 150-slot occupancy, Overtime vehicles,
 *   Incident dispatch with locked slot/zone from overtime, empty description, and live Staff dropdown
 * - ACCOUNTANT (/Workspace/accountant): Flexible period filter (Day/Month/Year/Custom range),
 *   4 separated revenue streams, Chart.js charts, PDF Invoice Print, Styled Excel export with Grand Total
 */
(() => {
  'use strict';

  const init = window.__WS_INITIAL__ || {};
  const state = {
    role: init.role || 'MANAGER',
    zones: init.zones || [],
    slots: init.slots || [],
    bookings: init.bookings || [],
    sessions: init.sessions || [],
    monthlyPasses: init.monthlyPasses || [],
    chargers: init.chargers || [],
    incidents: init.incidents || [],
    users: init.users || [],
    shiftHandovers: init.shiftHandovers || [],
    shiftAssignments: init.shiftAssignments || [],
    pcccReports: init.pcccReports || [],
    maintenanceProofs: init.maintenanceProofs || [],
    pricing: init.pricing || { pccc_basement_ev_lock: true, ev_kwh_rate: 4500 },
    accPeriod: { preset: 'month', from: '', to: '' }
  };

  let barChart = null;
  let doughnutChart = null;
  let pcccDraftPhoto = '';
  let techProofDraftPhoto = '';
  let techProofSubmitCallback = null;
  let techProofContextLabel = 'Thiết bị bãi xe';

  const $ = (id) => document.getElementById(id);
  const esc = (v) => String(v ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  const vnd = (n) => `${Math.round(Number(n) || 0).toLocaleString('vi-VN')}đ`;
  const fmtTime = (iso) => iso ? new Date(iso).toLocaleString('vi-VN', { hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit', year: 'numeric' }) : '—';
  const fmtDate = (iso) => iso ? new Date(iso).toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric' }) : '—';
  const toYmd = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;

  function toast(msg) {
    const box = $('toast-container');
    if (!box) return;
    const el = document.createElement('div');
    el.className = 'toast-msg';
    el.textContent = msg;
    box.appendChild(el);
    setTimeout(() => el.remove(), 3600);
  }

  function makeQrSvg(text) {
    if (typeof window.qrcode === 'function') {
      const qr = window.qrcode(0, 'M');
      qr.addData(String(text || 'SMARTPARK'));
      qr.make();
      return qr.createSvgTag({ cellSize: 3, margin: 1 });
    }
    return '';
  }

  function getCurrentAuthUser() {
    try {
      return JSON.parse(localStorage.getItem('smartpark_auth_user') || 'null');
    } catch { return null; }
  }

  async function refreshState() {
    try {
      const res = await fetch('/api/state');
      if (!res.ok) return;
      const data = await res.json();
      if (data.serverBootId && localStorage.getItem('smartpark_boot_id') && localStorage.getItem('smartpark_boot_id') !== data.serverBootId) {
        localStorage.removeItem('smartpark_auth_user');
        localStorage.removeItem('smartpark_boot_id');
      }
      state.zones = data.zones || state.zones;
      state.slots = data.slots || state.slots;
      state.bookings = data.bookings || state.bookings;
      state.sessions = data.sessions || state.sessions;
      state.monthlyPasses = data.monthlyPasses || state.monthlyPasses;
      state.chargers = data.chargers || state.chargers;
      state.incidents = data.incidents || state.incidents;
      state.users = data.users || state.users;
      state.shiftHandovers = data.shiftHandovers || state.shiftHandovers;
      state.shiftAssignments = data.shiftAssignments || state.shiftAssignments;
      state.pcccReports = data.pcccReports || state.pcccReports;
      state.maintenanceProofs = data.maintenanceProofs || state.maintenanceProofs;
      state.pricing = data.pricing || state.pricing;
      renderRoleWorkspace();
    } catch {}
  }

  // =========================================================================
  // PHOTO COMPRESSION, SAMPLE FIELD SNAPSHOT & LIGHTBOX HELPERS
  // =========================================================================
  function compressImageFileToDataUrl(file) {
    return new Promise((resolve, reject) => {
      if (!file) { reject(new Error('Chưa chọn tệp ảnh')); return; }
      const reader = new FileReader();
      reader.onerror = () => reject(new Error('Không đọc được tệp ảnh'));
      reader.onload = () => {
        const img = new Image();
        img.onerror = () => reject(new Error('Tệp không phải hình ảnh hợp lệ'));
        img.onload = () => {
          const maxW = 840;
          const scale = img.width > maxW ? (maxW / img.width) : 1;
          const canvas = document.createElement('canvas');
          canvas.width = Math.max(1, Math.round(img.width * scale));
          canvas.height = Math.max(1, Math.round(img.height * scale));
          const ctx = canvas.getContext('2d');
          ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
          resolve(canvas.toDataURL('image/jpeg', 0.8));
        };
        img.src = reader.result;
      };
      reader.readAsDataURL(file);
    });
  }

  function generateSampleProofPhoto(kind, targetLabel, actorName) {
    const canvas = document.createElement('canvas');
    canvas.width = 640;
    canvas.height = 380;
    const ctx = canvas.getContext('2d');

    const grad = ctx.createLinearGradient(0, 0, 640, 380);
    grad.addColorStop(0, kind === 'PCCC' ? '#064E3B' : '#0D2549');
    grad.addColorStop(1, kind === 'PCCC' ? '#0F766E' : '#1E3A8A');
    ctx.fillStyle = grad;
    ctx.fillRect(0, 0, 640, 380);

    ctx.fillStyle = 'rgba(255,255,255,0.08)';
    ctx.strokeStyle = 'rgba(255,255,255,0.22)';
    ctx.lineWidth = 1.5;
    ctx.beginPath();
    ctx.roundRect(24, 24, 592, 332, 16);
    ctx.fill();
    ctx.stroke();

    ctx.fillStyle = kind === 'PCCC' ? '#10B981' : '#3B82F6';
    ctx.beginPath();
    ctx.roundRect(44, 44, 245, 32, 16);
    ctx.fill();
    ctx.fillStyle = '#FFFFFF';
    ctx.font = 'bold 13px Segoe UI, Arial';
    ctx.fillText(kind === 'PCCC' ? 'ẢNH HIỆN TRƯỜNG PCCC B1' : 'ẢNH NGHIỆM THU KỸ THUẬT', 64, 65);

    ctx.fillStyle = '#FFFFFF';
    ctx.font = 'bold 23px Segoe UI, Arial';
    ctx.fillText(targetLabel || (kind === 'PCCC' ? 'Kiểm tra An toàn PCCC Ca trực' : 'Khắc phục & Mở lại thiết bị'), 44, 126);

    ctx.fillStyle = '#E2E8F0';
    ctx.font = '15px Segoe UI, Arial';
    const ts = fmtTime(new Date().toISOString());
    ctx.fillText(`• Thời gian chụp thực tế: ${ts}`, 44, 168);
    ctx.fillText(`• Kỹ thuật viên thực hiện: ${actorName || 'Trần Kỹ Thuật'}`, 44, 198);
    ctx.fillText(
      kind === 'PCCC'
        ? '• 16/16 cảm biến khói OK (27.5°C) • 06 bình Lithium vạch xanh'
        : '• Đã kiểm tra đo đạc an toàn điện, vận hành thử ổn định 100%',
      44, 228
    );

    ctx.fillStyle = 'rgba(15,23,42,0.55)';
    ctx.beginPath();
    ctx.roundRect(44, 260, 552, 70, 12);
    ctx.fill();
    ctx.fillStyle = '#34D399';
    ctx.font = 'bold 14.5px Segoe UI, Arial';
    ctx.fillText('✓ ĐÃ XÁC THỰC HIỆN TRƯỜNG — ĐỒNG BỘ GỬI QUẢN LÝ CA DUYỆT', 62, 290);
    ctx.fillStyle = '#94A3B8';
    ctx.font = '12.5px Segoe UI, Arial';
    ctx.fillText('SmartPark Operations • Khu Đô Thị Trung Tâm TP.HCM', 62, 314);

    return canvas.toDataURL('image/jpeg', 0.85);
  }

  function openPhotoLightbox(title, meta, imgUrl, details) {
    const dlg = $('ws-photo-lightbox');
    if (!dlg || !imgUrl) return;
    if ($('lb-title')) $('lb-title').textContent = title || 'Ảnh minh chứng hiện trường';
    if ($('lb-meta')) $('lb-meta').textContent = meta || '';
    if ($('lb-img')) $('lb-img').src = imgUrl;
    if ($('lb-details')) $('lb-details').innerHTML = details || '';
    if (!dlg.open) dlg.showModal();
  }

  function updateTechProofConfirmState() {
    const noteOk = Boolean($('tp-note')?.value?.trim());
    const photoOk = Boolean(techProofDraftPhoto);
    if ($('btn-tp-confirm')) $('btn-tp-confirm').disabled = !(noteOk && photoOk);
    if ($('tp-photo-status')) {
      $('tp-photo-status').textContent = photoOk ? 'Đã đính kèm ảnh' : 'Bắt buộc đính kèm';
      $('tp-photo-status').className = `ws-pill ${photoOk ? 'ws-pill-green' : 'ws-pill-amber'}`;
    }
  }

  function openTechProofModal({ title, subtitle, defaultNote, targetLabel, onConfirm }) {
    const dlg = $('tech-proof-dialog');
    if (!dlg) return;
    techProofDraftPhoto = '';
    techProofSubmitCallback = onConfirm;
    techProofContextLabel = targetLabel || title || 'Nghiệm thu kỹ thuật';
    if ($('tp-title')) $('tp-title').textContent = title || 'Nghiệm thu Khắc phục Kỹ thuật';
    if ($('tp-subtitle')) $('tp-subtitle').textContent = subtitle || 'Bắt buộc ghi nội dung khắc phục và đính kèm ảnh chụp sau sửa chữa để gửi Quản lý ca kiểm tra.';
    if ($('tp-note')) $('tp-note').value = defaultNote || '';
    if ($('tp-file-input')) $('tp-file-input').value = '';
    if ($('tp-preview-wrap')) $('tp-preview-wrap').hidden = true;
    if ($('tp-error')) $('tp-error').hidden = true;
    updateTechProofConfirmState();
    if (!dlg.open) dlg.showModal();
    setTimeout(() => $('tp-note')?.focus(), 50);
  }

  function switchPane(paneId) {
    document.querySelectorAll('[data-ws-tab]').forEach((b) => {
      b.classList.toggle('is-active', b.getAttribute('data-ws-tab') === paneId);
    });
    document.querySelectorAll('[data-ws-pane]').forEach((p) => {
      p.hidden = p.getAttribute('data-ws-pane') !== paneId;
    });
    if (paneId === 'acc-charts') renderAccountantCharts();
  }

  // =========================================================================
  // 2-WAY DISPATCH ALERTS BELL DROPDOWN (Manager -> Technician / Accountant)
  // =========================================================================
  function renderStaffDispatchAlerts() {
    const box = $('ws-dispatch-alerts');
    const badge = $('ws-bell-badge');
    const countLbl = $('ws-bell-count-lbl');
    if (!box) return;
    if (state.role === 'MANAGER') return;

    const auth = getCurrentAuthUser();
    const myUsername = (auth?.username || (state.role === 'TECHNICIAN' ? 'technician' : 'accountant')).toLowerCase();

    const myOpen = state.incidents.filter((i) =>
      i.status === 'OPEN' &&
      ((i.assigned_username || '').toLowerCase() === myUsername || (i.assigned_role || '').toUpperCase() === state.role)
    );

    if (badge) {
      badge.textContent = String(myOpen.length);
      badge.hidden = myOpen.length === 0;
    }
    if (countLbl) {
      countLbl.textContent = `${myOpen.length} chưa xử lý`;
    }

    if (!myOpen.length) {
      box.innerHTML = '<div class="ws-bell-dd-empty">Hiện không có lệnh điều phối nào đang chờ xử lý.</div>';
      return;
    }

    box.innerHTML = myOpen.map((i) => `
      <div class="ws-bell-dd-item ${i.severity === 'HIGH' ? 'is-high' : ''}">
        <div style="display:flex;align-items:center;justify-content:space-between;gap:8px;">
          <strong style="color:${i.severity === 'HIGH' ? '#B91C1C' : '#B45309'};font-size:12.5px;" class="num">
            #${i.id} • Vị trí ${esc(i.slot_code)} (${esc(i.zone_code)})
          </strong>
          <span class="ws-pill ${i.severity === 'HIGH' ? 'ws-pill-red' : 'ws-pill-amber'}">${i.severity === 'HIGH' ? 'KHẨN CẤP' : 'ĐIỀU PHỐI'}</span>
        </div>
        <div style="font-size:13px;color:var(--text);line-height:1.4;">${esc(i.title)}</div>
        <div style="display:flex;align-items:center;justify-content:space-between;gap:8px;flex-wrap:wrap;">
          <span style="font-size:11.5px;color:var(--text-3);" class="num">Phát lệnh: ${fmtTime(i.created_at)}</span>
          <button type="button" class="btn btn-primary" style="height:32px;padding:0 12px;font-size:12px;" data-ws-resolve-inc="${i.id}">Xác nhận Đã xử lý</button>
        </div>
      </div>
    `).join('');

    box.querySelectorAll('[data-ws-resolve-inc]').forEach((btn) => {
      btn.addEventListener('click', async () => {
        const id = Number(btn.getAttribute('data-ws-resolve-inc'));
        const inc = state.incidents.find((x) => x.id === id);
        const auth = getCurrentAuthUser();
        const actor = auth?.fullName || (state.role === 'TECHNICIAN' ? 'Trần Kỹ Thuật' : 'Lê Thị Thu Ngân');

        if (state.role === 'TECHNICIAN') {
          if ($('ws-bell-dropdown')) $('ws-bell-dropdown').hidden = true;
          openTechProofModal({
            title: `Nghiệm thu Khắc phục Sự cố #${id} (${inc?.slot_code || ''})`,
            subtitle: `Nội dung sự cố: "${inc?.title || ''}". Bắt buộc đính kèm ảnh chụp sau khi khắc phục để Quản lý ca kiểm tra.`,
            defaultNote: `Đã kiểm tra & khắc phục hoàn tất sự cố tại ${inc?.slot_code || 'bãi xe'}`,
            targetLabel: `Sự cố #${id} — ${inc?.slot_code || ''}`,
            onConfirm: async (note, photo) => {
              const res = await fetch(`/api/manager/incidents/${id}/resolve`, {
                method: 'PUT',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ resolutionNote: note, proofImage: photo, resolvedBy: actor, requireProof: true })
              });
              const data = await res.json();
              if (!res.ok) throw new Error(data.message || 'Không thể đóng sự cố.');
              toast(data.message || 'Đã gửi ảnh nghiệm thu & hoàn tất sự cố tới Quản lý ca.');
              await refreshState();
            }
          });
          return;
        }

        btn.disabled = true;
        const res = await fetch(`/api/manager/incidents/${id}/resolve`, {
          method: 'PUT',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ resolvedBy: actor })
        });
        const data = await res.json();
        toast(data.message || 'Đã xác nhận hoàn tất sự cố và đồng bộ về Quản lý ca.');
        await refreshState();
      });
    });
  }

  // =========================================================================
  // ACCOUNTANT DATE RANGE HELPERS
  // =========================================================================
  function getPresetRange(preset) {
    const now = new Date();
    if (preset === 'today') {
      const d = toYmd(now);
      return { from: d, to: d };
    }
    if (preset === 'month') {
      const first = new Date(now.getFullYear(), now.getMonth(), 1);
      return { from: toYmd(first), to: toYmd(now) };
    }
    if (preset === 'year') {
      const first = new Date(now.getFullYear(), 0, 1);
      return { from: toYmd(first), to: toYmd(now) };
    }
    return { from: '', to: '' };
  }

  function isInDateRange(iso, fromYmd, toYmdVal) {
    if (!iso) return false;
    const d = toYmd(new Date(iso));
    if (fromYmd && d < fromYmd) return false;
    if (toYmdVal && d > toYmdVal) return false;
    return true;
  }

  function getAccountantPeriodData(fromYmd, toYmdVal) {
    const completedSessions = state.sessions.filter((s) =>
      s.status === 'COMPLETED' && isInDateRange(s.check_out_time || s.check_in_time, fromYmd, toYmdVal)
    );
    const passes = state.monthlyPasses.filter((m) =>
      m.status === 'ACTIVE' && isInDateRange(m.created_at || m.start_date, fromYmd, toYmdVal)
    );

    const baseRev = completedSessions.reduce((a, s) => a + (s.base_fee || (!s.ev_charging_fee && !s.overtime_fee ? s.fee_amount : 0)), 0);
    const evRev = completedSessions.reduce((a, s) => a + (s.ev_charging_fee || 0) + (s.idle_fee || 0), 0);
    const overtimeRev = completedSessions.reduce((a, s) => a + (s.overtime_fee || 0), 0);
    const turnTotal = completedSessions.reduce((a, s) => a + (s.fee_amount || 0), 0);
    const passRev = passes.reduce((a, m) => a + (m.total_amount || 0), 0);
    const grandTotal = turnTotal + passRev;

    return { completedSessions, passes, baseRev, evRev, overtimeRev, turnTotal, passRev, grandTotal };
  }

  function describeRange(fromYmd, toYmdVal) {
    if (fromYmd && toYmdVal) {
      if (fromYmd === toYmdVal) return `Ngày ${fmtDate(fromYmd)}`;
      return `Từ ${fmtDate(fromYmd)} → ${fmtDate(toYmdVal)}`;
    }
    if (fromYmd) return `Từ ${fmtDate(fromYmd)} đến hiện tại`;
    if (toYmdVal) return `Đến hết ${fmtDate(toYmdVal)}`;
    return 'Tất cả thời gian';
  }

  function buildExportUrl(fromYmd, toYmdVal) {
    const params = new URLSearchParams();
    if (fromYmd) params.set('from', fromYmd);
    if (toYmdVal) params.set('to', toYmdVal);
    const qs = params.toString();
    return qs ? `/api/accountant/export-excel?${qs}` : '/api/accountant/export-excel';
  }

  function isSessionOvertime(s, graceMins = 15) {
    if (s.is_monthly_pass) return { overtime: false, kind: 'MONTHLY' };
    const bk = s.booking_id
      ? state.bookings.find((b) => b.id === s.booking_id)
      : state.bookings.find((b) => b.status === 'CHECKED_IN' && b.slot_code === s.slot_code && b.license_plate === s.license_plate);
    if (!bk || !bk.end_time) return { overtime: false, kind: 'WALKIN' };
    const endMs = new Date(bk.end_time).getTime();
    const diffMins = Math.round((Date.now() - endMs) / 60000);
    return { overtime: diffMins > graceMins, overMins: Math.max(0, diffMins), kind: 'BOOKING', expectedEnd: bk.end_time };
  }

  function fmtPaymentMethod(method) {
    const m = (method || '').toUpperCase();
    if (m === 'QR_TRANSFER') return 'Chuyển khoản QR';
    if (m === 'CASH') return 'Tiền mặt';
    if (m === 'MONTHLY_PASS') return 'Vé tháng (0đ)';
    if (m === 'PENDING') return 'Chờ thanh toán';
    return m || '—';
  }

  function renderKpis() {
    const kpiGrid = $('ws-kpi-grid');
    if (!kpiGrid) return;

    const total = state.slots.length;
    const avail = state.slots.filter((s) => s.status === 'AVAILABLE').length;
    const busy = state.slots.filter((s) => s.status === 'OCCUPIED' || s.status === 'RESERVED').length;
    const maint = state.slots.filter((s) => s.status === 'MAINTENANCE').length;

    if (state.role === 'TECHNICIAN') {
      const chgOnline = state.chargers.filter((c) => c.status !== 'MAINTENANCE').length;
      const chgActive = state.chargers.filter((c) => c.status === 'CHARGING').length;
      const myTasks = state.incidents.filter((i) => i.status === 'OPEN' && i.assigned_role === 'TECHNICIAN').length;
      kpiGrid.innerHTML = `
        <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Trụ sạc EV sẵn sàng</span></div><div class="kpi-value kpi-value-blue num">${chgOnline}/${state.chargers.length}</div><div class="kpi-sub">Đang sạc thực tế: ${chgActive} trụ</div></article>
        <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Ô đang khóa bảo trì</span></div><div class="kpi-value num">${maint}</div><div class="kpi-sub">Trên tổng ${total} vị trí</div></article>
        <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Lệnh điều phối chờ xử lý</span></div><div class="kpi-value kpi-value-blue num">${myTasks}</div><div class="kpi-sub">Từ Quản lý ca trực</div></article>
        <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">An toàn PCCC Hầm B1</span></div><div class="kpi-value kpi-value-green">KHÓA 24/7</div><div class="kpi-sub">Chặn cứng xe điện xuống hầm</div></article>
      `;
      return;
    }

    if (state.role === 'MANAGER') {
      const onDutyList = state.shiftAssignments.filter((s) => s.status === 'ON_DUTY');
      const disputedCnt = state.shiftHandovers.filter((h) => h.status === 'DISPUTED').length;
      const pendingAck = state.shiftHandovers.filter((h) => h.status === 'PENDING_ACK').length;
      const activeSess = state.sessions.filter((s) => s.status === 'ACTIVE');
      const graceMins = state.pricing?.overtime_grace_minutes || 15;
      const overtimeCount = activeSess.filter((s) => isSessionOvertime(s, graceMins).overtime).length;
      const openInc = state.incidents.filter((i) => i.status === 'OPEN').length;
      kpiGrid.innerHTML = `
        <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Nhân sự đang trực ca</span></div><div class="kpi-value kpi-value-blue num">${onDutyList.length} NV</div><div class="kpi-sub num">Tổng ${state.shiftAssignments.length} phân công 3 ca</div></article>
        <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Bàn giao cần can thiệp</span></div><div class="kpi-value ${disputedCnt > 0 ? 'kpi-value-blue' : 'kpi-value-green'} num">${disputedCnt}</div><div class="kpi-sub num">Đang chờ NV ca sau nhận: ${pendingAck}</div></article>
        <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Xe quá giờ cảnh báo</span></div><div class="kpi-value num">${overtimeCount}</div><div class="kpi-sub">Trên ${activeSess.length} xe đang đỗ</div></article>
        <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Sự cố đang điều phối</span></div><div class="kpi-value kpi-value-blue num">${openInc}</div><div class="kpi-sub">Ô trống sẵn sàng: ${avail}/${total}</div></article>
      `;
      return;
    }

    // ACCOUNTANT — 5 KPI tách rõ các nguồn thu theo đúng kỳ Ngày / Tháng / Năm / Khoảng ngày
    const { from, to } = state.accPeriod;
    const pData = getAccountantPeriodData(from, to);
    const periodText = describeRange(from, to);

    if ($('acc-header-export-btn')) $('acc-header-export-btn').setAttribute('href', buildExportUrl(from, to));
    if ($('acc-chart-period-label')) $('acc-chart-period-label').textContent = `Kỳ thống kê: ${periodText}`;

    kpiGrid.innerHTML = `
      <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Tổng doanh thu kỳ</span></div><div class="kpi-value kpi-value-blue num">${vnd(pData.grandTotal)}</div><div class="kpi-sub">${esc(periodText)}</div></article>
      <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Phí gửi xe theo lượt</span></div><div class="kpi-value kpi-value-green num">${vnd(pData.baseRev)}</div><div class="kpi-sub num">${pData.completedSessions.length} lượt đã thanh toán</div></article>
      <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Doanh thu sạc điện EV</span></div><div class="kpi-value kpi-value-blue num">${vnd(pData.evRev)}</div><div class="kpi-sub">Điện kWh &amp; phí chiếm trụ</div></article>
      <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Phụ phí quá giờ (1.5x)</span></div><div class="kpi-value num">${vnd(pData.overtimeRev)}</div><div class="kpi-sub">Vượt 15p ân hạn đặt trước</div></article>
      <article class="kpi-card"><div class="kpi-top"><span class="kpi-label">Gói vé tháng cố định</span></div><div class="kpi-value kpi-value-blue num">${vnd(pData.passRev)}</div><div class="kpi-sub num">${pData.passes.length} hợp đồng phát sinh kỳ</div></article>
    `;
  }

  // =========================================================================
  // TECHNICIAN WORKSPACE
  // =========================================================================
  const DEFAULT_CHARGER_NOTES = {
    MAINTENANCE: 'Đang bảo trì kỹ thuật — Tạm ngưng cấp nguồn sạc',
    ONLINE: 'Hoạt động ổn định — Sẵn sàng đón xe điện',
    CHARGING: 'Đang cấp nguồn sạc ổn định'
  };

  function renderTechnician() {
    const grid = $('tech-chargers-grid');
    if (grid) {
      const activeCnt = state.chargers.filter((c) => c.status === 'CHARGING').length;
      const maintCnt = state.chargers.filter((c) => c.status === 'MAINTENANCE').length;
      if ($('tech-charger-summary')) $('tech-charger-summary').textContent = `${state.chargers.length} trụ • ${activeCnt} đang sạc • ${maintCnt} bảo trì`;

      grid.innerHTML = state.chargers.map((c) => {
        const cls = c.status === 'CHARGING' ? 'is-charging' : c.status === 'MAINTENANCE' ? 'is-maintenance' : '';
        const pill = c.status === 'CHARGING'
          ? '<span class="ws-pill ws-pill-blue">ĐANG SẠC</span>'
          : c.status === 'MAINTENANCE'
            ? '<span class="ws-pill ws-pill-red">BẢO TRÌ</span>'
            : '<span class="ws-pill ws-pill-green">SẴN SÀNG</span>';

        return `<article class="ws-charger-card ${cls}">
          <div class="ws-card-top">
            <strong class="num">${esc(c.charger_code)} • Ô ${esc(c.slot_code)}</strong>
            ${pill}
          </div>
          <div style="font-size:12.5px;color:var(--text-2);" class="num">
            Công suất: <strong>${c.power_kw} kW</strong> • Biển số: <strong>${esc(c.current_plate || 'Chưa kết nối')}</strong>
          </div>
          <div style="display:grid;grid-template-columns:1fr auto;gap:8px;">
            <select class="select-control" style="height:36px;" data-chg-status="${c.id}">
              <option value="ONLINE" ${c.status === 'ONLINE' ? 'selected' : ''}>ONLINE (Sẵn sàng)</option>
              <option value="CHARGING" ${c.status === 'CHARGING' ? 'selected' : ''}>CHARGING (Đang sạc)</option>
              <option value="MAINTENANCE" ${c.status === 'MAINTENANCE' ? 'selected' : ''}>MAINTENANCE (Bảo trì)</option>
            </select>
            <button type="button" class="btn btn-primary" style="height:36px;padding:0 12px;font-size:12.5px;" data-chg-save="${c.id}">Lưu</button>
          </div>
          <input type="text" class="input-control" style="height:36px;font-size:12.5px;" data-chg-notes="${c.id}" value="${esc(c.notes || '')}" placeholder="Nhập ghi chú tình trạng / lý do bảo trì...">
        </article>`;
      }).join('');

      // Tự động cập nhật ghi chú tương thích ngay khi đổi dropdown trạng thái trụ sạc
      grid.querySelectorAll('[data-chg-status]').forEach((sel) => {
        sel.addEventListener('change', () => {
          const id = Number(sel.getAttribute('data-chg-status'));
          const noteInput = grid.querySelector(`[data-chg-notes="${id}"]`);
          const nextSt = sel.value;
          if (noteInput && DEFAULT_CHARGER_NOTES[nextSt]) {
            noteInput.value = DEFAULT_CHARGER_NOTES[nextSt];
          }
        });
      });

      grid.querySelectorAll('[data-chg-save]').forEach((btn) => {
        btn.addEventListener('click', async () => {
          const id = Number(btn.getAttribute('data-chg-save'));
          const charger = state.chargers.find((x) => x.id === id);
          const status = grid.querySelector(`[data-chg-status="${id}"]`)?.value || 'ONLINE';
          const notes = grid.querySelector(`[data-chg-notes="${id}"]`)?.value?.trim() || '';
          const auth = getCurrentAuthUser();

          // Nếu mở lại trụ sạc đang MAINTENANCE -> bắt buộc đính kèm ảnh nghiệm thu cho Quản lý ca
          if (charger && charger.status === 'MAINTENANCE' && status !== 'MAINTENANCE') {
            openTechProofModal({
              title: `Nghiệm thu Mở lại Trụ sạc ${charger.charger_code} (${charger.slot_code})`,
              subtitle: 'Bắt buộc ghi rõ hạng mục đã sửa chữa và đính kèm ảnh chụp trụ sạc sau khi khắc phục trước khi mở lại hoạt động.',
              defaultNote: notes && !notes.toLowerCase().includes('bảo trì') ? notes : `Đã kiểm tra tiếp địa, cáp CCS2 và chạy thử ổn định trụ ${charger.charger_code}.`,
              targetLabel: `Mở lại trụ ${charger.charger_code} (${charger.slot_code})`,
              onConfirm: async (resNote, photo) => {
                const res = await fetch(`/api/technician/chargers/${id}`, {
                  method: 'PUT',
                  headers: { 'Content-Type': 'application/json' },
                  body: JSON.stringify({ status, notes: resNote, actorName: auth?.fullName || null, proofImage: photo })
                });
                const data = await res.json();
                if (!res.ok) throw new Error(data.message || 'Không thể mở lại trụ sạc.');
                toast(data.message || 'Đã nghiệm thu & mở lại trụ sạc EV.');
                await refreshState();
              }
            });
            return;
          }

          btn.disabled = true;
          const res = await fetch(`/api/technician/chargers/${id}`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ status, notes, actorName: auth?.fullName || null })
          });
          const data = await res.json();
          btn.disabled = false;
          toast(data.message || 'Đã cập nhật trụ sạc.');
          await refreshState();
        });
      });
    }

    renderTechSlotsTable();
    renderTechPcccHistory();

    if ($('tech-pccc-last-check')) {
      const checkTime = state.pricing?.last_pccc_check_time ? fmtTime(state.pricing.last_pccc_check_time) : '';
      const inspector = state.pricing?.last_pccc_inspector || '';
      $('tech-pccc-last-check').textContent = checkTime
        ? `Biên bản PCCC gần nhất: ${checkTime} — Người kiểm tra: ${inspector}`
        : 'Chưa có biên bản kiểm tra PCCC nào — Hãy hoàn tất Checklist 5 mục và đính kèm ảnh để gửi Quản lý ca.';
    }
  }

  function renderTechPcccHistory() {
    const tbody = $('tech-pccc-history-tbody');
    if (!tbody) return;
    const list = state.pcccReports || [];
    tbody.innerHTML = list.length ? list.map((r) => `
      <tr>
        <td class="num">
          <span class="plate-pill">${esc(r.report_code)}</span>
          <div style="font-size:11.5px;color:var(--text-2);margin-top:3px;">${esc(r.shift_window)}</div>
          <div style="font-size:11px;color:var(--text-3);">${fmtTime(r.created_at)}</div>
        </td>
        <td><strong>${esc(r.inspector_name)}</strong></td>
        <td><span class="ws-pill ws-pill-green">${esc(r.checklist_summary)}</span></td>
        <td>
          ${r.proof_image
            ? `<img src="${esc(r.proof_image)}" class="ws-proof-thumb" alt="Ảnh PCCC ${esc(r.report_code)}" data-view-pccc-photo="${r.id}" title="Bấm để phóng to xem ảnh hiện trường">`
            : '<span style="font-size:12px;color:var(--text-3);">—</span>'}
        </td>
        <td style="font-size:12.5px;">${esc(r.notes || '—')}</td>
        <td>
          ${r.status === 'APPROVED'
            ? `<span class="ws-pill ws-pill-green">QL ĐÃ DUYỆT</span><div style="font-size:11px;color:var(--text-3);margin-top:3px;">${esc(r.reviewed_by || '')}<br><span class="num">${fmtTime(r.reviewed_at)}</span></div>`
            : '<span class="ws-pill ws-pill-amber">CHỜ QUẢN LÝ DUYỆT</span>'}
        </td>
      </tr>
    `).join('') : '<tr><td colspan="6" style="text-align:center;color:var(--text-3);padding:18px;">Chưa có biên bản kiểm tra PCCC nào được gửi.</td></tr>';

    tbody.querySelectorAll('[data-view-pccc-photo]').forEach((img) => {
      img.addEventListener('click', () => {
        const id = Number(img.getAttribute('data-view-pccc-photo'));
        const r = list.find((x) => x.id === id);
        if (!r) return;
        const itemsHtml = (r.checklist_items || []).map((c) => `<div>✓ ${esc(c)}</div>`).join('');
        openPhotoLightbox(
          `Biên bản PCCC ${r.report_code} (${r.shift_window})`,
          `KTV kiểm tra: ${r.inspector_name} • Lúc ${fmtTime(r.created_at)}`,
          r.proof_image,
          `<div style="margin-bottom:6px;"><strong>Checklist đã xác nhận (${esc(r.checklist_summary)}):</strong>${itemsHtml}</div><div><strong>Ghi chú:</strong> ${esc(r.notes || '—')}</div>`
        );
      });
    });
  }

  function renderTechSlotsTable() {
    const tbody = $('tech-slots-tbody');
    if (!tbody) return;
    const q = ($('tech-slot-search')?.value || '').trim().toUpperCase();
    const zFilter = $('tech-slot-zone')?.value || 'ALL';
    const stFilter = $('tech-slot-status')?.value || 'ALL';

    const zoneMap = new Map(state.zones.map((z) => [z.id, z.zone_code]));
    const filtered = state.slots.filter((s) => {
      if (q && !s.slot_code.toUpperCase().includes(q)) return false;
      if (zFilter !== 'ALL' && !s.slot_code.startsWith(`${zFilter}-`)) return false;
      if (stFilter !== 'ALL' && s.status !== stFilter) return false;
      return true;
    });

    tbody.innerHTML = filtered.map((s) => {
      const isMaint = s.status === 'MAINTENANCE';
      const pill = isMaint
        ? '<span class="ws-pill ws-pill-red">BẢO TRÌ</span>'
        : s.status === 'AVAILABLE'
          ? '<span class="ws-pill ws-pill-green">TRỐNG</span>'
          : s.status === 'RESERVED'
            ? '<span class="ws-pill ws-pill-amber">ĐÃ ĐẶT</span>'
            : '<span class="ws-pill ws-pill-blue">ĐANG ĐỖ</span>';

      return `<tr>
        <td class="num"><strong>${esc(s.slot_code)}</strong></td>
        <td>${esc(zoneMap.get(s.zone_id) || '—')}</td>
        <td>${s.vehicle_type === 'CAR' ? 'Ô tô' : 'Xe máy'}</td>
        <td>${pill}</td>
        <td class="num">${esc(s.current_plate || '—')}</td>
        <td>
          ${isMaint
            ? `<button type="button" class="btn btn-primary" style="height:34px;padding:0 12px;font-size:12.5px;" data-slot-mnt="${esc(s.slot_code)}" data-lock="false">Mở lại sẵn sàng</button>`
            : `<button type="button" class="btn btn-outline" style="height:34px;padding:0 12px;font-size:12.5px;" data-slot-mnt="${esc(s.slot_code)}" data-lock="true" ${(s.status === 'OCCUPIED' || s.status === 'RESERVED') ? 'disabled title="Ô đang có xe hoặc đang có lịch đặt trước / vé tháng"' : ''}>Khóa bảo trì</button>`}
        </td>
      </tr>`;
    }).join('');

    tbody.querySelectorAll('[data-slot-mnt]').forEach((btn) => {
      btn.addEventListener('click', async () => {
        const slotCode = btn.getAttribute('data-slot-mnt');
        const lockForMaintenance = btn.getAttribute('data-lock') === 'true';
        const auth = getCurrentAuthUser();

        // Mở lại ô đang bảo trì -> bắt buộc ảnh nghiệm thu gửi Quản lý ca
        if (!lockForMaintenance) {
          openTechProofModal({
            title: `Nghiệm thu & Mở lại Ô bảo trì ${slotCode}`,
            subtitle: `Đính kèm ảnh chụp mặt bằng / thiết bị tại ô ${slotCode} sau khi hoàn tất bảo trì để gửi Quản lý ca duyệt.`,
            defaultNote: `Đã hoàn tất khắc phục & vệ sinh an toàn vị trí ô ${slotCode}.`,
            targetLabel: `Mở lại ô đỗ ${slotCode}`,
            onConfirm: async (resNote, photo) => {
              const res = await fetch(`/api/technician/slots/${encodeURIComponent(slotCode)}/maintenance`, {
                method: 'PUT',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ lockForMaintenance: false, actorName: auth?.fullName || null, proofImage: photo, resolutionNote: resNote })
              });
              const data = await res.json();
              if (!res.ok) throw new Error(data.message || 'Không thể mở lại ô đỗ.');
              toast(data.message || 'Đã nghiệm thu & mở lại ô đỗ.');
              await refreshState();
            }
          });
          return;
        }

        btn.disabled = true;
        const res = await fetch(`/api/technician/slots/${encodeURIComponent(slotCode)}/maintenance`, {
          method: 'PUT',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ lockForMaintenance: true, actorName: auth?.fullName || null })
        });
        const data = await res.json();
        btn.disabled = false;
        toast(data.message || 'Đã cập nhật trạng thái ô đỗ.');
        await refreshState();
      });
    });
  }

  // =========================================================================
  // MANAGER WORKSPACE (With Live Staff Dropdown & Locked Dispatch Fields)
  // =========================================================================
  function populateStaffAssigneeDropdown() {
    const roleOrder = { TECHNICIAN: 1, GATE_STAFF: 2, ACCOUNTANT: 3, MANAGER: 4 };
    const roleVi = { TECHNICIAN: 'Kỹ thuật viên', GATE_STAFF: 'NV Trực cổng', ACCOUNTANT: 'Kế toán', MANAGER: 'Quản lý ca' };

    const staffUsers = state.users
      .filter((u) => u.status !== 'LOCKED' && u.role !== 'CUSTOMER' && u.role !== 'ADMIN')
      .sort((a, b) => (roleOrder[a.role] || 9) - (roleOrder[b.role] || 9));

    const optionsHtml = staffUsers.map((u) =>
      `<option value="${esc(u.username)}" data-fullname="${esc(u.full_name)}">${esc(u.full_name)} — ${roleVi[u.role] || u.role}</option>`
    ).join('');

    ['inc-assignee', 'sh-staff'].forEach((id) => {
      const sel = $(id);
      if (!sel) return;
      const prev = sel.value;
      sel.innerHTML = optionsHtml;
      if (prev && staffUsers.some((u) => u.username === prev)) sel.value = prev;
    });

    // Datalist gợi ý vị trí ô thật + thiết bị cổng cho Tab Điều phối sự cố
    const dl = $('mgr-slot-datalist');
    if (dl && !dl.children.length) {
      const deviceOpts = [
        '<option value="BARRIER-CONG">Thiết bị cổng — Barrier vào/ra</option>',
        '<option value="CAMERA-QR">Thiết bị cổng — Camera / Máy quét QR</option>',
        '<option value="BO-DAM-MAY-IN">Thiết bị cổng — Bộ đàm &amp; Máy in vé QR</option>'
      ];
      const slotOpts = state.slots.map((s) => `<option value="${esc(s.slot_code)}">Ô đỗ ${esc(s.slot_code)}</option>`);
      dl.innerHTML = [...deviceOpts, ...slotOpts].join('');
    }
  }

  function setIncidentContextLocked(locked) {
    const slotInput = $('inc-slot');
    const zoneSel = $('inc-zone');
    const unlockBtn = $('btn-inc-unlock');
    if (slotInput) {
      slotInput.readOnly = locked;
      slotInput.classList.toggle('ws-input-locked', locked);
    }
    if (zoneSel) {
      zoneSel.disabled = locked;
      zoneSel.classList.toggle('ws-input-locked', locked);
    }
    if (unlockBtn) unlockBtn.hidden = !locked;
  }

  function inferZoneCodeFromSlot(slotCode) {
    const s = (slotCode || '').toUpperCase();
    if (s.startsWith('EV-')) return 'ZONE-EV';
    if (s.startsWith('TH-')) return 'ZONE-TH';
    if (s.startsWith('VIP-')) return 'ZONE-VIP';
    return 'ZONE-NT';
  }

  function renderManager() {
    populateStaffAssigneeDropdown();

    // Cảnh báo phân khu >= 85%
    const capAlert = $('mgr-capacity-alert');
    if (capAlert) {
      const hot = state.zones.filter((z) => {
        const zs = state.slots.filter((s) => s.zone_id === z.id);
        const busyCnt = zs.filter((s) => s.status !== 'AVAILABLE').length;
        return zs.length > 0 && (busyCnt / zs.length) >= 0.85;
      }).map((z) => {
        const zs = state.slots.filter((s) => s.zone_id === z.id);
        return `${z.zone_code} (còn ${zs.filter((s) => s.status === 'AVAILABLE').length}/${zs.length} trống)`;
      });
      capAlert.hidden = !hot.length;
      if (hot.length) capAlert.textContent = `CẢNH BÁO CÔNG SUẤT CAO (≥ 85%): ${hot.join(' • ')} — Khuyến nghị rà soát hủy giữ chỗ quá giờ chưa đến hoặc điều phối phân luồng xe.`;
    }

    // Bảng Bàn giao ca & Xác nhận Nhận ca 2 bước
    const hoBody = $('mgr-handovers-tbody');
    if (hoBody) {
      hoBody.innerHTML = state.shiftHandovers.map((h) => {
        const diff = Number(h.cash_variance || 0);
        const diffPill = diff === 0
          ? '<span class="ws-pill ws-pill-green">Khớp 0đ</span>'
          : diff < 0
            ? `<span class="ws-pill ws-pill-red num">Thiếu ${diff.toLocaleString('vi-VN')}đ</span>`
            : `<span class="ws-pill ws-pill-amber num">Thừa +${diff.toLocaleString('vi-VN')}đ</span>`;

        const faults = [];
        if (h.barrier_ok === false) faults.push({ code: 'BARRIER-CONG', label: `Barrier lỗi: ${h.barrier_note || 'Cần kiểm tra'}` });
        if (h.qr_scanner_ok === false) faults.push({ code: 'CAMERA-QR', label: `Camera / Máy quét QR lỗi: ${h.qr_scanner_note || 'Cần kiểm tra'}` });
        if (h.walkie_printer_ok === false) faults.push({ code: 'BO-DAM-MAY-IN', label: `Bộ đàm & Máy in QR lỗi: ${h.walkie_printer_note || 'Cần kiểm tra'}` });

        const isPending = h.status === 'PENDING_ACK';
        const isDisputed = h.status === 'DISPUTED';
        const isResolvedByMgr = h.status === 'RESOLVED_BY_MANAGER';
        return `<tr style="${isDisputed ? 'background:#FEF2F2;' : ''}">
          <td class="num">
            <span class="plate-pill">${esc(h.shift_code)}</span>
            <div style="font-size:11.5px;color:var(--text-2);margin-top:3px;">${esc(h.shift_window || 'Ca trực')}</div>
            <div style="font-size:11px;color:var(--text-3);">${fmtTime(h.created_at)}</div>
          </td>
          <td><strong>${esc(h.submitted_by)}</strong><div style="font-size:11.5px;color:var(--text-3);">${esc(h.submitted_role)}</div></td>
          <td class="num" style="font-size:12.5px;">
            <div>Thực tế: <strong>${vnd(h.actual_cash_total ?? h.cash_total)}</strong> / HT: ${vnd(h.cash_total)}</div>
            <div style="margin-top:3px;">${diffPill} • Tiền lẻ: <strong>${vnd(h.petty_cash_handover ?? 500000)}</strong></div>
            <div style="font-size:11.5px;color:var(--text-3);margin-top:2px;">QR: ${vnd(h.qr_transfer_total)} • ${h.active_vehicles_count} xe tồn</div>
          </td>
          <td style="font-size:12.5px;">
            <div>
              ${faults.length
                ? faults.map((f) => `<div style="color:#B91C1C;font-weight:600;margin-bottom:3px;">• ${esc(f.label)}</div>`).join('') +
                  `<button type="button" class="btn btn-outline" style="height:28px;padding:0 10px;font-size:11.5px;margin-top:3px;" data-ho-dispatch-code="${esc(faults[0].code)}" data-ho-dispatch-msg="${esc(faults.map((x) => x.label).join('; '))}">Điều phối Kỹ thuật viên</button>`
                : '<span class="ws-pill ws-pill-green">3/3 thiết bị cổng Tốt</span>'}
            </div>
          </td>
          <td style="font-size:12.5px;">
            ${h.variance_reason ? `<div style="color:#B91C1C;font-weight:600;margin-bottom:3px;">Lý do lệch: ${esc(h.variance_reason)}</div>` : ''}
            ${h.dispute_reason ? `<div style="padding:6px 8px;border-radius:6px;background:#FEE2E2;border:1px solid #FECACA;color:#991B1B;font-weight:600;margin-bottom:4px;">NV ca sau từ chối (${esc(h.disputed_by || '')}): ${esc(h.dispute_reason)}</div>` : ''}
            ${h.manager_resolution_note ? `<div style="color:#1D4ED8;font-weight:600;margin-bottom:3px;">Hướng xử lý QL: ${esc(h.manager_resolution_note)}</div>` : ''}
            <div>${esc(h.notes || '—')}</div>
          </td>
          <td>
            ${isDisputed
              ? `<div style="display:flex;flex-direction:column;gap:6px;align-items:stretch;min-width:190px;">
                   <span class="ws-pill ws-pill-red" style="width:fit-content;">TỪ CHỐI • CHỜ QL XỬ LÝ</span>
                   <input type="text" class="input-control" style="height:32px;font-size:12px;" data-ho-res-note="${h.id}" placeholder="Ghi hướng phân xử của Quản lý...">
                   <button type="button" class="btn btn-primary" style="height:32px;padding:0 10px;font-size:12px;" data-ho-resolve-dispute="${h.id}">Quản lý Can thiệp &amp; Chốt</button>
                 </div>`
              : isPending
                ? `<div><span class="ws-pill ws-pill-amber">CHỜ NV CA SAU NHẬN</span><div style="font-size:11.5px;color:var(--text-3);margin-top:4px;">NV ca sau xác nhận trực tiếp trên Trạm Cổng (/Gate)</div></div>`
                : isResolvedByMgr
                  ? `<div><span class="ws-pill ws-pill-blue">QL ĐÃ PHÂN XỬ</span><div style="font-size:11.5px;color:var(--text-3);margin-top:3px;">${esc(h.acknowledged_by || 'Quản lý ca')}<br><span class="num">${fmtTime(h.acknowledged_at || h.created_at)}</span></div></div>`
                  : `<div><span class="ws-pill ws-pill-green">NV CA SAU ĐÃ NHẬN</span><div style="font-size:11.5px;color:var(--text-3);margin-top:3px;">${esc(h.acknowledged_by || 'NV Trực cổng')}<br><span class="num">${fmtTime(h.acknowledged_at || h.created_at)}</span></div></div>`}
          </td>
        </tr>`;
      }).join('');

      hoBody.querySelectorAll('[data-ho-resolve-dispute]').forEach((btn) => {
        btn.addEventListener('click', async () => {
          const id = Number(btn.getAttribute('data-ho-resolve-dispute'));
          const noteInput = hoBody.querySelector(`[data-ho-res-note="${id}"]`);
          btn.disabled = true;
          const auth = getCurrentAuthUser();
          const res = await fetch(`/api/shift-handovers/${id}/resolve-dispute`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
              managerName: auth?.fullName || 'Võ Việt Thắng',
              resolutionNote: noteInput?.value?.trim() || ''
            })
          });
          const data = await res.json();
          toast(data.message || 'Quản lý ca đã phân xử & chốt bàn giao ca.');
          await refreshState();
        });
      });

      hoBody.querySelectorAll('[data-ho-dispatch-code]').forEach((btn) => {
        btn.addEventListener('click', () => {
          const code = btn.getAttribute('data-ho-dispatch-code');
          const msg = btn.getAttribute('data-ho-dispatch-msg');
          setIncidentContextLocked(false);
          if ($('inc-slot')) $('inc-slot').value = code;
          if ($('inc-zone')) $('inc-zone').value = 'ZONE-NT';
          if ($('inc-severity')) $('inc-severity').value = 'HIGH';
          if ($('inc-assignee')) $('inc-assignee').value = 'technician';
          if ($('inc-title')) $('inc-title').value = `Xử lý sự cố thiết bị từ bàn giao ca: ${msg}`;
          switchPane('mgr-incidents');
          setTimeout(() => $('inc-title')?.focus(), 50);
        });
      });
    }

    // Tab 1 mới: Nhân sự đang trực theo 4 khu vực & Bảng lịch phân ca
    const areaBox = $('mgr-area-cards');
    if (areaBox) {
      const areaDefs = [
        { code: 'GATE', title: 'Trạm Kiểm soát Cổng Vào/Ra', desc: 'Quét mã QR đặt trước & vé tháng, in vé QR vãng lai, thu phí tự động' },
        { code: 'ZONE-EV', title: 'Zone EV & 12 Trụ sạc VinFast', desc: 'Giám sát sạc điện, xử lý trụ lỗi & vách ngăn PCCC' },
        { code: 'ZONE-NT-TH', title: 'Zone NT (Ngoài trời) & Hầm B1 (TH)', desc: 'Tuần tra 105 ô xe xăng & kiểm tra cảm biến PCCC hầm B1' },
        { code: 'ZONE-VIP', title: 'Khu VIP & Điều hành Toàn bãi', desc: 'Hỗ trợ khách VIP Mái che & điều phối chung 150 ô' }
      ];

      areaBox.innerHTML = areaDefs.map((a) => {
        const assigned = state.shiftAssignments.filter((s) =>
          s.assigned_area === a.code || (a.code === 'ZONE-VIP' && s.assigned_area === 'ALL')
        );
        const onDuty = assigned.filter((s) => s.status === 'ON_DUTY');
        return `<article class="ws-zone-card">
          <div class="ws-card-top">
            <div>
              <span class="plate-pill">${esc(a.code)}</span>
              <strong style="margin-left:8px;">${esc(a.title)}</strong>
            </div>
            <span class="ws-pill ${onDuty.length ? 'ws-pill-green' : 'ws-pill-amber'} num">${onDuty.length} đang trực</span>
          </div>
          <div style="font-size:12px;color:var(--text-3);">${esc(a.desc)}</div>
          <div style="display:flex;flex-direction:column;gap:5px;font-size:12.5px;">
            ${onDuty.length
              ? onDuty.map((u) => `<div>• <strong>${esc(u.staff_name)}</strong></div>`).join('')
              : '<div style="color:#B45309;">Chưa có nhân sự Đang trực — Hãy phân ca bên dưới</div>'}
          </div>
        </article>`;
      }).join('');
    }

    renderManagerShiftsTable();

    const otBody = $('mgr-overtime-tbody');
    if (otBody) {
      const activeSessions = state.sessions.filter((s) => s.status === 'ACTIVE');
      const graceMins = state.pricing?.overtime_grace_minutes || 15;
      otBody.innerHTML = activeSessions.length ? activeSessions.map((s) => {
        const hrs = Math.max(0.1, (Date.now() - new Date(s.check_in_time).getTime()) / 3600000);
        const ot = isSessionOvertime(s, graceMins);
        const statusHtml = ot.overtime
          ? `<span class="ws-pill ws-pill-red">Quá giờ hẹn +${ot.overMins}p (Phụ phí ${state.pricing?.overtime_multiplier || 1.5}x)</span>`
          : ot.kind === 'MONTHLY'
            ? '<span class="ws-pill ws-pill-blue">Vé tháng cố định</span>'
            : ot.kind === 'BOOKING'
              ? '<span class="ws-pill ws-pill-green">Đúng khung giờ đặt</span>'
              : '<span class="ws-pill ws-pill-green">Xe vãng lai theo lượt</span>';
        return `<tr>
          <td><span class="plate-pill num">${esc(s.license_plate)}</span><div style="font-size:12px;color:var(--text-2);margin-top:2px;">${esc(s.customer_name || 'Khách vãng lai')}</div></td>
          <td class="num"><strong>${esc(s.slot_code)}</strong></td>
          <td class="num">${fmtTime(s.check_in_time)}</td>
          <td class="num"><strong>${hrs.toFixed(1)} giờ</strong></td>
          <td>${statusHtml}</td>
          <td><button type="button" class="btn btn-outline" style="height:34px;padding:0 12px;font-size:12.5px;" data-dispatch-slot="${esc(s.slot_code)}" data-dispatch-plate="${esc(s.license_plate)}">Tạo phiếu điều phối</button></td>
        </tr>`;
      }).join('') : '<tr><td colspan="6" style="text-align:center;color:var(--text-3);padding:18px;">Hiện không có xe đang đỗ.</td></tr>';

      otBody.querySelectorAll('[data-dispatch-slot]').forEach((btn) => {
        btn.addEventListener('click', () => {
          const slot = btn.getAttribute('data-dispatch-slot');
          const plate = btn.getAttribute('data-dispatch-plate');
          if ($('inc-slot')) $('inc-slot').value = slot;
          if ($('inc-zone')) $('inc-zone').value = inferZoneCodeFromSlot(slot);
          // Khóa 2 ô vị trí & phân khu, để trống hoàn toàn ô mô tả để Quản lý ca tự ghi
          setIncidentContextLocked(true);
          if ($('inc-title')) {
            $('inc-title').value = '';
            $('inc-title').placeholder = `Nhập nội dung điều phối cho xe ${plate} tại ô ${slot}...`;
          }
          switchPane('mgr-incidents');
          setTimeout(() => $('inc-title')?.focus(), 50);
        });
      });
    }

    // Lịch sử các đơn đặt chỗ hệ thống đã tự động hủy EXPIRED do quá hạn 15 phút
    const nsBody = $('mgr-noshow-tbody');
    if (nsBody) {
      const expiredBookings = state.bookings.filter((b) => b.status === 'EXPIRED');
      if ($('mgr-noshow-count')) {
        $('mgr-noshow-count').textContent = `${expiredBookings.length} đơn tự hủy`;
      }
      nsBody.innerHTML = expiredBookings.length ? expiredBookings.map((b) => `<tr>
        <td class="num"><strong>${esc(b.booking_code)}</strong></td>
        <td><span class="plate-pill num">${esc(b.license_plate)}</span><div style="font-size:12px;color:var(--text-2);margin-top:2px;">${esc(b.customer_name || 'Khách đặt trước')}</div></td>
        <td class="num"><strong>${esc(b.slot_code)}</strong></td>
        <td class="num">${fmtTime(b.start_time)}</td>
        <td><span class="ws-pill ws-pill-amber">Tự hủy EXPIRED (Trễ &gt;15p) — Đã trả ô trống</span></td>
      </tr>`).join('') : '<tr><td colspan="5" style="text-align:center;color:var(--text-3);padding:18px;">Chưa có đơn đặt chỗ nào bị hệ thống tự hủy do quá hạn 15 phút.</td></tr>';
    }

    const incBody = $('mgr-incidents-tbody');
    if (incBody) {
      incBody.innerHTML = state.incidents.map((i) => {
        const sevPill = i.severity === 'HIGH' ? '<span class="ws-pill ws-pill-red">CAO</span>'
          : i.severity === 'MEDIUM' ? '<span class="ws-pill ws-pill-amber">TRUNG BÌNH</span>'
          : '<span class="ws-pill ws-pill-blue">THẤP</span>';
        const stPill = i.status === 'RESOLVED'
          ? `<span class="ws-pill ws-pill-green">ĐÃ XỬ LÝ</span>${i.resolved_at ? `<div style="font-size:11px;color:var(--text-3);margin-top:2px;" class="num">${fmtTime(i.resolved_at)}</div>` : ''}`
          : '<span class="ws-pill ws-pill-amber">ĐÃ GỬI THÔNG BÁO</span>';

        return `<tr>
          <td class="num">#${i.id}</td>
          <td class="num"><strong>${esc(i.slot_code)}</strong><div style="font-size:12px;color:var(--text-3);">${esc(i.zone_code)}</div></td>
          <td>
            <strong>${esc(i.title)}</strong>
            ${i.resolution_note ? `<div style="font-size:12px;color:#047857;margin-top:2px;">✓ Xử lý: ${esc(i.resolution_note)}</div>` : ''}
            <div style="font-size:11.5px;color:var(--text-3);" class="num">${fmtTime(i.created_at)}</div>
          </td>
          <td>${sevPill}</td>
          <td><strong>${esc(i.assigned_to)}</strong></td>
          <td>
            ${i.proof_image
              ? `<img src="${esc(i.proof_image)}" class="ws-proof-thumb" alt="Ảnh nghiệm thu #${i.id}" data-view-inc-photo="${i.id}" title="Bấm phóng to xem ảnh nghiệm thu">`
              : '<span style="font-size:12px;color:var(--text-3);">Chưa có</span>'}
          </td>
          <td>${stPill}</td>
          <td>
            ${i.status === 'OPEN'
              ? `<button type="button" class="btn btn-primary" style="height:34px;padding:0 12px;font-size:12.5px;" data-inc-resolve="${i.id}">Đóng sự cố</button>`
              : '<span style="font-size:12px;color:var(--text-3);">Hoàn tất</span>'}
          </td>
        </tr>`;
      }).join('');

      incBody.querySelectorAll('[data-view-inc-photo]').forEach((img) => {
        img.addEventListener('click', () => {
          const id = Number(img.getAttribute('data-view-inc-photo'));
          const inc = state.incidents.find((x) => x.id === id);
          if (!inc || !inc.proof_image) return;
          openPhotoLightbox(
            `Ảnh nghiệm thu sự cố #${inc.id} — ${inc.slot_code}`,
            `Người xử lý: ${inc.resolved_by || inc.assigned_to} • Lúc ${fmtTime(inc.resolved_at)}`,
            inc.proof_image,
            `<div><strong>Sự cố:</strong> ${esc(inc.title)}</div><div><strong>Nội dung khắc phục:</strong> ${esc(inc.resolution_note || 'Đã hoàn tất')}</div>`
          );
        });
      });

      incBody.querySelectorAll('[data-inc-resolve]').forEach((btn) => {
        btn.addEventListener('click', async () => {
          const id = Number(btn.getAttribute('data-inc-resolve'));
          btn.disabled = true;
          const auth = getCurrentAuthUser();
          const res = await fetch(`/api/manager/incidents/${id}/resolve`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ resolvedBy: auth?.fullName || 'Võ Việt Thắng' })
          });
          const data = await res.json();
          btn.disabled = false;
          toast(data.message || 'Đã đóng sự cố.');
          await refreshState();
        });
      });
    }

    renderManagerTechReview();
  }

  function renderManagerTechReview() {
    const pcccBody = $('mgr-pccc-tbody');
    const pcccList = state.pcccReports || [];
    const pendingPccc = pcccList.filter((r) => r.status !== 'APPROVED').length;
    if ($('mgr-pccc-pending-badge')) $('mgr-pccc-pending-badge').textContent = `${pendingPccc} chờ duyệt`;

    if (pcccBody) {
      pcccBody.innerHTML = pcccList.length ? pcccList.map((r) => `
        <tr style="${r.status !== 'APPROVED' ? 'background:#FFFBEB;' : ''}">
          <td class="num">
            <span class="plate-pill">${esc(r.report_code)}</span>
            <div style="font-size:11.5px;color:var(--text-2);margin-top:3px;">${esc(r.shift_window)}</div>
            <div style="font-size:11px;color:var(--text-3);">${fmtTime(r.created_at)}</div>
          </td>
          <td><strong>${esc(r.inspector_name)}</strong></td>
          <td style="font-size:12px;">
            <span class="ws-pill ws-pill-green">${esc(r.checklist_summary)}</span>
            <div style="margin-top:4px;color:var(--text-3);">${(r.checklist_items || []).slice(0, 2).map((c) => `✓ ${esc(c)}`).join('<br>')}${(r.checklist_items || []).length > 2 ? `<br><span style="color:#1D4ED8;">+ ${(r.checklist_items || []).length - 2} hạng mục khác (bấm ảnh xem đủ)</span>` : ''}</div>
          </td>
          <td>
            ${r.proof_image
              ? `<img src="${esc(r.proof_image)}" class="ws-proof-thumb" alt="Ảnh PCCC ${esc(r.report_code)}" data-mgr-pccc-photo="${r.id}" title="Bấm phóng to xem ảnh &amp; checklist">`
              : '<span style="font-size:12px;color:var(--text-3);">—</span>'}
          </td>
          <td style="font-size:12.5px;">${esc(r.notes || '—')}</td>
          <td>
            ${r.status === 'APPROVED'
              ? `<span class="ws-pill ws-pill-green">QL ĐÃ DUYỆT</span><div style="font-size:11px;color:var(--text-3);margin-top:3px;">${esc(r.reviewed_by || '')}<br><span class="num">${fmtTime(r.reviewed_at)}</span></div>`
              : `<button type="button" class="btn btn-primary" style="height:34px;padding:0 12px;font-size:12px;" data-mgr-approve-pccc="${r.id}">Duyệt biên bản</button>`}
          </td>
        </tr>
      `).join('') : '<tr><td colspan="6" style="text-align:center;color:var(--text-3);padding:18px;">Chưa có biên bản kiểm tra PCCC nào từ Kỹ thuật viên.</td></tr>';

      pcccBody.querySelectorAll('[data-mgr-pccc-photo]').forEach((img) => {
        img.addEventListener('click', () => {
          const id = Number(img.getAttribute('data-mgr-pccc-photo'));
          const r = pcccList.find((x) => x.id === id);
          if (!r) return;
          const itemsHtml = (r.checklist_items || []).map((c) => `<div>✓ ${esc(c)}</div>`).join('');
          openPhotoLightbox(
            `Biên bản Kiểm tra PCCC ${r.report_code}`,
            `KTV: ${r.inspector_name} • ${r.shift_window} • Lúc ${fmtTime(r.created_at)}`,
            r.proof_image,
            `<div style="margin-bottom:6px;"><strong>Checklist PCCC (${esc(r.checklist_summary)}):</strong>${itemsHtml}</div><div><strong>Ghi chú KTV:</strong> ${esc(r.notes || '—')}</div>`
          );
        });
      });

      pcccBody.querySelectorAll('[data-mgr-approve-pccc]').forEach((btn) => {
        btn.addEventListener('click', async () => {
          const id = Number(btn.getAttribute('data-mgr-approve-pccc'));
          btn.disabled = true;
          const auth = getCurrentAuthUser();
          const res = await fetch(`/api/manager/pccc-reports/${id}/approve`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ managerName: auth?.fullName || 'Võ Việt Thắng' })
          });
          const data = await res.json();
          toast(data.message || 'Đã duyệt biên bản kiểm tra PCCC.');
          await refreshState();
        });
      });
    }

    const proofBody = $('mgr-proofs-tbody');
    const proofList = state.maintenanceProofs || [];
    const pendingProofs = proofList.filter((p) => p.status !== 'APPROVED').length;
    if ($('mgr-proof-pending-badge')) $('mgr-proof-pending-badge').textContent = `${pendingProofs} chờ duyệt`;

    if (proofBody) {
      const typeLabel = { CHARGER: 'Trụ sạc EV', SLOT: 'Ô đỗ bảo trì', INCIDENT: 'Sự cố điều phối' };
      proofBody.innerHTML = proofList.length ? proofList.map((p) => `
        <tr style="${p.status !== 'APPROVED' ? 'background:#EFF6FF;' : ''}">
          <td>
            <span class="plate-pill num">${esc(p.target_code)}</span>
            <div style="font-size:11.5px;color:var(--text-2);margin-top:3px;">${esc(typeLabel[p.target_type] || p.action_label)}</div>
          </td>
          <td><strong>${esc(p.technician_name)}</strong></td>
          <td style="font-size:12.5px;">
            <strong>${esc(p.action_label)}</strong>
            <div style="color:var(--text-2);margin-top:2px;">${esc(p.resolution_note)}</div>
          </td>
          <td>
            ${p.proof_image
              ? `<img src="${esc(p.proof_image)}" class="ws-proof-thumb" alt="Ảnh nghiệm thu ${esc(p.target_code)}" data-mgr-proof-photo="${p.id}" title="Bấm để phóng to xem ảnh nghiệm thu">`
              : '<span style="font-size:12px;color:var(--text-3);">—</span>'}
          </td>
          <td class="num" style="font-size:12px;">${fmtTime(p.created_at)}</td>
          <td>
            ${p.status === 'APPROVED'
              ? `<span class="ws-pill ws-pill-green">QL ĐÃ DUYỆT</span><div style="font-size:11px;color:var(--text-3);margin-top:3px;">${esc(p.reviewed_by || '')}<br><span class="num">${fmtTime(p.reviewed_at)}</span></div>`
              : `<button type="button" class="btn btn-primary" style="height:34px;padding:0 12px;font-size:12px;" data-mgr-approve-proof="${p.id}">Duyệt nghiệm thu</button>`}
          </td>
        </tr>
      `).join('') : '<tr><td colspan="6" style="text-align:center;color:var(--text-3);padding:18px;">Chưa có hồ sơ nghiệm thu kỹ thuật nào.</td></tr>';

      proofBody.querySelectorAll('[data-mgr-proof-photo]').forEach((img) => {
        img.addEventListener('click', () => {
          const id = Number(img.getAttribute('data-mgr-proof-photo'));
          const p = proofList.find((x) => x.id === id);
          if (!p) return;
          openPhotoLightbox(
            `Ảnh nghiệm thu: ${p.target_code}`,
            `${p.action_label} • KTV: ${p.technician_name} • Lúc ${fmtTime(p.created_at)}`,
            p.proof_image,
            `<div><strong>Nội dung khắc phục:</strong> ${esc(p.resolution_note)}</div>`
          );
        });
      });

      proofBody.querySelectorAll('[data-mgr-approve-proof]').forEach((btn) => {
        btn.addEventListener('click', async () => {
          const id = Number(btn.getAttribute('data-mgr-approve-proof'));
          btn.disabled = true;
          const auth = getCurrentAuthUser();
          const res = await fetch(`/api/manager/maintenance-proofs/${id}/approve`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ managerName: auth?.fullName || 'Võ Việt Thắng' })
          });
          const data = await res.json();
          toast(data.message || 'Đã duyệt hồ sơ nghiệm thu kỹ thuật.');
          await refreshState();
        });
      });
    }
  }

  // =========================================================================
  // ACCOUNTANT WORKSPACE (Period Filters, 4 Sources, Charts, PDF, Styled Excel)
  // =========================================================================
  function getZonePrefix(slotCode) {
    if (!slotCode) return 'NT';
    if (slotCode.startsWith('EV-')) return 'EV';
    if (slotCode.startsWith('TH-')) return 'TH';
    if (slotCode.startsWith('VIP-')) return 'VIP';
    return 'NT';
  }

  function applyAccountantPeriod(preset, customFrom, customTo) {
    let range = { from: customFrom || '', to: customTo || '' };
    if (preset && preset !== 'custom') {
      range = getPresetRange(preset);
    }
    state.accPeriod = { preset: preset || 'custom', from: range.from, to: range.to };

    if ($('acc-period-from')) $('acc-period-from').value = range.from;
    if ($('acc-period-to')) $('acc-period-to').value = range.to;

    document.querySelectorAll('[data-acc-preset]').forEach((btn) => {
      btn.classList.toggle('is-active', btn.getAttribute('data-acc-preset') === state.accPeriod.preset);
    });

    renderKpis();
    renderAccountantCharts();
  }

  function renderAccountantCharts() {
    if (typeof window.Chart !== 'function') return;

    const { from, to } = state.accPeriod;
    const pData = getAccountantPeriodData(from, to);

    const cntByZone = { EV: 0, NT: 0, TH: 0, VIP: 0 };
    pData.completedSessions.forEach((s) => { cntByZone[getZonePrefix(s.slot_code)] += 1; });
    pData.passes.forEach((m) => {
      const z = (m.zone_code || '').replace('ZONE-', '') || 'NT';
      if (cntByZone[z] !== undefined) cntByZone[z] += 1;
    });

    const barCanvas = $('chart-revenue-bar');
    if (barCanvas) {
      if (barChart) barChart.destroy();
      barChart = new window.Chart(barCanvas, {
        type: 'bar',
        data: {
          labels: ['Phí gửi lượt', 'Điện sạc EV', 'Phụ phí quá giờ', 'Gói Vé tháng'],
          datasets: [{
            label: 'Doanh thu (VNĐ)',
            data: [pData.baseRev, pData.evRev, pData.overtimeRev, pData.passRev],
            backgroundColor: ['#059669', '#2563EB', '#D97706', '#0D2549'],
            borderRadius: 6
          }]
        },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          plugins: { legend: { display: false } },
          scales: { y: { beginAtZero: true } }
        }
      });
    }

    const doughCanvas = $('chart-zone-doughnut');
    if (doughCanvas) {
      if (doughnutChart) doughnutChart.destroy();
      doughnutChart = new window.Chart(doughCanvas, {
        type: 'doughnut',
        data: {
          labels: ['Zone EV', 'Zone NT', 'Zone TH (Hầm B1)', 'Zone VIP'],
          datasets: [{
            data: [cntByZone.EV, cntByZone.NT, cntByZone.TH, cntByZone.VIP],
            backgroundColor: ['#2563EB', '#10B981', '#7C3AED', '#F59E0B']
          }]
        },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          plugins: { legend: { position: 'bottom' } }
        }
      });
    }
  }

  function showPdfInvoiceDialog(type, record) {
    const dlg = $('ws-invoice-dialog');
    const box = $('ws-invoice-content');
    if (!dlg || !box) return;

    const isPass = type === 'PASS';
    const qrCode = isPass ? record.pass_code : record.qr_token;
    const svg = makeQrSvg(qrCode);
    const amount = isPass ? record.total_amount : record.fee_amount;

    box.innerHTML = `
      <div class="ws-inv-head">
        <div>
          <strong style="font-size:17px;color:#08172E;">SMARTPARK — HÓA ĐƠN GIÁ TRỊ GIA TĂNG (BẢN IN)</strong>
          <div style="font-size:12.5px;color:var(--text-3);margin-top:2px;">Khu Đô Thị Trung Tâm, TP. Hồ Chí Minh • Hotline: 1900 6868</div>
          <div style="font-size:12.5px;color:var(--text-2);margin-top:4px;" class="num">Số chứng từ: <strong>${esc(qrCode)}</strong> • Ngày xuất: <strong>${fmtTime(new Date().toISOString())}</strong></div>
        </div>
        <div style="width:86px;height:86px;">${svg}</div>
      </div>

      <dl class="ws-inv-rows">
        <dt>Loại dịch vụ</dt><dd>${isPass ? 'Đăng ký / Gia hạn Gói vé tháng cố định chỗ' : 'Dịch vụ Đỗ xe & Sạc điện VinFast theo lượt'}</dd>
        <dt>Khách hàng</dt><dd>${esc(record.customer_name || 'Khách vãng lai')}</dd>
        <dt>Biển số phương tiện</dt><dd class="num">${esc(record.license_plate)}</dd>
        <dt>Vị trí ô đỗ</dt><dd class="num">${esc(record.slot_code)}</dd>
        ${isPass
          ? `<dt>Kỳ hạn áp dụng</dt><dd class="num">${record.months} tháng (Ưu đãi -${record.discount_percent}%) • Hiệu lực đến ${fmtDate(record.end_date)}</dd>`
          : `<dt>Thời gian gửi</dt><dd class="num">${fmtTime(record.check_in_time)} → ${fmtTime(record.check_out_time)}</dd>
             <dt>Thời lượng</dt><dd class="num">${Number(record.duration_hours || 0).toFixed(1)} giờ</dd>
             <dt>Phương thức</dt><dd>${esc(fmtPaymentMethod(record.payment_method))}</dd>
             <dt>Chi tiết tính phí</dt><dd>${esc(record.notes || 'Tính theo đơn giá phân khu')}</dd>`}
      </dl>

      <div class="ws-inv-total">
        <span>TỔNG TIỀN THANH TOÁN</span>
        <span class="num">${vnd(amount)}</span>
      </div>

      <div style="display:flex;justify-content:flex-end;gap:10px;" class="no-print">
        <button type="button" class="btn btn-primary" id="btn-ws-print-pdf">In / Lưu PDF Hóa đơn</button>
        <button type="button" class="btn btn-outline" id="btn-ws-close-inv">Đóng</button>
      </div>
    `;

    $('btn-ws-print-pdf')?.addEventListener('click', () => window.print());
    $('btn-ws-close-inv')?.addEventListener('click', () => dlg.close());
    if (!dlg.open) dlg.showModal();
  }

  function renderAccountantHistory() {
    const tbody = $('acc-history-tbody');
    if (!tbody) return;
    const q = ($('acc-search')?.value || '').trim().toUpperCase();
    const zone = $('acc-zone')?.value || 'ALL';
    const status = $('acc-status')?.value || 'ALL';
    const method = $('acc-method')?.value || 'ALL';
    const fromVal = $('acc-from')?.value || '';
    const toVal = $('acc-to')?.value || '';

    const filtered = state.sessions.filter((s) => {
      if (zone !== 'ALL' && getZonePrefix(s.slot_code) !== zone) return false;
      if (status !== 'ALL' && s.status !== status) return false;
      if (method !== 'ALL' && s.payment_method !== method) return false;
      if (q) {
        const hay = `${s.qr_token} ${s.license_plate} ${s.slot_code} ${s.customer_name || ''}`.toUpperCase();
        if (!hay.includes(q)) return false;
      }
      if ((fromVal || toVal) && !isInDateRange(s.check_out_time || s.check_in_time, fromVal, toVal)) return false;
      return true;
    });

    const filteredSum = filtered.filter((s) => s.status === 'COMPLETED').reduce((acc, s) => acc + (s.fee_amount || 0), 0);
    if ($('acc-filter-total')) $('acc-filter-total').textContent = `Tổng lọc (${filtered.length} lượt): ${vnd(filteredSum)}`;

    tbody.innerHTML = filtered.length ? filtered.map((s) => `
      <tr>
        <td class="num"><strong>${esc(s.qr_token)}</strong></td>
        <td><span class="plate-pill num">${esc(s.license_plate)}</span><div style="font-size:12px;color:var(--text-2);margin-top:2px;">${esc(s.customer_name || 'Khách vãng lai')}</div></td>
        <td class="num"><strong>${esc(s.slot_code)}</strong></td>
        <td class="num" style="font-size:12.5px;">${fmtTime(s.check_in_time)}<br>→ ${s.check_out_time ? fmtTime(s.check_out_time) : 'Đang đỗ'}</td>
        <td>${esc(fmtPaymentMethod(s.payment_method))}</td>
        <td style="text-align:right;" class="num"><strong>${s.status === 'COMPLETED' ? vnd(s.fee_amount) : '—'}</strong></td>
        <td>${s.status === 'COMPLETED'
          ? `<button type="button" class="btn btn-outline" style="height:34px;padding:0 10px;font-size:12px;" data-inv-sess="${s.id}">In PDF</button>`
          : '<span style="font-size:12px;color:var(--text-3);">Chờ ra cổng</span>'}</td>
      </tr>
    `).join('') : '<tr><td colspan="7" style="text-align:center;color:var(--text-3);padding:18px;">Không có bản ghi nào khớp bộ lọc.</td></tr>';

    tbody.querySelectorAll('[data-inv-sess]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const id = Number(btn.getAttribute('data-inv-sess'));
        const found = state.sessions.find((x) => x.id === id);
        if (found) showPdfInvoiceDialog('SESSION', found);
      });
    });

    // Bảng Hóa đơn Gói Vé tháng cố định (In PDF) ngay trong Tab 2
    const passTbody = $('acc-passes-history-tbody');
    if (passTbody) {
      const filteredPasses = (state.monthlyPasses || []).filter((m) => {
        const z = (m.zone_code || '').replace('ZONE-', '') || getZonePrefix(m.slot_code);
        if (zone !== 'ALL' && z !== zone) return false;
        if (q) {
          const hay = `${m.pass_code} ${m.license_plate} ${m.slot_code} ${m.customer_name || ''}`.toUpperCase();
          if (!hay.includes(q)) return false;
        }
        if ((fromVal || toVal) && !isInDateRange(m.start_date, fromVal, toVal)) return false;
        return true;
      });

      const passSum = filteredPasses.reduce((acc, m) => acc + (m.total_amount || 0), 0);
      if ($('acc-passes-filter-total')) {
        $('acc-passes-filter-total').textContent = `Vé tháng (${filteredPasses.length} gói): ${vnd(passSum)}`;
      }

      passTbody.innerHTML = filteredPasses.length ? filteredPasses.map((m) => `
        <tr>
          <td class="num"><strong>${esc(m.pass_code)}</strong></td>
          <td><span class="plate-pill num">${esc(m.license_plate)}</span><div style="font-size:12px;color:var(--text-2);margin-top:2px;">${esc(m.customer_name || '')}</div></td>
          <td class="num"><strong>${esc(m.slot_code)}</strong></td>
          <td class="num" style="font-size:12.5px;">${m.months} tháng ${m.discount_percent > 0 ? `(Ưu đãi -${m.discount_percent}%)` : ''}<br>Hiệu lực đến ${fmtDate(m.end_date)}</td>
          <td style="text-align:right;" class="num"><strong>${vnd(m.total_amount)}</strong></td>
          <td><button type="button" class="btn btn-outline" style="height:34px;padding:0 10px;font-size:12px;" data-inv-pass="${m.id}">In PDF</button></td>
        </tr>
      `).join('') : '<tr><td colspan="6" style="text-align:center;color:var(--text-3);padding:18px;">Chưa có hợp đồng vé tháng nào khớp bộ lọc.</td></tr>';

      passTbody.querySelectorAll('[data-inv-pass]').forEach((btn) => {
        btn.addEventListener('click', () => {
          const id = Number(btn.getAttribute('data-inv-pass'));
          const found = state.monthlyPasses.find((x) => x.id === id);
          if (found) showPdfInvoiceDialog('PASS', found);
        });
      });
    }
  }

  function renderManagerShiftsTable() {
    const tbody = $('mgr-shifts-tbody');
    if (!tbody) return;
    const fShift = $('mgr-shift-filter')?.value || 'ALL';
    const list = state.shiftAssignments.filter((s) => fShift === 'ALL' || s.shift_type === fShift);

    tbody.innerHTML = list.length ? list.map((s) => `
      <tr>
        <td><strong>${esc(s.staff_name)}</strong><div style="font-size:11.5px;color:var(--text-3);">${esc(s.staff_role)}</div></td>
        <td class="num"><span class="plate-pill">${esc(s.shift_label)}</span></td>
        <td><strong>${esc(s.area_label)}</strong></td>
        <td style="font-size:12.5px;">${esc(s.notes || '—')}</td>
        <td>
          <select class="select-control" style="height:34px;font-size:12.5px;min-width:145px;" data-sh-status-sel="${s.id}">
            <option value="ON_DUTY" ${s.status === 'ON_DUTY' ? 'selected' : ''}>Đang trực ca</option>
            <option value="STANDBY" ${s.status === 'STANDBY' ? 'selected' : ''}>Chờ nhận ca</option>
            <option value="OFF" ${s.status === 'OFF' ? 'selected' : ''}>Nghỉ ca</option>
          </select>
        </td>
        <td>
          <button type="button" class="btn btn-outline" style="height:32px;padding:0 10px;font-size:12px;color:#B91C1C;border-color:#FECACA;" data-sh-del="${s.id}">Gỡ ca</button>
        </td>
      </tr>
    `).join('') : '<tr><td colspan="6" style="text-align:center;color:var(--text-3);padding:18px;">Chưa có nhân sự nào được phân vào ca này.</td></tr>';

    tbody.querySelectorAll('[data-sh-status-sel]').forEach((sel) => {
      sel.addEventListener('change', async () => {
        const id = Number(sel.getAttribute('data-sh-status-sel'));
        const row = state.shiftAssignments.find((x) => x.id === id);
        if (!row) return;
        const auth = getCurrentAuthUser();
        const res = await fetch(`/api/manager/shifts/${id}`, {
          method: 'PUT',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            staffUsername: row.staff_username,
            shiftType: row.shift_type,
            assignedArea: row.assigned_area,
            status: sel.value,
            notes: row.notes,
            actorName: auth?.fullName || null
          })
        });
        const data = await res.json();
        toast(data.message || 'Đã cập nhật trạng thái trực ca.');
        await refreshState();
      });
    });

    tbody.querySelectorAll('[data-sh-del]').forEach((btn) => {
      btn.addEventListener('click', async () => {
        const id = Number(btn.getAttribute('data-sh-del'));
        btn.disabled = true;
        const res = await fetch(`/api/manager/shifts/${id}`, { method: 'DELETE' });
        const data = await res.json();
        toast(data.message || 'Đã xóa lịch phân ca.');
        await refreshState();
      });
    });
  }

  function renderAccountantHandovers() {
    const tbody = $('acc-handovers-tbody');
    const kpiBox = $('acc-handover-kpis');
    if (!tbody) return;

    const list = state.shiftHandovers || [];
    const sumSys = list.reduce((a, h) => a + (h.cash_total || 0), 0);
    const sumAct = list.reduce((a, h) => a + (h.actual_cash_total ?? h.cash_total ?? 0), 0);
    const sumVar = sumAct - sumSys;
    const varCount = list.filter((h) => Number(h.cash_variance || 0) !== 0).length;

    if ($('acc-variance-summary')) {
      $('acc-variance-summary').textContent = sumVar === 0
        ? 'Tổng chênh lệch: Khớp 0đ'
        : `Tổng chênh lệch: ${sumVar > 0 ? '+' : ''}${sumVar.toLocaleString('vi-VN')}đ (${varCount} ca lệch)`;
    }

    if (kpiBox) {
      kpiBox.innerHTML = `
        <div class="ws-zone-card"><strong>Tổng tiền mặt Hệ thống</strong><div class="kpi-value kpi-value-blue num">${vnd(sumSys)}</div><div class="kpi-sub num">Trên ${list.length} ca bàn giao</div></div>
        <div class="ws-zone-card"><strong>Tổng tiền mặt Thực tế thu</strong><div class="kpi-value kpi-value-green num">${vnd(sumAct)}</div><div class="kpi-sub num">Đã kiểm đếm tại bốt cổng</div></div>
        <div class="ws-zone-card"><strong>Tổng Chênh lệch Quỹ</strong><div class="kpi-value num" style="color:${sumVar === 0 ? '#047857' : '#B91C1C'};">${sumVar === 0 ? '0đ (Khớp)' : `${sumVar > 0 ? '+' : ''}${sumVar.toLocaleString('vi-VN')}đ`}</div><div class="kpi-sub num">${varCount} ca có phát sinh lệch tiền</div></div>
      `;
    }

    tbody.innerHTML = list.length ? list.map((h) => {
      const diff = Number(h.cash_variance || 0);
      const diffHtml = diff === 0
        ? '<span class="ws-pill ws-pill-green">Khớp 0đ</span>'
        : diff < 0
          ? `<span class="ws-pill ws-pill-red num">Thiếu ${diff.toLocaleString('vi-VN')}đ</span>`
          : `<span class="ws-pill ws-pill-amber num">Thừa +${diff.toLocaleString('vi-VN')}đ</span>`;
      return `<tr>
        <td class="num">
          <span class="plate-pill">${esc(h.shift_code)}</span>
          <div style="font-size:11.5px;color:var(--text-2);margin-top:3px;">${esc(h.shift_window || 'Ca trực')}</div>
          <div style="font-size:11px;color:var(--text-3);">${fmtTime(h.created_at)}</div>
        </td>
        <td><strong>${esc(h.submitted_by)}</strong><div style="font-size:11.5px;color:var(--text-3);">Quỹ tiền lẻ giao lại: ${vnd(h.petty_cash_handover ?? 500000)}</div></td>
        <td style="text-align:right;" class="num">${vnd(h.cash_total)}</td>
        <td style="text-align:right;" class="num"><strong>${vnd(h.actual_cash_total ?? h.cash_total)}</strong></td>
        <td style="text-align:right;">${diffHtml}</td>
        <td style="font-size:12.5px;">
          ${h.variance_reason ? `<div style="color:#B91C1C;font-weight:600;">${esc(h.variance_reason)}</div>` : ''}
          <div>${esc(h.notes || '—')}</div>
        </td>
        <td>
          ${h.status === 'DISPUTED'
            ? `<span class="ws-pill ws-pill-red">Từ chối • Chờ QL phân xử</span><div style="font-size:11px;color:#991B1B;margin-top:2px;">${esc(h.dispute_reason || '')}</div>`
            : h.status === 'PENDING_ACK'
              ? '<span class="ws-pill ws-pill-amber">Chờ NV ca sau nhận</span>'
              : h.status === 'RESOLVED_BY_MANAGER'
                ? `<span class="ws-pill ws-pill-blue">QL đã phân xử</span><div style="font-size:11px;color:var(--text-3);margin-top:2px;">${esc(h.acknowledged_by || '')}</div>`
                : `<span class="ws-pill ws-pill-green">NV ca sau đã nhận</span><div style="font-size:11px;color:var(--text-3);margin-top:2px;">${esc(h.acknowledged_by || '')}</div>`}
        </td>
      </tr>`;
    }).join('') : '<tr><td colspan="7" style="text-align:center;color:var(--text-3);padding:18px;">Chưa có dữ liệu bàn giao ca nào.</td></tr>';
  }

  function renderRoleWorkspace() {
    renderStaffDispatchAlerts();
    renderKpis();
    if (state.role === 'TECHNICIAN') renderTechnician();
    else if (state.role === 'MANAGER') renderManager();
    else if (state.role === 'ACCOUNTANT') {
      renderAccountantCharts();
      renderAccountantHistory();
      renderAccountantHandovers();
    }
  }

  document.addEventListener('DOMContentLoaded', () => {
    const auth = getCurrentAuthUser();
    if (auth && auth.fullName && $('ws-user-label')) $('ws-user-label').textContent = auth.fullName;

    document.querySelectorAll('[data-ws-tab]').forEach((btn) => {
      btn.addEventListener('click', () => switchPane(btn.getAttribute('data-ws-tab')));
    });

    // Chuông thông báo điều phối (Technician & Accountant)
    const bellBtn = $('ws-bell-btn');
    const bellDd = $('ws-bell-dropdown');
    if (bellBtn && bellDd) {
      bellBtn.addEventListener('click', (e) => {
        e.stopPropagation();
        const nextOpen = bellDd.hidden;
        bellDd.hidden = !nextOpen;
        bellBtn.setAttribute('aria-expanded', String(nextOpen));
      });
      document.addEventListener('click', (e) => {
        if (!bellDd.hidden && !$('ws-bell-wrap')?.contains(e.target)) {
          bellDd.hidden = true;
          bellBtn.setAttribute('aria-expanded', 'false');
        }
      });
    }

    // Lightbox đóng ảnh
    const lbDlg = $('ws-photo-lightbox');
    $('btn-lb-close')?.addEventListener('click', () => lbDlg?.close());
    lbDlg?.addEventListener('click', (e) => { if (e.target === lbDlg) lbDlg.close(); });

    // Modal Nghiệm thu Kỹ thuật (KTV mở lại trụ EV / ô bảo trì / hoàn tất sự cố)
    const tpDlg = $('tech-proof-dialog');
    $('tp-note')?.addEventListener('input', updateTechProofConfirmState);
    $('tp-file-input')?.addEventListener('change', async (e) => {
      const file = e.target.files?.[0];
      if (!file) return;
      try {
        techProofDraftPhoto = await compressImageFileToDataUrl(file);
        if ($('tp-preview-img')) $('tp-preview-img').src = techProofDraftPhoto;
        if ($('tp-preview-wrap')) $('tp-preview-wrap').hidden = false;
        updateTechProofConfirmState();
      } catch (err) {
        toast(err.message || 'Không thể đọc tệp ảnh.');
      }
    });
    $('btn-tp-sample-photo')?.addEventListener('click', () => {
      techProofDraftPhoto = generateSampleProofPhoto('MAINT', techProofContextLabel, auth?.fullName || 'Trần Kỹ Thuật');
      if ($('tp-preview-img')) $('tp-preview-img').src = techProofDraftPhoto;
      if ($('tp-preview-wrap')) $('tp-preview-wrap').hidden = false;
      updateTechProofConfirmState();
    });
    $('btn-tp-cancel')?.addEventListener('click', () => tpDlg?.close());
    $('btn-tp-confirm')?.addEventListener('click', async () => {
      const note = $('tp-note')?.value?.trim() || '';
      if (!note || !techProofDraftPhoto || typeof techProofSubmitCallback !== 'function') return;
      const btn = $('btn-tp-confirm');
      btn.disabled = true;
      if ($('tp-error')) $('tp-error').hidden = true;
      try {
        await techProofSubmitCallback(note, techProofDraftPhoto);
        tpDlg?.close();
      } catch (err) {
        if ($('tp-error')) {
          $('tp-error').hidden = false;
          $('tp-error').textContent = err.message || 'Không thể lưu nghiệm thu kỹ thuật.';
        }
      } finally {
        btn.disabled = false;
        updateTechProofConfirmState();
      }
    });

    // Technician events (PCCC 5-item checklist + required photo)
    $('tech-slot-search')?.addEventListener('input', renderTechSlotsTable);
    $('tech-slot-zone')?.addEventListener('change', renderTechSlotsTable);
    $('tech-slot-status')?.addEventListener('change', renderTechSlotsTable);

    const updatePcccSubmitState = () => {
      const chks = Array.from(document.querySelectorAll('.pccc-chk'));
      const checkedCount = chks.filter((c) => c.checked).length;
      const prog = $('tech-pccc-progress');
      if (prog) {
        prog.textContent = `Checklist: ${checkedCount}/${chks.length} mục`;
        prog.className = `ws-pill num ${checkedCount === chks.length && chks.length > 0 ? 'ws-pill-green' : 'ws-pill-amber'}`;
      }
      const pStatus = $('pccc-photo-status');
      if (pStatus) {
        pStatus.textContent = pcccDraftPhoto ? 'Đã đính kèm ảnh' : 'Chưa có ảnh';
        pStatus.className = `ws-pill ${pcccDraftPhoto ? 'ws-pill-green' : 'ws-pill-amber'}`;
      }
      if ($('btn-confirm-pccc-check')) {
        $('btn-confirm-pccc-check').disabled = !(checkedCount === chks.length && chks.length > 0 && Boolean(pcccDraftPhoto));
      }
    };
    document.querySelectorAll('.pccc-chk').forEach((chk) => chk.addEventListener('change', updatePcccSubmitState));
    $('pccc-photo-input')?.addEventListener('change', async (e) => {
      const file = e.target.files?.[0];
      if (!file) return;
      try {
        pcccDraftPhoto = await compressImageFileToDataUrl(file);
        if ($('pccc-photo-preview')) $('pccc-photo-preview').src = pcccDraftPhoto;
        if ($('pccc-photo-preview-wrap')) $('pccc-photo-preview-wrap').hidden = false;
        updatePcccSubmitState();
      } catch (err) {
        toast(err.message || 'Không thể đọc tệp ảnh.');
      }
    });
    $('btn-pccc-sample-photo')?.addEventListener('click', () => {
      const sw = $('pccc-shift-window')?.value || 'Ca Sáng (06:00 - 14:00)';
      pcccDraftPhoto = generateSampleProofPhoto('PCCC', `Kiểm tra PCCC — ${sw}`, auth?.fullName || 'Trần Kỹ Thuật');
      if ($('pccc-photo-preview')) $('pccc-photo-preview').src = pcccDraftPhoto;
      if ($('pccc-photo-preview-wrap')) $('pccc-photo-preview-wrap').hidden = false;
      updatePcccSubmitState();
    });
    $('btn-confirm-pccc-check')?.addEventListener('click', async () => {
      const checkedItems = Array.from(document.querySelectorAll('.pccc-chk:checked')).map((c) => c.value);
      const btn = $('btn-confirm-pccc-check');
      btn.disabled = true;
      const res = await fetch('/api/technician/pccc-check', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          inspectorName: auth?.fullName || 'Trần Kỹ Thuật',
          shiftWindow: $('pccc-shift-window')?.value || 'Ca Sáng (06:00 - 14:00)',
          checklistItems: checkedItems,
          notes: $('pccc-notes')?.value?.trim() || '',
          proofImage: pcccDraftPhoto
        })
      });
      const data = await res.json();
      if (!res.ok) {
        toast(data.message || 'Không thể gửi biên bản kiểm tra PCCC.');
        updatePcccSubmitState();
        return;
      }
      toast(data.message || 'Đã gửi biên bản kiểm tra PCCC tới Quản lý ca.');
      document.querySelectorAll('.pccc-chk').forEach((c) => { c.checked = false; });
      pcccDraftPhoto = '';
      if ($('pccc-photo-input')) $('pccc-photo-input').value = '';
      if ($('pccc-photo-preview-wrap')) $('pccc-photo-preview-wrap').hidden = true;
      if ($('pccc-notes')) $('pccc-notes').value = '';
      updatePcccSubmitState();
      await refreshState();
    });

    // Manager events
    $('btn-mgr-refresh')?.addEventListener('click', refreshState);
    $('mgr-shift-filter')?.addEventListener('change', renderManagerShiftsTable);
    $('mgr-shift-form')?.addEventListener('submit', async (e) => {
      e.preventDefault();
      const payload = {
        staffUsername: $('sh-staff')?.value || '',
        shiftType: $('sh-shift')?.value || 'MORNING',
        assignedArea: $('sh-area')?.value || 'GATE',
        status: $('sh-status')?.value || 'ON_DUTY',
        notes: $('sh-notes')?.value?.trim() || '',
        actorName: auth?.fullName || null
      };
      if (!payload.staffUsername) { toast('Vui lòng chọn nhân sự cần phân ca.'); return; }
      const res = await fetch('/api/manager/shifts', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });
      const data = await res.json();
      if (!res.ok) { toast(data.message || 'Không thể lưu lịch phân ca.'); return; }
      toast(data.message || 'Đã phân ca nhân sự thành công.');
      if ($('sh-notes')) $('sh-notes').value = '';
      await refreshState();
    });
    // Gợi ý tự động nhân sự đang trực khu vực tương ứng khi Manager chọn phân khu ở Tab Điều phối sự cố
    $('inc-zone')?.addEventListener('change', () => {
      const z = $('inc-zone')?.value || '';
      const areaMatch = z === 'ZONE-EV' ? 'ZONE-EV' : (z === 'ZONE-NT' || z === 'ZONE-TH') ? 'ZONE-NT-TH' : 'ZONE-VIP';
      const onDuty = state.shiftAssignments.find((s) => s.status === 'ON_DUTY' && (s.assigned_area === areaMatch || s.assigned_area === 'ALL'));
      if (onDuty && $('inc-assignee')) {
        const opt = Array.from($('inc-assignee').options).find((o) => o.value === onDuty.staff_username);
        if (opt) $('inc-assignee').value = onDuty.staff_username;
      }
    });
    $('btn-inc-unlock')?.addEventListener('click', () => {
      setIncidentContextLocked(false);
      if ($('inc-slot')) $('inc-slot').value = '';
      if ($('inc-title')) {
        $('inc-title').value = '';
        $('inc-title').placeholder = 'Nhập chi tiết tình huống cần nhân sự xử lý tại vị trí ô...';
      }
    });
    $('mgr-incident-form')?.addEventListener('submit', async (e) => {
      e.preventDefault();
      const selAssignee = $('inc-assignee');
      const selectedOpt = selAssignee?.options[selAssignee.selectedIndex];
      const payload = {
        slotCode: $('inc-slot')?.value?.trim(),
        zoneCode: $('inc-zone')?.value || 'ZONE-EV',
        severity: $('inc-severity')?.value || 'MEDIUM',
        assignedUsername: selAssignee?.value || 'technician',
        assignedTo: selectedOpt?.getAttribute('data-fullname') || selectedOpt?.textContent || '',
        title: $('inc-title')?.value?.trim(),
        actorName: auth?.fullName || null
      };
      if (!payload.slotCode || !payload.title) { toast('Vui lòng nhập đầy đủ vị trí ô và nội dung mô tả sự cố.'); return; }
      const res = await fetch('/api/manager/incidents', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });
      const data = await res.json();
      if (!res.ok) { toast(data.message || 'Không thể tạo phiếu sự cố.'); return; }
      toast(data.message || 'Đã phát lệnh điều phối sự cố tới nhân sự phụ trách.');
      setIncidentContextLocked(false);
      $('inc-slot').value = '';
      $('inc-title').value = '';
      await refreshState();
    });

    // Accountant events
    if (state.role === 'ACCOUNTANT') {
      applyAccountantPeriod('month');

      document.querySelectorAll('[data-acc-preset]').forEach((btn) => {
        btn.addEventListener('click', () => applyAccountantPeriod(btn.getAttribute('data-acc-preset')));
      });

      const onCustomPeriodChange = () => {
        applyAccountantPeriod('custom', $('acc-period-from')?.value || '', $('acc-period-to')?.value || '');
      };
      $('acc-period-from')?.addEventListener('change', onCustomPeriodChange);
      $('acc-period-to')?.addEventListener('change', onCustomPeriodChange);

      ['acc-search', 'acc-zone', 'acc-status', 'acc-method', 'acc-from', 'acc-to'].forEach((id) => {
        $(id)?.addEventListener('input', renderAccountantHistory);
        $(id)?.addEventListener('change', renderAccountantHistory);
      });
    }

    renderRoleWorkspace();
  });
})();
