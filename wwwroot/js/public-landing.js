/* ==========================================================================
   SmartPark — Customer Portal (Full Feature Set)
   - Live 150-slot real-time map + Search, Zone/Vehicle/Status filters & B1 PCCC lock
   - Live Zone Pricing & VinFast EV kWh / Overtime / Idle Fee display + Slot Details
   - Personal Vehicle Registration & Management (Add / Edit / Delete)
   - Online Booking with Anti-Conflict, Saved Vehicle Picker, Instant QR Ticket, Cancel & Extend
   - Personal Parking History, QR Tickets & Printable Invoices
   - Real-time Expiry & EV Full-Charge Notifications
   - Fixed-Slot Monthly Pass Registration & Renewal (Per-User Isolated)
   ========================================================================== */

(() => {
  'use strict';

  const ICON_PATHS = {
    'square-parking': '<rect width="18" height="18" x="3" y="3" rx="2"/><path d="M9 17V7h4a3 3 0 0 1 0 6H9"/>',
    'plug-zap': '<path d="M6.3 20.3a2.4 2.4 0 0 0 3.4 0L12 18l-6-6-2.3 2.3a2.4 2.4 0 0 0 0 3.4Z"/><path d="m2 22 3-3"/><path d="M7.5 13.5 10 11"/><path d="M10.5 16.5 13 14"/><path d="m18 3-4 4h6l-4 4"/>',
    'qr-code': '<rect width="5" height="5" x="3" y="3" rx="1"/><rect width="5" height="5" x="16" y="3" rx="1"/><rect width="5" height="5" x="3" y="16" rx="1"/><path d="M21 16h-3a2 2 0 0 0-2 2v3"/><path d="M21 21v.01"/><path d="M12 7v3a2 2 0 0 1-2 2H7"/><path d="M3 12h.01"/><path d="M12 3h.01"/><path d="M12 16v.01"/><path d="M16 12h1"/><path d="M21 12v.01"/><path d="M12 21v-1"/>',
    'car': '<path d="M19 17h2c.6 0 1-.4 1-1v-3c0-.9-.7-1.7-1.5-1.9L17.5 10l-2.6-3.4A2 2 0 0 0 13.3 6H6.7a2 2 0 0 0-1.7.9L3 10.5A3 3 0 0 0 2 12.7V16c0 .6.4 1 1 1h2"/><circle cx="7" cy="17" r="2.2"/><path d="M9.2 17h5.6"/><circle cx="17" cy="17" r="2.2"/>',
    'bike': '<circle cx="5.5" cy="16.5" r="2.8"/><circle cx="18.5" cy="16.5" r="2.8"/><path d="M8.3 16.5h4.2l2.3-6.5h3.2"/><path d="M14 6h2.8l1.7 4"/><path d="M5 12.5h5.5l2 2"/><path d="M5.5 12.5 8 10h2.5"/>',
    'flame': '<path d="M8.5 14.5A2.5 2.5 0 0 0 11 12c0-1.38-.5-2-1-3-1.072-2.143-.224-4.054 2-6 .5 2.5 2 4.9 4 6.5 2 1.6 3 3.5 3 5.5a7 7 0 1 1-14 0c0-1.153.433-2.294 1-3a2.5 2.5 0 0 0 2.5 2.5z"/>',
    'sun': '<circle cx="12" cy="12" r="4"/><path d="M12 2v2"/><path d="M12 20v2"/><path d="m4.93 4.93 1.41 1.41"/><path d="m17.66 17.66 1.41 1.41"/><path d="M2 12h2"/><path d="M20 12h2"/><path d="m6.34 17.66-1.41 1.41"/><path d="m19.07 4.93-1.41 1.41"/>',
    'warehouse': '<path d="M22 8.35V20a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V8.35A2 2 0 0 1 3.26 6.5l8-3.2a2 2 0 0 1 1.48 0l8 3.2A2 2 0 0 1 22 8.35Z"/><path d="M6 18h12"/><path d="M6 14h12"/><rect width="12" height="12" x="6" y="10"/>',
    'calendar': '<path d="M8 2v4"/><path d="M16 2v4"/><rect width="18" height="18" x="3" y="4" rx="2"/><path d="M3 10h18"/>',
    'clock': '<circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/>',
    'map-pin': '<path d="M20 10c0 4.993-5.539 10.193-7.399 11.799a1 1 0 0 1-1.202 0C9.539 20.193 4 14.993 4 10a8 8 0 0 1 16 0"/><circle cx="12" cy="10" r="3"/>',
    'ticket': '<path d="M2 9a3 3 0 0 1 0 6v2a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-2a3 3 0 0 1 0-6V7a2 2 0 0 0-2-2H4a2 2 0 0 0-2 2Z"/><path d="M13 5v2"/><path d="M13 17v2"/><path d="M13 11v2"/>',
    'phone': '<path d="M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07 19.5 19.5 0 0 1-6-6 19.79 19.79 0 0 1-3.07-8.67A2 2 0 0 1 4.11 2h3a2 2 0 0 1 2 1.72 12.84 12.84 0 0 0 .7 2.81 2 2 0 0 1-.45 2.11L8.09 9.91a16 16 0 0 0 6 6l1.27-1.27a2 2 0 0 1 2.11-.45 12.84 12.84 0 0 0 2.81.7A2 2 0 0 1 22 16.92z"/>',
    'x': '<path d="M18 6 6 18"/><path d="m6 6 12 12"/>',
    'arrow-right': '<path d="M5 12h14"/><path d="m12 5 7 7-7 7"/>',
    'chevron-down': '<path d="m6 9 6 6 6-6"/>',
    'lock': '<rect width="18" height="11" x="3" y="11" rx="2" ry="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/>',
    'user-circle': '<circle cx="12" cy="12" r="10"/><circle cx="12" cy="10" r="3"/><path d="M7 20.662V19a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v1.662"/>',
    'id-card': '<path d="M16 10h2"/><path d="M16 14h2"/><path d="M6.17 15a3 3 0 0 1 5.66 0"/><circle cx="9" cy="11" r="2"/><rect x="2" y="5" width="20" height="14" rx="2"/>',
    'log-out': '<path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/><polyline points="16 17 21 12 16 7"/><line x1="21" x2="9" y1="12" y2="12"/>',
    'check-circle': '<path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"/><path d="m9 11 3 3L22 4"/>',
    'search': '<circle cx="11" cy="11" r="8"/><path d="m21 21-4.3-4.3"/>',
    'bell': '<path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9"/><path d="M10.3 21a1.94 1.94 0 0 0 3.4 0"/>',
    'receipt': '<path d="M4 2v20l2-1 2 1 2-1 2 1 2-1 2 1 2-1 2 1V2l-2 1-2-1-2 1-2-1-2 1-2-1-2 1Z"/><path d="M16 8h-6a2 2 0 1 0 0 4h4a2 2 0 1 1 0 4H8"/><path d="M12 17.5v-11"/>',
    'printer': '<path d="M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2"/><path d="M6 9V3a1 1 0 0 1 1-1h10a1 1 0 0 1 1 1v6"/><rect x="6" y="14" width="12" height="8" rx="1"/>',
    'wrench': '<path d="M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z"/>'
  };

  function iconSvg(name, size = 16) {
    const body = ICON_PATHS[name] || '';
    return `<svg class="lucide" width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${body}</svg>`;
  }

  function hydrateIcons(root = document) {
    root.querySelectorAll('i[data-icon]').forEach((el) => {
      const name = el.getAttribute('data-icon');
      const size = Number(el.getAttribute('data-size')) || 16;
      el.outerHTML = iconSvg(name, size);
    });
  }

  const ZONES = {
    EV:  { code: 'EV',  dbZone: 'ZONE-EV', name: 'Zone EV — Khu Chuyên biệt Xe Điện', subtitle: '12 trụ sạc VinFast • Vách ngăn PCCC', total: 37, hourlyRate: 20000, overnightRate: 120000, allowEV: true },
    NT:  { code: 'NT',  dbZone: 'ZONE-NT', name: 'Zone NT — Khu Ngoài Trời',           subtitle: 'Bãi mặt đất • Sát lối ra chính',     total: 65, hourlyRate: 15000, overnightRate: 80000,  allowEV: false },
    TH:  { code: 'TH',  dbZone: 'ZONE-TH', name: 'Zone TH — Tầng Hầm B1',              subtitle: 'Quy định PCCC: Chỉ nhận xe xăng',     total: 40, hourlyRate: 20000, overnightRate: 100000, allowEV: false },
    VIP: { code: 'VIP', dbZone: 'ZONE-VIP', name: 'Zone VIP — Khu VIP Mái Che',         subtitle: 'Mái che riêng • Sát cổng chính',      total: 8,  hourlyRate: 30000, overnightRate: 180000, allowEV: false }
  };

  const VEHICLE_META = {
    EV_CAR:   { label: 'Ô tô điện',   icon: 'car',  isEV: true,  isBike: false },
    EV_BIKE:  { label: 'Xe máy điện', icon: 'bike', isEV: true,  isBike: true  },
    GAS_CAR:  { label: 'Ô tô xăng',   icon: 'car',  isEV: false, isBike: false },
    GAS_BIKE: { label: 'Xe máy xăng', icon: 'bike', isEV: false, isBike: true  },
    CAR:      { label: 'Ô tô',        icon: 'car',  isEV: false, isBike: false },
    MOTORBIKE:{ label: 'Xe máy',      icon: 'bike', isEV: false, isBike: true  }
  };

  const STATUS_LABEL = {
    AVAILABLE:   'Còn trống',
    OCCUPIED:    'Đang đỗ',
    CHARGING:    'Đang sạc',
    RESERVED:    'Đã đặt trước',
    MAINTENANCE: 'Bảo trì'
  };

  function buildInitialSlots() {
    const slots = [];
    function addGroup(zone, prefix, count, vehicleType, hourlyRate) {
      for (let i = 1; i <= count; i++) {
        const num = String(i).padStart(2, '0');
        slots.push({
          code: `${zone}-${prefix}${num}`,
          zone,
          vehicleType,
          hourlyRate,
          status: 'AVAILABLE',
          currentPlate: null
        });
      }
    }
    addGroup('EV', 'O', 12, 'EV_CAR', 20000);
    addGroup('EV', 'X', 25, 'EV_BIKE', 5000);
    addGroup('NT', 'O', 20, 'GAS_CAR', 15000);
    addGroup('NT', 'X', 45, 'GAS_BIKE', 5000);
    addGroup('TH', 'O', 10, 'GAS_CAR', 20000);
    addGroup('TH', 'X', 30, 'GAS_BIKE', 5000);
    addGroup('VIP', 'O', 8, 'GAS_CAR', 30000);
    return slots;
  }

  const state = {
    zones: [],
    slots: buildInitialSlots(),
    vehicles: [],
    bookings: [],
    sessions: [],
    monthlyPasses: [],
    chargers: [],
    pricing: {
      ev_kwh_rate: 4500,
      charger_idle_fee_per_min: 1000,
      charger_idle_grace_minutes: 10,
      overtime_multiplier: 1.5,
      overtime_grace_minutes: 15,
      motorbike_block_rate: 5000,
      pccc_basement_ev_lock: true
    },
    selectedMonths: 1,
    appliedVoucher: null,
    filters: {
      search: '',
      zone: 'ALL',
      vehicle: 'ALL',
      status: 'ALL',
      onlyAvailable: false
    }
  };

  const $ = (id) => document.getElementById(id);
  const vnd = (n) => `${Math.round(Number(n) || 0).toLocaleString('vi-VN')}đ`;
  const esc = (v) => String(v ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

  function toast(message) {
    const stack = $('toast-stack');
    if (!stack) return;
    const el = document.createElement('div');
    el.className = 'toast';
    el.textContent = message;
    stack.appendChild(el);
    setTimeout(() => el.remove(), 4200);
  }

  function makeQrSvg(text, cellSize = 4) {
    if (typeof window.qrcode === 'function') {
      const qr = window.qrcode(0, 'M');
      qr.addData(String(text || 'SMARTPARK'));
      qr.make();
      return qr.createSvgTag({ cellSize, margin: 2 });
    }
    return '';
  }

  function fmtDateTime(iso) {
    if (!iso) return '—';
    return new Date(iso).toLocaleString('vi-VN', {
      hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit', year: 'numeric'
    });
  }

  function fmtDateOnly(iso) {
    if (!iso) return '—';
    return new Date(iso).toLocaleDateString('vi-VN', {
      day: '2-digit', month: '2-digit', year: 'numeric'
    });
  }

  function getSlotRateText(slot) {
    const zInfo = ZONES[slot.zone] || ZONES.NT;
    const bikeBlock = state.pricing?.motorbike_block_rate ?? 5000;
    const kwh = state.pricing?.ev_kwh_rate ?? 4500;
    const isBike = slot.code.includes('-X');
    const base = isBike ? `${vnd(bikeBlock)}/4h` : `${vnd(zInfo.hourlyRate)}/giờ`;
    return slot.zone === 'EV' ? `${base} + ${vnd(kwh)}/kWh` : base;
  }

  function getLoggedInCustomer() {
    try {
      const auth = JSON.parse(localStorage.getItem('smartpark_auth_user') || 'null');
      if (!auth || !auth.username) return null;
      const cleanName = (auth.fullName || auth.username || '').replace(/\s*\(.*?\)\s*/g, '').trim();
      return {
        username: auth.username,
        cleanName,
        phone: (auth.phone || '').trim(),
        role: auth.role || 'CUSTOMER',
        roleLabel: auth.roleLabel || 'Khách hàng'
      };
    } catch {
      return null;
    }
  }

  function isOwnedByCurrentUser(recordName, recordPhone, user) {
    if (!user) return false;
    const rName = (recordName || '').replace(/\s*\(.*?\)\s*/g, '').trim().toLowerCase();
    const uName = (user.cleanName || '').toLowerCase();
    if (uName && rName && rName === uName) return true;
    if (user.phone && recordPhone && recordPhone.trim() === user.phone) return true;
    return false;
  }

  function getMyVehicles(user) {
    if (!user) return [];
    return state.vehicles.filter((v) => isOwnedByCurrentUser(v.owner_name, v.owner_phone, user));
  }

  function getMyBookings(user) {
    if (!user) return [];
    return state.bookings.filter((b) => isOwnedByCurrentUser(b.customer_name, b.customer_phone, user));
  }

  function getMyMonthlyPasses(user) {
    if (!user) return [];
    return state.monthlyPasses.filter((m) => isOwnedByCurrentUser(m.customer_name, m.customer_phone, user));
  }

  function getMySessions(user) {
    if (!user) return [];
    const myPlates = new Set([
      ...getMyVehicles(user).map((v) => (v.license_plate || '').toUpperCase()),
      ...getMyBookings(user).map((b) => (b.license_plate || '').toUpperCase()),
      ...getMyMonthlyPasses(user).map((m) => (m.license_plate || '').toUpperCase())
    ]);
    return state.sessions.filter((s) => {
      if (isOwnedByCurrentUser(s.customer_name, '', user)) return true;
      const plate = (s.license_plate || '').toUpperCase();
      return plate && myPlates.has(plate);
    });
  }

  async function syncFromServer() {
    try {
      const res = await fetch('/api/state');
      if (!res.ok) return;
      const data = await res.json();

      // Tự động đăng xuất phiên đăng nhập cũ nếu server vừa khởi động lại (tắt/bật demo)
      if (data.serverBootId) {
        try {
          const savedBoot = localStorage.getItem('smartpark_boot_id');
          if (localStorage.getItem('smartpark_auth_user') && savedBoot !== data.serverBootId) {
            localStorage.removeItem('smartpark_auth_user');
            localStorage.removeItem('smartpark_boot_id');
            hydrateLoggedInUser();
          }
        } catch {}
      }

      state.zones = data.zones || [];
      state.vehicles = data.vehicles || [];
      state.bookings = data.bookings || [];
      state.sessions = data.sessions || [];
      state.monthlyPasses = data.monthlyPasses || [];
      state.chargers = data.chargers || [];
      if (data.pricing) state.pricing = data.pricing;

      // Sync live zone pricing & capacity from backend
      state.zones.forEach((z) => {
        const key = (z.zone_code || '').replace('ZONE-', '');
        if (ZONES[key]) {
          ZONES[key].hourlyRate = z.hourly_rate || ZONES[key].hourlyRate;
          ZONES[key].overnightRate = z.overnight_rate || ZONES[key].overnightRate;
          if (z.capacity) ZONES[key].total = z.capacity;
          if (z.description) ZONES[key].subtitle = z.description;
          ZONES[key].isActive = z.is_active !== false;
        }
      });

      const chargingSlots = new Set(
        state.chargers.filter((c) => c.status === 'CHARGING').map((c) => c.slot_code)
      );

      if (Array.isArray(data.slots) && data.slots.length) {
        const serverMap = new Map(data.slots.map((s) => [s.slot_code, s]));
        state.slots.forEach((loc) => {
          const sv = serverMap.get(loc.code);
          if (sv) {
            let st = sv.status || 'AVAILABLE';
            if (st === 'OCCUPIED' && (chargingSlots.has(loc.code) || loc.zone === 'EV')) {
              st = chargingSlots.has(loc.code) ? 'CHARGING' : 'OCCUPIED';
            }
            loc.status = st;
            loc.currentPlate = sv.current_plate || null;
          }
        });
      }

      updateCounters();
      renderDynamicPricing();
      renderSlotMap();
      populateMonthlySlotDropdown();
      renderActiveMonthlyPasses();
      updateNotificationBadge();
    } catch {}
  }

  function updateCounters() {
    const availCount = state.slots.filter((s) => s.status === 'AVAILABLE').length;
    const occCount = state.slots.filter((s) => s.status === 'OCCUPIED').length;
    const chgCount = state.slots.filter((s) => s.status === 'CHARGING').length;
    const resCount = state.slots.filter((s) => s.status === 'RESERVED').length;
    const mntCount = state.slots.filter((s) => s.status === 'MAINTENANCE').length;

    if ($('hero-available')) $('hero-available').textContent = availCount;
    if ($('cnt-all')) $('cnt-all').textContent = state.slots.length;
    if ($('cnt-avail')) $('cnt-avail').textContent = availCount;
    if ($('cnt-occ')) $('cnt-occ').textContent = occCount;
    if ($('cnt-chg')) $('cnt-chg').textContent = chgCount;
    if ($('cnt-res')) $('cnt-res').textContent = resCount;
    if ($('cnt-mnt')) $('cnt-mnt').textContent = mntCount;

    for (const zKey of Object.keys(ZONES)) {
      const zInfo = ZONES[zKey];
      const zSlots = state.slots.filter((s) => s.zone === zKey);
      const free = zSlots.filter((s) => s.status === 'AVAILABLE').length;
      const freeEl = document.querySelector(`[data-zone-free="${zKey}"]`);
      if (freeEl) freeEl.textContent = free;
      const capEl = document.querySelector(`[data-zone-cap="${zKey}"]`);
      if (capEl) capEl.textContent = zInfo.total;
      const capLblEl = document.querySelector(`[data-zone-cap-label="${zKey}"]`);
      if (capLblEl) capLblEl.textContent = zInfo.total;
      const rateEl = document.querySelector(`[data-zone-rate="${zKey}"]`);
      if (rateEl) rateEl.textContent = `${vnd(zInfo.hourlyRate)}/giờ`;
      const meterEl = document.querySelector(`[data-zone-meter="${zKey}"]`);
      if (meterEl) {
        const occupiedPct = Math.round(((zSlots.length - free) / Math.max(1, zSlots.length)) * 100);
        meterEl.style.width = `${occupiedPct}%`;
      }
      const cardEl = document.querySelector(`[data-zone-card="${zKey}"]`);
      if (cardEl) {
        cardEl.classList.toggle('is-selected', state.filters.zone === zKey);
      }
    }
  }

  // =========================================================================
  // Live Zone & EV Pricing Display (synced with Admin config)
  // =========================================================================
  function renderDynamicPricing() {
    const zoneTbody = $('live-zone-pricing-tbody');
    const evTbody = $('live-ev-pricing-tbody');
    const bikeBlock = state.pricing?.motorbike_block_rate ?? 5000;
    const kwh = state.pricing?.ev_kwh_rate ?? 4500;
    const idleFee = state.pricing?.charger_idle_fee_per_min ?? 1000;
    const idleGrace = state.pricing?.charger_idle_grace_minutes ?? 10;
    const overtimeMult = state.pricing?.overtime_multiplier ?? 1.5;
    const overtimeGrace = state.pricing?.overtime_grace_minutes ?? 15;

    if (zoneTbody) {
      const order = ['EV', 'NT', 'TH', 'VIP'];
      const shortNames = {
        EV: 'Khu Xe Điện',
        NT: 'Khu Ngoài Trời',
        TH: 'Tầng Hầm B1',
        VIP: 'Khu VIP Mái Che'
      };
      zoneTbody.innerHTML = order.map((k) => {
        const z = ZONES[k];
        const bikeTxt = k === 'VIP' ? 'Chỉ nhận ô tô' : vnd(bikeBlock);
        return `<tr>
          <td>
            <span class="zone-tag zone-tag-${k.toLowerCase()}">ZONE ${k}</span>
            <strong style="margin-left:8px;font-size:13.5px;color:var(--text);">${shortNames[k]}</strong>
          </td>
          <td class="num t-right">${vnd(z.hourlyRate)}</td>
          <td class="num t-right">${vnd(z.overnightRate)}</td>
          <td class="num t-right">${bikeTxt}</td>
        </tr>`;
      }).join('');
    }

    if (evTbody) {
      evTbody.innerHTML = `
        <tr>
          <td>Đơn giá điện sạc trụ VinFast (Zone EV)<span class="sub">Đo trực tiếp theo kWh tiêu thụ thực tế</span></td>
          <td class="num t-right">${vnd(kwh)} / kWh</td>
        </tr>
        <tr>
          <td>Phụ phí chiếm trụ sau khi sạc đầy<span class="sub">Miễn phí ${idleGrace} phút đầu sau khi pin đạt 100%</span></td>
          <td class="num t-right">${vnd(idleFee)} / phút</td>
        </tr>
        <tr>
          <td>Hệ số phụ phí đỗ quá khung giờ đặt<span class="sub">Áp dụng sau ${overtimeGrace} phút ân hạn</span></td>
          <td class="num t-right">${overtimeMult}x đơn giá khu</td>
        </tr>
        <tr>
          <td>Phí gửi xe máy theo block 4 giờ<span class="sub">Áp dụng tại Zone EV, NT và Tầng hầm B1</span></td>
          <td class="num t-right">${vnd(bikeBlock)} / 4 giờ</td>
        </tr>
      `;
    }
  }

  // =========================================================================
  // 150-Slot Map + Search, Zone/Vehicle/Status Filters & B1 PCCC EV Lock
  // =========================================================================
  function renderSlotMap() {
    const container = $('slot-map');
    if (!container) return;

    const { search, zone, vehicle, status, onlyAvailable } = state.filters;
    const q = search.trim().toUpperCase();
    const isEvFilter = vehicle === 'EV_CAR' || vehicle === 'EV_BIKE';
    const pcccLockOn = state.pricing?.pccc_basement_ev_lock !== false;

    const pcccNotice = $('filter-pccc-notice');
    if (pcccNotice) pcccNotice.hidden = !(isEvFilter && pcccLockOn);

    const zonesToShow = zone === 'ALL' ? Object.keys(ZONES) : [zone];
    let totalMatched = 0;
    let totalMatchedAvail = 0;
    const html = [];

    for (const zKey of zonesToShow) {
      const zInfo = ZONES[zKey];
      const lockedZoneByPccc = zKey === 'TH' && isEvFilter && pcccLockOn;

      const zSlots = state.slots.filter((s) => {
        if (s.zone !== zKey) return false;
        if (q && !s.code.toUpperCase().includes(q)) return false;
        if (onlyAvailable && s.status !== 'AVAILABLE') return false;
        if (status !== 'ALL' && s.status !== status) return false;

        if (vehicle !== 'ALL') {
          if (lockedZoneByPccc) {
            // Keep TH slots visible as locked so user clearly sees B1 PCCC protection
            const wantBike = vehicle === 'EV_BIKE';
            const slotIsBike = s.code.includes('-X');
            return wantBike === slotIsBike;
          }
          if (s.vehicleType !== vehicle) return false;
        }
        return true;
      });

      if (!zSlots.length) continue;

      const zFree = lockedZoneByPccc ? 0 : zSlots.filter((s) => s.status === 'AVAILABLE').length;
      totalMatched += zSlots.length;
      totalMatchedAvail += zFree;

      const cells = zSlots.map((s) => {
        const vMeta = VEHICLE_META[s.vehicleType] || VEHICLE_META.GAS_CAR;
        const rateText = getSlotRateText(s);

        if (lockedZoneByPccc) {
          const title = `${s.code} • Khóa an toàn PCCC tầng hầm B1 cho xe điện`;
          return `<button type="button" class="slot is-locked" data-slot="${s.code}" data-locked="1" title="${esc(title)}" aria-label="${esc(title)}">
            <span class="slot-top">
              <span class="slot-icon">${iconSvg('lock', 12)}</span>
              <span class="slot-icon">${iconSvg('flame', 12)}</span>
            </span>
            <span class="slot-code num">${s.code}</span>
            <span class="slot-state">Khóa PCCC</span>
          </button>`;
        }

        const sClass = `is-${s.status.toLowerCase()}`;
        const statusText = STATUS_LABEL[s.status] || s.status;
        const shortState = s.status === 'AVAILABLE' ? 'Trống' : statusText;
        const vShort = vMeta.isBike ? 'Xe máy' : 'Ô tô';
        const title = `${s.code} • ${vMeta.label} • ${statusText} • ${rateText}`;

        return `<button type="button" class="slot ${sClass}" data-slot="${s.code}" title="${esc(title)}" aria-label="${esc(title)}">
          <span class="slot-top">
            <i class="dot dot-${s.status.toLowerCase()}"></i>
            <span class="slot-icon">${iconSvg(vMeta.icon, 17)}</span>
          </span>
          <span class="slot-code num">${s.code}</span>
          <span class="slot-state">${vShort} · ${shortState}</span>
        </button>`;
      }).join('');

      html.push(`<section class="zone-group" aria-label="${esc(zInfo.name)}">
        <header class="zone-group-head">
          <div class="zone-group-title">
            <span class="zone-tag zone-tag-${zKey.toLowerCase()}">ZONE ${zKey}</span>
            <h3>${esc(zInfo.name)}</h3>
            <span class="zone-group-sub">${esc(zInfo.subtitle)}</span>
          </div>
          <span class="zone-group-count num">${lockedZoneByPccc ? 'Khóa PCCC (Xe điện)' : `${zFree}/${zSlots.length} trống`}</span>
        </header>
        <div class="slot-grid">${cells}</div>
      </section>`);
    }

    const resultEl = $('map-result');
    if (resultEl) {
      resultEl.textContent = `Đang hiển thị ${totalMatched} vị trí (${totalMatchedAvail} ô còn trống)`;
    }

    if (!html.length) {
      container.innerHTML = `<div class="empty-state">Không tìm thấy vị trí ô đỗ nào khớp với bộ lọc hiện tại. Hãy thử đổi phân khu hoặc tắt chế độ "Chỉ hiện ô trống".</div>`;
      return;
    }

    container.innerHTML = html.join('');
    container.querySelectorAll('.slot').forEach((btn) => {
      btn.addEventListener('click', () => {
        if (btn.getAttribute('data-locked') === '1') {
          toast('Khóa an toàn PCCC: Tầng hầm B1 (Zone TH) không tiếp nhận xe điện. Vui lòng chọn vị trí tại Zone EV.');
          return;
        }
        onSlotClick(btn.getAttribute('data-slot'));
      });
    });
  }

  function openInfoDialog(kicker, title, bodyHtml, isWide = false) {
    const dlg = $('info-dialog');
    if (!dlg) return;
    dlg.classList.toggle('dialog-wide', !!isWide);
    $('info-dialog-kicker').textContent = kicker;
    $('info-dialog-title').textContent = title;
    $('info-dialog-body').innerHTML = bodyHtml;
    if (!dlg.open) dlg.showModal();
  }

  // =========================================================================
  // Slot Details Modal (when clicking occupied/charging/maintenance slot)
  // =========================================================================
  function openSlotDetailModal(slot) {
    const zInfo = ZONES[slot.zone] || ZONES.NT;
    const vMeta = VEHICLE_META[slot.vehicleType] || VEHICLE_META.GAS_CAR;
    const rateText = getSlotRateText(slot);
    const charger = state.chargers.find((c) => c.slot_code === slot.code);
    const nearbyAvail = state.slots.find((s) => s.zone === slot.zone && s.status === 'AVAILABLE');

    const statusBadgeClass = slot.status === 'AVAILABLE' ? 'badge-green'
      : slot.status === 'CHARGING' ? 'badge-blue'
      : slot.status === 'RESERVED' ? 'badge-amber'
      : slot.status === 'MAINTENANCE' ? 'badge-red' : 'badge-slate';

    openInfoDialog(
      `CHI TIẾT VỊ TRÍ ĐỖ • ZONE ${slot.zone}`,
      `Thông tin ô đỗ ${slot.code}`,
      `<div class="sp-slot-summary">
        <div>
          <div class="sp-slot-code num">Ô đỗ ${esc(slot.code)}</div>
          <div class="sp-slot-zone">${esc(zInfo.name)}</div>
        </div>
        <span class="badge-pill ${statusBadgeClass}">${esc(STATUS_LABEL[slot.status] || slot.status)}</span>
      </div>
      <dl class="ticket-rows">
        <dt>Loại xe phù hợp</dt><dd>${esc(vMeta.label)}</dd>
        <dt>Đơn giá gửi theo giờ</dt><dd class="num">${esc(rateText)}</dd>
        <dt>Giá gửi qua đêm</dt><dd class="num">${vnd(zInfo.overnightRate)}/đêm</dd>
        <dt>Phụ phí quá giờ</dt><dd class="num">${state.pricing.overtime_multiplier}x (sau ${state.pricing.overtime_grace_minutes} phút ân hạn)</dd>
        ${charger ? `<dt>Trụ sạc VinFast</dt><dd class="num">${esc(charger.charger_code)} (${charger.power_kw} kW) — ${esc(charger.status)}</dd>` : ''}
        <dt>Quy định PCCC</dt><dd>${slot.zone === 'TH' ? 'Chỉ tiếp nhận xe chạy xăng' : slot.zone === 'EV' ? 'Khu chuyên biệt xe điện có vách ngăn PCCC' : 'Tiêu chuẩn bãi đỗ thông minh 24/7'}</dd>
      </dl>
      ${nearbyAvail ? `
        <button type="button" class="btn btn-emerald btn-block" id="btn-book-nearby">
          ${iconSvg('calendar', 16)}
          <span>Đặt nhanh ô trống gần nhất: ${esc(nearbyAvail.code)}</span>
        </button>` : '<p class="sp-hint">Hiện tại phân khu này chưa có ô trống khác.</p>'}`
    );

    $('btn-book-nearby')?.addEventListener('click', () => {
      if (nearbyAvail) openCustomerBookingModal(nearbyAvail);
    });
  }

  // =========================================================================
  // Booking QR Ticket Modal
  // =========================================================================
  function showBookingQrTicketModal(bk) {
    const svg = makeQrSvg(bk.booking_code, 4);
    openInfoDialog(
      'VÉ ĐIỆN TỬ ĐẶT CHỖ TRỰC TUYẾN',
      `Mã vé QR Đặt chỗ — Ô ${bk.slot_code}`,
      `<div class="qr-ticket-card">
        <div class="qr-canvas-box">${svg}</div>
        <span class="qr-code-pill num">${esc(bk.booking_code)}</span>
        <p class="sp-hint">Xuất trình mã vé QR này trước Camera tại Trạm kiểm soát cổng khi xe vào hoặc ra bãi.</p>
        <div class="qr-ticket-meta">
          <dl class="ticket-rows">
            <dt>Vị trí ô đỗ đã giữ</dt><dd class="num">${esc(bk.slot_code)}</dd>
            <dt>Biển số đăng ký</dt><dd class="num">${esc(bk.license_plate)}</dd>
            <dt>Chủ phương tiện</dt><dd>${esc(bk.customer_name)} (${esc(bk.customer_phone || '—')})</dd>
            <dt>Khung giờ đặt</dt><dd class="num">${fmtDateTime(bk.start_time)} → ${fmtDateTime(bk.end_time)}</dd>
            <dt>Trạng thái</dt><dd>${esc(bk.status)}</dd>
          </dl>
        </div>
      </div>`
    );
  }

  // =========================================================================
  // Online Booking Modal (with Saved Vehicles Quick-Picker & PCCC B1 Lock)
  // =========================================================================
  function openCustomerBookingModal(slot) {
    const user = getLoggedInCustomer();
    const requiredVt = slot.vehicleType; // EV_CAR, EV_BIKE, GAS_CAR, GAS_BIKE
    const requiredMeta = VEHICLE_META[requiredVt] || { label: requiredVt };
    const allMyVehicles = getMyVehicles(user);
    // Chỉ lọc các phương tiện đã lưu tương thích với đúng loại xe của ô đang chọn
    const compatibleVehicles = allMyVehicles.filter((v) => (v.vehicle_type || '').toUpperCase() === requiredVt);
    const defaultVeh = compatibleVehicles.find((v) => v.is_default) || compatibleVehicles[0] || null;

    const defaultName = user?.cleanName || 'Phạm Minh Khách';
    const defaultPhone = user?.phone || '0906789012';
    const zMeta = ZONES[slot.zone];

    const now = new Date();
    const start = new Date(now.getTime() + 15 * 60000);
    const end = new Date(start.getTime() + 2 * 3600000);
    const toLocalInput = (d) => new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16);

    const savedPickerHtml = user ? `
      <div class="sp-field">
        <label class="sp-label" for="cbk-saved-vehicle">Chọn nhanh từ phương tiện đã lưu (Chỉ hiện ${esc(requiredMeta.label)} tương thích)</label>
        <select id="cbk-saved-vehicle" class="sp-select">
          ${compatibleVehicles.map((v) => `<option value="${v.id}" ${defaultVeh && defaultVeh.id === v.id ? 'selected' : ''}>${esc(v.license_plate)} — ${esc(v.brand || requiredMeta.label)} (${esc(v.color || 'Mặc định')})</option>`).join('')}
          <option value="" ${!defaultVeh ? 'selected' : ''}>-- Nhập thủ công biển số ${esc(requiredMeta.label)} mới --</option>
        </select>
        ${!compatibleVehicles.length ? `<span class="sp-hint">Tài khoản chưa lưu phương tiện loại "${esc(requiredMeta.label)}" nào. Bạn có thể nhập trực tiếp biển số bên dưới.</span>` : ''}
      </div>` : '';

    openInfoDialog(
      `ĐẶT CHỖ TRỰC TUYẾN • ZONE ${slot.zone}`,
      `Đặt giữ chỗ vị trí ${slot.code}`,
      `<form id="cust-booking-form" class="sp-form" novalidate>
        <div class="sp-slot-summary">
          <div>
            <div class="sp-slot-code num">Vị trí ô ${esc(slot.code)}</div>
            <div class="sp-slot-zone">${esc(zMeta.name)} • Dành riêng cho ${esc(requiredMeta.label)}</div>
          </div>
          <span class="sp-slot-rate num">${esc(getSlotRateText(slot))}</span>
        </div>

        ${savedPickerHtml}

        <div class="sp-field-grid">
          <div class="sp-field">
            <label class="sp-label" for="cbk-vehicle-type">Loại phương tiện *</label>
            <select id="cbk-vehicle-type" class="sp-select" disabled style="background:var(--bg-subtle);cursor:not-allowed;">
              <option value="${esc(requiredVt)}" selected>${esc(requiredMeta.label)}</option>
            </select>
          </div>
          <div class="sp-field">
            <label class="sp-label" for="cbk-plate">Biển số xe *</label>
            <input type="text" id="cbk-plate" class="sp-input num" required placeholder="VD: 51K-888.99" value="${esc(defaultVeh?.license_plate || '')}" autocomplete="off">
          </div>
        </div>

        <div class="sp-field-grid">
          <div class="sp-field">
            <label class="sp-label" for="cbk-name">Họ và tên khách hàng *</label>
            <input type="text" id="cbk-name" class="sp-input" required value="${esc(defaultName)}">
          </div>
          <div class="sp-field">
            <label class="sp-label" for="cbk-phone">Số điện thoại *</label>
            <input type="tel" id="cbk-phone" class="sp-input num" required value="${esc(defaultPhone)}">
          </div>
        </div>

        <div class="sp-field-grid">
          <div class="sp-field">
            <label class="sp-label" for="cbk-start">Giờ vào dự kiến *</label>
            <input type="datetime-local" id="cbk-start" class="sp-input num" required value="${toLocalInput(start)}">
          </div>
          <div class="sp-field">
            <label class="sp-label" for="cbk-end">Giờ ra dự kiến *</label>
            <input type="datetime-local" id="cbk-end" class="sp-input num" required value="${toLocalInput(end)}">
          </div>
        </div>

        <button type="submit" class="btn btn-emerald btn-block" id="cbk-submit-btn">
          ${iconSvg('qr-code', 16)}
          <span>Xác nhận Đặt chỗ &amp; Sinh Mã Vé QR</span>
        </button>
      </form>`
    );

    const savedSelect = $('cbk-saved-vehicle');
    const plateInput = $('cbk-plate');
    const submitBtn = $('cbk-submit-btn');

    function syncSavedVehicleLock() {
      const selectedId = Number(savedSelect?.value || 0);
      const found = compatibleVehicles.find((v) => v.id === selectedId);
      if (found && plateInput) {
        plateInput.value = found.license_plate;
        plateInput.readOnly = true;
        plateInput.style.background = 'var(--bg-subtle)';
        plateInput.style.cursor = 'not-allowed';
      } else if (plateInput) {
        plateInput.readOnly = false;
        plateInput.style.background = '';
        plateInput.style.cursor = '';
        if (savedSelect && !selectedId && compatibleVehicles.some((v) => v.license_plate === plateInput.value)) {
          plateInput.value = '';
        }
      }
    }

    savedSelect?.addEventListener('change', syncSavedVehicleLock);
    syncSavedVehicleLock();

    $('cust-booking-form')?.addEventListener('submit', async (e) => {
      e.preventDefault();
      const plateVal = plateInput?.value?.trim();
      if (!plateVal || plateVal.length < 5) {
        toast('Vui lòng nhập biển số xe hợp lệ (ví dụ: 51K-888.99).');
        return;
      }

      if (submitBtn) submitBtn.disabled = true;
      const payload = {
        slotCode: slot.code,
        licensePlate: plateVal,
        vehicleType: requiredVt,
        customerName: $('cbk-name')?.value,
        customerPhone: $('cbk-phone')?.value,
        startTime: $('cbk-start')?.value ? new Date($('cbk-start').value).toISOString() : null,
        endTime: $('cbk-end')?.value ? new Date($('cbk-end').value).toISOString() : null
      };

      const res = await fetch('/api/bookings', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });
      const data = await res.json();
      if (submitBtn) submitBtn.disabled = false;

      if (!res.ok) {
        toast(data.message || 'Không thể đặt chỗ do trùng lịch.');
        return;
      }

      toast(data.message || 'Đặt chỗ thành công!');
      await syncFromServer();
      if (data.booking) showBookingQrTicketModal(data.booking);
    });
  }

  // =========================================================================
  // Personal Vehicle Registration & Management (Add / Edit / Delete)
  // =========================================================================
  function openMyVehiclesModal(editVehicle = null) {
    const user = getLoggedInCustomer();
    if (!user) {
      toast('Vui lòng đăng nhập tài khoản Khách hàng để quản lý phương tiện cá nhân.');
      return;
    }

    const myVehicles = getMyVehicles(user);
    const listHtml = myVehicles.map((v) => {
      const vMeta = VEHICLE_META[v.vehicle_type] || { label: v.vehicle_type };
      return `<div class="item-card">
        <div class="item-card-top">
          <div>
            <strong class="num">${esc(v.license_plate)}</strong>
            ${v.is_default ? '<span class="badge-pill badge-blue">Xe mặc định</span>' : ''}
            <div class="item-card-meta">
              <span>${esc(vMeta.label)} • Hãng: <strong>${esc(v.brand || '—')}</strong> • Màu: <strong>${esc(v.color || '—')}</strong></span>
            </div>
          </div>
          <div class="action-row">
            <button type="button" class="btn btn-outline btn-sm" data-veh-edit="${v.id}">Sửa</button>
            <button type="button" class="btn btn-danger-outline btn-sm" data-veh-del="${v.id}">Xóa</button>
          </div>
        </div>
      </div>`;
    }).join('');

    openInfoDialog(
      'QUẢN LÝ PHƯƠNG TIỆN CÁ NHÂN',
      editVehicle ? `Cập nhật phương tiện ${editVehicle.license_plate}` : `Phương tiện đã lưu của tôi (${myVehicles.length} xe)`,
      `<form id="veh-crud-form" class="sp-form" novalidate>
        <div class="sp-field-grid">
          <div class="sp-field">
            <label class="sp-label" for="veh-plate">Biển số xe *</label>
            <input type="text" id="veh-plate" class="sp-input num" required placeholder="VD: 51K-901.23" value="${esc(editVehicle?.license_plate || '')}">
          </div>
          <div class="sp-field">
            <label class="sp-label" for="veh-type">Loại phương tiện *</label>
            <select id="veh-type" class="sp-select">
              <option value="GAS_CAR" ${editVehicle?.vehicle_type === 'GAS_CAR' ? 'selected' : ''}>Ô tô xăng</option>
              <option value="GAS_BIKE" ${editVehicle?.vehicle_type === 'GAS_BIKE' ? 'selected' : ''}>Xe máy xăng</option>
              <option value="EV_CAR" ${editVehicle?.vehicle_type === 'EV_CAR' ? 'selected' : ''}>Ô tô điện (EV)</option>
              <option value="EV_BIKE" ${editVehicle?.vehicle_type === 'EV_BIKE' ? 'selected' : ''}>Xe máy điện (EV)</option>
            </select>
          </div>
        </div>
        <div class="sp-field-grid">
          <div class="sp-field">
            <label class="sp-label" for="veh-brand">Hãng / Dòng xe</label>
            <input type="text" id="veh-brand" class="sp-input" placeholder="VD: VinFast VF8, Honda SH..." value="${esc(editVehicle?.brand || '')}">
          </div>
          <div class="sp-field">
            <label class="sp-label" for="veh-color">Màu xe</label>
            <input type="text" id="veh-color" class="sp-input" placeholder="VD: Xanh dương, Trắng..." value="${esc(editVehicle?.color || '')}">
          </div>
        </div>
        <label style="display:flex;align-items:center;gap:8px;font-size:13px;cursor:pointer;">
          <input type="checkbox" id="veh-default" ${editVehicle?.is_default ? 'checked' : ''}>
          <span>Đặt làm phương tiện mặc định khi đặt chỗ</span>
        </label>
        <div class="action-row">
          <button type="submit" class="btn btn-emerald" id="veh-save-btn">
            ${editVehicle ? 'Lưu thay đổi phương tiện' : 'Đăng ký phương tiện mới'}
          </button>
          ${editVehicle ? '<button type="button" class="btn btn-outline" id="veh-cancel-edit">Hủy chỉnh sửa</button>' : ''}
        </div>
      </form>
      <div class="booking-list" style="margin-top:8px;">
        ${listHtml || '<p class="sp-hint">Bạn chưa đăng ký phương tiện nào. Thêm biển số xe để đặt chỗ nhanh chỉ với 1 chạm.</p>'}
      </div>`,
      true
    );

    $('veh-cancel-edit')?.addEventListener('click', () => openMyVehiclesModal(null));

    $('veh-crud-form')?.addEventListener('submit', async (e) => {
      e.preventDefault();
      const plate = $('veh-plate')?.value?.trim();
      if (!plate) { toast('Vui lòng nhập biển số xe.'); return; }

      const payload = {
        ownerName: user.cleanName,
        ownerPhone: user.phone || '0906789012',
        licensePlate: plate,
        vehicleType: $('veh-type')?.value || 'GAS_CAR',
        brand: $('veh-brand')?.value?.trim(),
        color: $('veh-color')?.value?.trim(),
        isDefault: Boolean($('veh-default')?.checked)
      };

      const url = editVehicle ? `/api/vehicles/${editVehicle.id}` : '/api/vehicles';
      const method = editVehicle ? 'PUT' : 'POST';
      const res = await fetch(url, {
        method,
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });
      const data = await res.json();
      if (!res.ok) { toast(data.message || 'Không thể lưu phương tiện.'); return; }

      toast(data.message || 'Đã lưu thông tin phương tiện.');
      await syncFromServer();
      openMyVehiclesModal(null);
    });

    document.querySelectorAll('[data-veh-edit]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const id = Number(btn.getAttribute('data-veh-edit'));
        const found = myVehicles.find((x) => x.id === id);
        if (found) openMyVehiclesModal(found);
      });
    });

    document.querySelectorAll('[data-veh-del]').forEach((btn) => {
      btn.addEventListener('click', async () => {
        const id = Number(btn.getAttribute('data-veh-del'));
        const res = await fetch(`/api/vehicles/${id}`, { method: 'DELETE' });
        const data = await res.json();
        if (!res.ok) { toast(data.message || 'Không thể xóa phương tiện.'); return; }
        toast(data.message || 'Đã xóa phương tiện.');
        await syncFromServer();
        openMyVehiclesModal(null);
      });
    });
  }

  // =========================================================================
  // My Bookings Modal — View QR, Extend (+1h/+2h/+3h) & Cancel Reservation
  // =========================================================================
  function openCustomerBookingsListModal() {
    const user = getLoggedInCustomer();
    const myBookings = getMyBookings(user);

    const listHtml = myBookings.map((b) => {
      const canModify = b.status === 'RESERVED';
      const canExtendCheckedIn = b.status === 'CHECKED_IN';
      const statusBadge = b.status === 'RESERVED'
        ? '<span class="badge-pill badge-amber">Đã giữ chỗ</span>'
        : b.status === 'CHECKED_IN'
          ? '<span class="badge-pill badge-blue">Đang gửi tại bãi</span>'
          : b.status === 'COMPLETED'
            ? '<span class="badge-pill badge-green">Đã hoàn tất</span>'
            : b.status === 'EXPIRED'
              ? '<span class="badge-pill badge-slate">Hết hạn (Quá 15p)</span>'
              : '<span class="badge-pill badge-slate">Đã hủy</span>';

      return `<div class="item-card">
        <div class="item-card-top">
          <div>
            <strong class="num">${esc(b.booking_code)}</strong>
            <span class="num"> • Ô ${esc(b.slot_code)} (${esc(b.license_plate)})</span>
            ${statusBadge}
            <div class="item-card-meta num">
              <span>Khung giờ: ${fmtDateTime(b.start_time)} → ${fmtDateTime(b.end_time)}</span>
            </div>
          </div>
          <div class="action-row">
            <button type="button" class="btn btn-emerald btn-sm" data-cust-view-qr="${esc(b.booking_code)}">Vé QR</button>
          </div>
        </div>
        ${(canModify || canExtendCheckedIn) ? `
          <div class="action-row" style="padding-top:6px;border-top:1px solid var(--border);">
            <select class="mp-renew-select num" data-ext-select="${b.id}" style="max-width:170px;" aria-label="Chọn số giờ gia hạn">
              <option value="1">Gia hạn +1 giờ</option>
              <option value="2">Gia hạn +2 giờ</option>
              <option value="3">Gia hạn +3 giờ</option>
            </select>
            <button type="button" class="btn btn-outline btn-sm" data-ext-btn="${b.id}">Gia hạn giờ</button>
            ${canModify ? `<button type="button" class="btn btn-danger-outline btn-sm" data-cancel-btn="${b.id}">Hủy đặt chỗ</button>` : ''}
          </div>` : ''}
      </div>`;
    }).join('');

    openInfoDialog(
      'QUẢN LÝ LỊCH ĐẶT CHỖ CÁ NHÂN',
      `Lịch đặt chỗ & Vé QR của tôi (${myBookings.length} vé)`,
      `<div class="booking-list">
        ${listHtml || '<p class="sp-hint">Tài khoản của bạn chưa có vé đặt chỗ nào. Hãy bấm vào một ô màu xanh lá trên sơ đồ 150 chỗ để đặt lịch.</p>'}
      </div>`,
      true
    );

    document.querySelectorAll('[data-cust-view-qr]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const code = btn.getAttribute('data-cust-view-qr');
        const found = myBookings.find((x) => x.booking_code === code);
        if (found) showBookingQrTicketModal(found);
      });
    });

    document.querySelectorAll('[data-ext-btn]').forEach((btn) => {
      btn.addEventListener('click', async () => {
        const id = Number(btn.getAttribute('data-ext-btn'));
        const sel = document.querySelector(`[data-ext-select="${id}"]`);
        const addHours = Number(sel?.value || 1);
        btn.disabled = true;
        const res = await fetch(`/api/bookings/${id}/extend`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ addHours })
        });
        const data = await res.json();
        btn.disabled = false;
        if (!res.ok) { toast(data.message || 'Không thể gia hạn đặt chỗ.'); return; }
        toast(data.message || 'Đã gia hạn đặt chỗ thành công!');
        await syncFromServer();
        openCustomerBookingsListModal();
      });
    });

    document.querySelectorAll('[data-cancel-btn]').forEach((btn) => {
      btn.addEventListener('click', async () => {
        const id = Number(btn.getAttribute('data-cancel-btn'));
        btn.disabled = true;
        const res = await fetch(`/api/bookings/${id}/cancel`, { method: 'POST' });
        const data = await res.json();
        btn.disabled = false;
        if (!res.ok) { toast(data.message || 'Không thể hủy đặt chỗ.'); return; }
        toast(data.message || 'Đã hủy đặt chỗ và giải phóng ô đỗ.');
        await syncFromServer();
        openCustomerBookingsListModal();
      });
    });
  }

  // =========================================================================
  // Personal Parking History, QR Tickets & Printable Invoices
  // =========================================================================
  function showCustomerInvoiceModal(sess) {
    const svg = makeQrSvg(sess.qr_token, 3);
    openInfoDialog(
      'HÓA ĐƠN THANH TOÁN ĐIỆN TỬ',
      `Hóa đơn lượt gửi #${sess.id} — Ô ${sess.slot_code}`,
      `<div class="invoice-sheet">
        <div class="invoice-head">
          <div>
            <strong style="font-size:16px;color:var(--forest-950);">SMARTPARK HỒ CHÍ MINH</strong>
            <div class="sp-hint">Biên lai thanh toán dịch vụ đỗ xe &amp; sạc EV</div>
            <div class="sp-hint num">Mã QR giao dịch: <strong>${esc(sess.qr_token)}</strong></div>
          </div>
          <div style="width:84px;height:84px;">${svg}</div>
        </div>
        <dl class="ticket-rows">
          <dt>Khách hàng</dt><dd>${esc(sess.customer_name || 'Khách vãng lai')}</dd>
          <dt>Biển số xe</dt><dd class="num">${esc(sess.license_plate)}</dd>
          <dt>Vị trí ô đỗ</dt><dd class="num">${esc(sess.slot_code)}</dd>
          <dt>Giờ vào bãi</dt><dd class="num">${fmtDateTime(sess.check_in_time)}</dd>
          <dt>Giờ ra bãi</dt><dd class="num">${sess.check_out_time ? fmtDateTime(sess.check_out_time) : 'Đang đỗ tại bãi'}</dd>
          <dt>Thời lượng tính phí</dt><dd class="num">${Number(sess.duration_hours || 0).toFixed(1)} giờ</dd>
          <dt>Phương thức</dt><dd>${sess.payment_method === 'QR_TRANSFER' ? 'Chuyển khoản QR' : sess.payment_method === 'CASH' ? 'Tiền mặt' : esc(sess.payment_method)}</dd>
          <dt>Chi tiết tính phí</dt><dd>${esc(sess.notes || 'Theo biểu phí phân khu SmartPark')}</dd>
        </dl>
        <div class="invoice-total">
          <span>Tổng thanh toán</span>
          <span class="num">${vnd(sess.fee_amount)}</span>
        </div>
      </div>
      <div class="action-row no-print">
        <button type="button" class="btn btn-emerald" id="btn-print-cust-inv">
          ${iconSvg('printer', 16)} <span>In / Xuất hóa đơn PDF</span>
        </button>
        <button type="button" class="btn btn-outline" id="btn-back-history">Quay lại lịch sử</button>
      </div>`,
      true
    );

    $('btn-print-cust-inv')?.addEventListener('click', () => window.print());
    $('btn-back-history')?.addEventListener('click', () => openMyHistoryModal());
  }

  function openMyHistoryModal() {
    const user = getLoggedInCustomer();
    if (!user) {
      toast('Vui lòng đăng nhập tài khoản Khách hàng để xem lịch sử gửi xe.');
      return;
    }

    const mySessions = getMySessions(user);
    const listHtml = mySessions.map((s) => {
      const badge = s.status === 'ACTIVE'
        ? '<span class="badge-pill badge-blue">Đang đỗ trong bãi</span>'
        : '<span class="badge-pill badge-green">Đã thanh toán</span>';
      return `<div class="item-card">
        <div class="item-card-top">
          <div>
            <strong class="num">${esc(s.slot_code)} • ${esc(s.license_plate)}</strong>
            ${badge}
            <div class="item-card-meta num">
              <span>Vào: ${fmtDateTime(s.check_in_time)} ${s.check_out_time ? `→ Ra: ${fmtDateTime(s.check_out_time)}` : ''}</span>
              <span>Mã vé: <strong>${esc(s.qr_token)}</strong> • Phí: <strong>${s.status === 'COMPLETED' ? vnd(s.fee_amount) : 'Tạm tính khi ra cổng'}</strong></span>
            </div>
          </div>
          <div class="action-row">
            <button type="button" class="btn btn-outline btn-sm" data-hist-inv="${s.id}">Hóa đơn / QR</button>
          </div>
        </div>
      </div>`;
    }).join('');

    openInfoDialog(
      'LỊCH SỬ GỬI XE & HÓA ĐƠN CÁ NHÂN',
      `Lịch sử giao dịch của ${user.cleanName} (${mySessions.length} lượt)`,
      `<div class="booking-list">
        ${listHtml || '<p class="sp-hint">Tài khoản của bạn chưa phát sinh lượt gửi xe hoàn tất nào.</p>'}
      </div>`,
      true
    );

    document.querySelectorAll('[data-hist-inv]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const id = Number(btn.getAttribute('data-hist-inv'));
        const found = mySessions.find((x) => x.id === id);
        if (found) showCustomerInvoiceModal(found);
      });
    });
  }

  // =========================================================================
  // Real-time Expiry & EV Full-Charge Notifications
  // =========================================================================
  function computeCustomerNotifications() {
    const user = getLoggedInCustomer();
    if (!user) return [];

    const now = Date.now();
    const list = [];

    // 1A. Reserved bookings (chưa vào cổng) — nhắc giờ Check-in & quy tắc tự hủy sau 15 phút
    getMyBookings(user).filter((b) => b.status === 'RESERVED').forEach((b) => {
      const startMs = new Date(b.start_time).getTime();
      const minsToStart = Math.round((startMs - now) / 60000);
      const isUrgent = minsToStart <= 15;
      list.push({
        type: isUrgent ? 'warn' : 'info',
        title: minsToStart <= 0
          ? `Đã đến giờ Check-in ô ${b.slot_code} (${b.license_plate})`
          : `Lịch đặt chỗ đang giữ tại ô ${b.slot_code} (${b.license_plate})`,
        detail: minsToStart <= 0
          ? `Vui lòng quét mã QR vào cổng ngay (quá 15 phút sau giờ hẹn ${fmtDateTime(b.start_time)} hệ thống sẽ tự động hủy đơn EXPIRED và trả ô trống).`
          : `Giờ hẹn vào lúc ${fmtDateTime(b.start_time)} (còn khoảng ${minsToStart} phút). Cổng mở Check-in sớm tối đa 15 phút và tự hủy nếu đến trễ quá 15 phút.`,
        actionLabel: 'Xem vé QR / Gia hạn',
        action: 'bookings'
      });
    });

    // 1B. Checked-in bookings (đang gửi tại bãi) — nhắc sắp hết giờ & phụ phí 1.5x quá 15p ân hạn
    getMyBookings(user).filter((b) => b.status === 'CHECKED_IN').forEach((b) => {
      const endMs = new Date(b.end_time).getTime();
      const minsLeft = Math.round((endMs - now) / 60000);
      if (minsLeft <= 45) {
        list.push({
          type: 'warn',
          title: minsLeft > 0
            ? `Sắp hết giờ đỗ xe tại ô ${b.slot_code} (${b.license_plate})`
            : `Xe ${b.license_plate} tại ô ${b.slot_code} đã vượt giờ hẹn ra`,
          detail: minsLeft > 0
            ? `Còn khoảng ${minsLeft} phút trước khi hết khung giờ (${fmtDateTime(b.end_time)}). Quá 15 phút ân hạn sẽ áp dụng phụ phí ${state.pricing.overtime_multiplier}x.`
            : `Khung giờ đã quá hạn (${fmtDateTime(b.end_time)}) — vui lòng gia hạn thêm giờ hoặc ra cổng để hạn chế phụ phí ${state.pricing.overtime_multiplier}x.`,
          actionLabel: 'Gia hạn thêm giờ',
          action: 'bookings'
        });
      }
    });

    // 2. Active EV charging session alerts
    getMySessions(user).filter((s) => s.status === 'ACTIVE').forEach((s) => {
      const isEv = s.slot_code.startsWith('EV-') || (s.vehicle_type || '').startsWith('EV');
      const hoursIn = Math.max(0.2, (now - new Date(s.check_in_time).getTime()) / 3600000);
      if (isEv) {
        const estMinsToFull = Math.max(5, Math.round(90 - hoursIn * 30));
        list.push({
          type: 'ev',
          title: `Đang sạc xe điện tại trụ ${s.slot_code} (${s.license_plate})`,
          detail: `Dự kiến sạc đầy trong khoảng ${estMinsToFull} phút nữa. Lưu ý: sau khi đầy pin có ${state.pricing.charger_idle_grace_minutes} phút miễn phí rời trụ, sau đó tính phí chiếm trụ ${vnd(state.pricing.charger_idle_fee_per_min)}/phút.`,
          actionLabel: 'Xem trạng thái phiên',
          action: 'history'
        });
      } else {
        list.push({
          type: 'info',
          title: `Xe ${s.license_plate} đang đỗ tại ô ${s.slot_code}`,
          detail: `Thời gian đã đỗ khoảng ${hoursIn.toFixed(1)} giờ (vào lúc ${fmtDateTime(s.check_in_time)}).`,
          actionLabel: 'Xem vé QR',
          action: 'history'
        });
      }
    });

    // 3. Monthly pass expiry reminder
    getMyMonthlyPasses(user).filter((m) => m.status === 'ACTIVE').forEach((m) => {
      const daysLeft = Math.max(0, Math.round((new Date(m.end_date).getTime() - now) / 86400000));
      list.push({
        type: daysLeft <= 7 ? 'warn' : 'info',
        title: `Gói vé tháng cố định ô ${m.slot_code} còn ${daysLeft} ngày hiệu lực`,
        detail: `Hiệu lực đến ngày ${fmtDateOnly(m.end_date)} cho biển số ${m.license_plate}. Bạn có thể gia hạn bất cứ lúc nào với ưu đãi lên tới -15%.`,
        actionLabel: 'Đi tới gói vé tháng',
        action: 'monthly'
      });
    });

    return list;
  }

  function updateNotificationBadge() {
    const user = getLoggedInCustomer();
    const notifs = computeCustomerNotifications();
    const count = notifs.length;

    const btn = $('nav-notif-btn');
    const badge = $('nav-notif-badge');
    const ddCount = $('dropdown-notif-count');

    if (btn) btn.hidden = !user;
    if (badge) {
      badge.textContent = count;
      badge.hidden = count === 0;
    }
    if (ddCount) {
      ddCount.textContent = count;
      ddCount.hidden = count === 0;
    }
  }

  function openNotificationsModal() {
    const user = getLoggedInCustomer();
    if (!user) {
      toast('Vui lòng đăng nhập để xem thông báo cá nhân.');
      return;
    }
    const notifs = computeCustomerNotifications();
    const html = notifs.map((n, idx) => `
      <div class="item-card notif-card ${n.type === 'warn' ? 'is-warn' : n.type === 'ev' ? 'is-ev' : ''}">
        <div class="item-card-top">
          <strong>${esc(n.title)}</strong>
          <button type="button" class="btn btn-outline btn-sm" data-notif-act="${idx}">${esc(n.actionLabel)}</button>
        </div>
        <p class="item-card-meta">${esc(n.detail)}</p>
      </div>
    `).join('');

    openInfoDialog(
      'TRUNG TÂM THÔNG BÁO & NHẮC GIỜ',
      `Thông báo cho ${user.cleanName} (${notifs.length})`,
      `<div class="booking-list">
        ${html || '<p class="sp-hint">Hiện không có cảnh báo sắp hết giờ đặt chỗ hoặc sạc EV nào.</p>'}
      </div>`,
      true
    );

    document.querySelectorAll('[data-notif-act]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const n = notifs[Number(btn.getAttribute('data-notif-act'))];
        if (!n) return;
        if (n.action === 'bookings') openCustomerBookingsListModal();
        else if (n.action === 'history') openMyHistoryModal();
        else if (n.action === 'monthly') {
          $('info-dialog')?.close();
          $('goi-ve-thang')?.scrollIntoView({ behavior: 'smooth' });
        }
      });
    });
  }

  function onSlotClick(code) {
    const slot = state.slots.find((s) => s.code === code);
    if (!slot) return;

    if (slot.status === 'AVAILABLE') {
      openCustomerBookingModal(slot);
      return;
    }

    const user = getLoggedInCustomer();
    if (slot.status === 'RESERVED' && user) {
      const myPass = getMyMonthlyPasses(user).find((m) => m.slot_code === slot.code && m.status === 'ACTIVE');
      if (myPass) { showMonthlyPassQrModal(myPass); return; }
      const myBk = getMyBookings(user).find((b) => b.slot_code === slot.code && b.status === 'RESERVED');
      if (myBk) { showBookingQrTicketModal(myBk); return; }
    }

    // Show full Slot Detail & Pricing breakdown
    openSlotDetailModal(slot);
  }

  // =========================================================================
  // Fixed-Slot Monthly Pass Registration & Renewal
  // =========================================================================
  function computeMonthlyPriceClient(zoneKey, vehicleType, months) {
    const isBike = vehicleType === 'GAS_BIKE' || vehicleType === 'EV_BIKE';
    const isEv = vehicleType === 'EV_CAR' || vehicleType === 'EV_BIKE' || zoneKey === 'EV';

    let baseMonthly = 1200000;
    if (isBike) {
      baseMonthly = isEv ? 300000 : 250000;
    } else if (zoneKey === 'VIP') {
      baseMonthly = 2200000;
    } else if (zoneKey === 'EV') {
      baseMonthly = 1600000;
    } else if (zoneKey === 'TH') {
      baseMonthly = 1500000;
    }

    const discount = months === 12 ? 15 : months === 6 ? 10 : months === 3 ? 5 : 0;
    const total = Math.round(baseMonthly * months * ((100 - discount) / 100));
    return { baseMonthly, discount, total };
  }

  function syncMonthlyVehicleOptions() {
    const zoneKey = $('mp-zone')?.value || 'NT';
    const vSelect = $('mp-vehicle-type');
    if (!vSelect) return;

    const allowedByZone = {
      EV:  [['EV_CAR', 'Ô tô điện'], ['EV_BIKE', 'Xe máy điện']],
      NT:  [['GAS_CAR', 'Ô tô xăng'], ['GAS_BIKE', 'Xe máy xăng']],
      TH:  [['GAS_CAR', 'Ô tô xăng'], ['GAS_BIKE', 'Xe máy xăng']],
      VIP: [['GAS_CAR', 'Ô tô xăng']]
    };
    const opts = allowedByZone[zoneKey] || allowedByZone.NT;
    const prev = vSelect.value;
    vSelect.innerHTML = opts.map(([val, lbl]) => `<option value="${val}">${lbl}</option>`).join('');
    if (opts.some(([val]) => val === prev)) vSelect.value = prev;
  }

  function populateMonthlySlotDropdown() {
    syncMonthlyVehicleOptions();
    const zoneKey = $('mp-zone')?.value || 'NT';
    const vType = $('mp-vehicle-type')?.value || 'GAS_CAR';
    const slotSelect = $('mp-slot-select');
    const pcccWarn = $('mp-pccc-warning');
    const submitBtn = $('mp-submit-btn');

    const isBike = vType === 'GAS_BIKE' || vType === 'EV_BIKE';
    if (pcccWarn) pcccWarn.hidden = true;

    const { baseMonthly, discount, total } = computeMonthlyPriceClient(zoneKey, vType, state.selectedMonths);
    const vPct = state.appliedVoucher ? state.appliedVoucher.discount_percent : 0;
    const finalTotal = vPct > 0 ? Math.round(total * ((100 - vPct) / 100)) : total;
    if ($('mp-price-formula')) $('mp-price-formula').textContent = `Đơn giá: ${vnd(baseMonthly)}/tháng × ${state.selectedMonths} tháng${vPct > 0 ? ` • Voucher ${state.appliedVoucher.code} (-${vPct}%)` : ''}`;
    if ($('mp-price-total')) $('mp-price-total').textContent = vnd(finalTotal);
    if ($('mp-discount-badge')) $('mp-discount-badge').textContent = (discount + vPct) > 0 ? `Tổng ưu đãi -${discount + vPct}%` : 'Không chiết khấu';

    if (!slotSelect) return;

    const lockedByPasses = new Set(state.monthlyPasses.filter((m) => m.status === 'ACTIVE').map((m) => m.slot_code));
    const zoneIsActive = state.zones[`ZONE-${zoneKey}`]?.is_active !== false;
    const availableSlots = !zoneIsActive ? [] : state.slots.filter((s) => {
      if (s.zone !== zoneKey) return false;
      if (s.status !== 'AVAILABLE' || lockedByPasses.has(s.code)) return false;
      const slotIsBike = s.code.includes('-X');
      return isBike ? slotIsBike : !slotIsBike;
    });

    if (!availableSlots.length) {
      slotSelect.innerHTML = `<option value="">${!zoneIsActive ? 'Phân khu này hiện đang tạm ngưng tiếp nhận' : 'Không còn ô trống phù hợp trong phân khu này'}</option>`;
      if (submitBtn) submitBtn.disabled = true;
    } else {
      slotSelect.innerHTML = availableSlots.map((s) =>
        `<option value="${esc(s.code)}">Ô cố định ${esc(s.code)} — Còn trống (${esc(getSlotRateText(s))})</option>`
      ).join('');
      if (submitBtn) submitBtn.disabled = false;
    }
  }

  function showMonthlyPassQrModal(pass) {
    const svg = makeQrSvg(pass.pass_code, 4);
    openInfoDialog(
      'THẺ VÉ THÁNG CỐ ĐỊNH CHỖ',
      `Vé tháng ${pass.pass_code} — Ô ${pass.slot_code}`,
      `<div class="qr-ticket-card">
        <div class="qr-canvas-box">${svg}</div>
        <span class="qr-code-pill num">${esc(pass.pass_code)}</span>
        <p class="sp-hint">Vị trí ô <strong>${esc(pass.slot_code)}</strong> đã được khóa cố định riêng cho biển số <strong>${esc(pass.license_plate)}</strong>.</p>
        <div class="qr-ticket-meta">
          <dl class="ticket-rows">
            <dt>Ô đỗ khóa cố định</dt><dd class="num">${esc(pass.slot_code)} (${esc(pass.zone_code)})</dd>
            <dt>Hình thức vào/ra cổng</dt><dd>Quét trực tiếp mã QR Vé tháng tại cổng (Ticketless — Miễn phí đỗ xe)</dd>
            <dt>Biển số xe</dt><dd class="num">${esc(pass.license_plate)}</dd>
            <dt>Chủ vé tháng</dt><dd>${esc(pass.customer_name)} (${esc(pass.customer_phone)})</dd>
            <dt>Tổng kỳ hạn</dt><dd class="num">${pass.months} tháng (Ưu đãi -${pass.discount_percent}%)</dd>
            <dt>Hiệu lực đến</dt><dd class="num">${fmtDateOnly(pass.end_date)}</dd>
            <dt>Tổng phí đã tính</dt><dd class="num">${vnd(pass.total_amount)}</dd>
          </dl>
        </div>
      </div>`
    );
  }

  function openRenewMonthlyPassPaymentModal(pass, addMonths) {
    const zoneKey = (pass.zone_code || 'ZONE-NT').replace('ZONE-', '');
    const { baseMonthly, discount, total: baseTotal } = computeMonthlyPriceClient(zoneKey, pass.vehicle_type || 'GAS_CAR', addMonths);
    const currentEnd = new Date(pass.end_date);
    const baseDate = currentEnd.getTime() > Date.now() ? currentEnd : new Date();
    const newEnd = new Date(baseDate);
    newEnd.setMonth(newEnd.getMonth() + addMonths);
    const transferRef = `GIAHAN ${pass.pass_code} ${addMonths}T`;

    // Tự kế thừa mã ưu đãi đang áp dụng trên trang nếu tương thích với phân khu của gói vé tháng
    let renewVoucher = (state.appliedVoucher && (state.appliedVoucher.applicable_target !== 'EV' || pass.zone_code === 'ZONE-EV'))
      ? state.appliedVoucher
      : null;

    const computeRenewFinal = () => {
      const vPct = renewVoucher ? Number(renewVoucher.discount_percent || 0) : 0;
      const finalAmt = vPct > 0 ? Math.round(baseTotal * ((100 - vPct) / 100)) : baseTotal;
      return { vPct, finalAmt };
    };

    const initCalc = computeRenewFinal();
    const payQrSvg = makeQrSvg(`SMARTPARK-PAY|${transferRef}|${initCalc.finalAmt}`, 3);

    openInfoDialog(
      'XÁC NHẬN THANH TOÁN GIA HẠN',
      `Gia hạn gói vé tháng ${pass.pass_code} (+${addMonths} tháng)`,
      `<div class="invoice-sheet">
        <div class="invoice-head">
          <div>
            <strong style="font-size:15.5px;color:var(--forest-950);">Thông tin thanh toán gia hạn</strong>
            <div class="sp-hint">Vui lòng kiểm tra kỹ kỳ hạn và số tiền trước khi xác nhận thanh toán.</div>
            <div class="sp-hint num">Nội dung CK: <strong>${esc(transferRef)}</strong></div>
          </div>
          <div style="width:86px;height:86px;" id="mp-renew-qr-box">${payQrSvg}</div>
        </div>
        <dl class="ticket-rows">
          <dt>Mã vé tháng</dt><dd class="num">${esc(pass.pass_code)}</dd>
          <dt>Vị trí ô cố định</dt><dd class="num">${esc(pass.slot_code)} (${esc(pass.zone_code)})</dd>
          <dt>Biển số xe</dt><dd class="num">${esc(pass.license_plate)}</dd>
          <dt>Kỳ hạn gia hạn thêm</dt><dd class="num" id="mp-renew-discount-line">+${addMonths} tháng ${discount > 0 ? `(Ưu đãi -${discount}%${initCalc.vPct > 0 ? ` + Voucher ${esc(renewVoucher.code)} -${initCalc.vPct}%` : ''})` : (initCalc.vPct > 0 ? `(Voucher ${esc(renewVoucher.code)} -${initCalc.vPct}%)` : '(Không chiết khấu)')}</dd>
          <dt>Đơn giá gói tháng</dt><dd class="num">${vnd(baseMonthly)}/tháng</dd>
          <dt>Hiệu lực mới đến</dt><dd class="num"><strong>${fmtDateOnly(newEnd.toISOString())}</strong></dd>
        </dl>
        <div class="sp-field" style="margin-top:4px;">
          <label class="sp-label" for="mp-renew-voucher-code">Mã Ưu đãi / Voucher</label>
          <div style="display:grid;grid-template-columns:1fr auto;gap:8px;">
            <input type="text" id="mp-renew-voucher-code" class="sp-input num" value="${esc(renewVoucher?.code || '')}" placeholder="Nhập mã ưu đãi để giảm thêm...">
            <button type="button" class="btn btn-outline" id="btn-renew-apply-voucher">Áp dụng</button>
          </div>
          <span class="sp-hint" id="mp-renew-voucher-status" style="color:${renewVoucher ? '#047857' : ''};">${renewVoucher ? `Đang áp dụng mã ${esc(renewVoucher.code)}: Giảm thêm ${renewVoucher.discount_percent}%` : ''}</span>
        </div>
        <div class="sp-field" style="margin-top:4px;">
          <label class="sp-label" for="mp-renew-pay-method">Phương thức thanh toán</label>
          <select id="mp-renew-pay-method" class="sp-select">
            <option value="VIETQR" selected>Chuyển khoản ngân hàng (Quét mã VietQR)</option>
            <option value="EWALLET">Ví điện tử (MoMo / VNPay)</option>
            <option value="CARD">Thẻ ATM nội địa / Visa / Mastercard</option>
          </select>
        </div>
        <div class="invoice-total">
          <span>Số tiền cần thanh toán</span>
          <span class="num" id="mp-renew-final-total">${vnd(initCalc.finalAmt)}</span>
        </div>
      </div>
      <div class="action-row" style="justify-content:flex-end;margin-top:4px;">
        <button type="button" class="btn btn-outline" id="btn-cancel-renew-pay">Hủy bỏ</button>
        <button type="button" class="btn btn-emerald" id="btn-confirm-renew-pay">Xác nhận thanh toán &amp; Gia hạn</button>
      </div>`,
      true
    );

    const refreshRenewPriceUi = () => {
      const { vPct, finalAmt } = computeRenewFinal();
      if ($('mp-renew-final-total')) $('mp-renew-final-total').textContent = vnd(finalAmt);
      if ($('mp-renew-qr-box')) $('mp-renew-qr-box').innerHTML = makeQrSvg(`SMARTPARK-PAY|${transferRef}|${finalAmt}`, 3);
      if ($('mp-renew-discount-line')) {
        $('mp-renew-discount-line').textContent = `+${addMonths} tháng ${discount > 0
          ? `(Ưu đãi -${discount}%${vPct > 0 ? ` + Voucher ${renewVoucher.code} -${vPct}%` : ''})`
          : (vPct > 0 ? `(Voucher ${renewVoucher.code} -${vPct}%)` : '(Không chiết khấu)')}`;
      }
    };

    $('btn-renew-apply-voucher')?.addEventListener('click', async () => {
      const code = $('mp-renew-voucher-code')?.value?.trim() || '';
      const stEl = $('mp-renew-voucher-status');
      if (!code) {
        renewVoucher = null;
        if (stEl) { stEl.style.color = ''; stEl.textContent = ''; }
        refreshRenewPriceUi();
        return;
      }
      const res = await fetch('/api/vouchers/validate', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ code, zoneCode: pass.zone_code })
      });
      const data = await res.json();
      if (!res.ok || !data.voucher) {
        renewVoucher = null;
        if (stEl) { stEl.style.color = '#B91C1C'; stEl.textContent = data.message || 'Mã ưu đãi không hợp lệ.'; }
        refreshRenewPriceUi();
        return;
      }
      renewVoucher = data.voucher;
      if (stEl) { stEl.style.color = '#047857'; stEl.textContent = data.message || `Áp dụng mã ${data.voucher.code} (-${data.voucher.discount_percent}%)`; }
      refreshRenewPriceUi();
    });

    $('btn-cancel-renew-pay')?.addEventListener('click', () => $('info-dialog')?.close());
    $('btn-confirm-renew-pay')?.addEventListener('click', async () => {
      const confirmBtn = $('btn-confirm-renew-pay');
      const { finalAmt } = computeRenewFinal();
      if (confirmBtn) {
        confirmBtn.disabled = true;
        confirmBtn.textContent = 'Đang xử lý thanh toán...';
      }
      const res = await fetch(`/api/monthly-passes/${pass.id}/renew`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ addMonths, voucherCode: renewVoucher?.code || null })
      });
      const data = await res.json();
      if (!res.ok) {
        if (confirmBtn) {
          confirmBtn.disabled = false;
          confirmBtn.textContent = 'Xác nhận thanh toán & Gia hạn';
        }
        toast(data.message || 'Không thể gia hạn gói vé tháng.');
        return;
      }
      toast(`Thanh toán thành công ${vnd(finalAmt)}! ${data.message || 'Đã gia hạn gói vé tháng.'}`);
      await syncFromServer();
      if (data.pass) showMonthlyPassQrModal(data.pass);
      else $('info-dialog')?.close();
    });
  }

  function renderActiveMonthlyPasses() {
    const listEl = $('mp-active-list');
    if (!listEl) return;

    const user = getLoggedInCustomer();
    if (!user) {
      listEl.innerHTML = `
        <div class="mp-pass-item">
          <div class="mp-pass-details">
            <strong>Bạn chưa đăng nhập tài khoản Khách hàng</strong>
            <p class="sp-hint">Để bảo mật thông tin phương tiện và vé QR cá nhân, vui lòng đăng nhập để xem hoặc gia hạn gói vé tháng cố định chỗ của riêng bạn.</p>
          </div>
          <a href="/Account/Login" class="btn btn-outline">Đăng nhập để xem vé tháng của tôi</a>
        </div>`;
      return;
    }

    const myPasses = getMyMonthlyPasses(user);
    if (!myPasses.length) {
      listEl.innerHTML = `<p class="sp-hint">Tài khoản <strong>${esc(user.cleanName)}</strong> hiện chưa có gói vé tháng cố định chỗ nào. Hãy chọn kỳ hạn và vị trí ô trống ở biểu mẫu bên trái để đăng ký.</p>`;
      return;
    }

    listEl.innerHTML = myPasses.map((m) => `
      <article class="mp-pass-item">
        <div class="mp-pass-top">
          <span class="mp-pass-code num">${esc(m.pass_code)} • Ô cố định ${esc(m.slot_code)}</span>
          <span class="mp-badge-active">Đang hiệu lực (-${m.discount_percent}%)</span>
        </div>
        <div class="mp-pass-details">
          <div>Biển số: <strong class="num">${esc(m.license_plate)}</strong> • Chủ xe: <strong>${esc(m.customer_name)}</strong></div>
          <div>Vào/ra cổng: <strong>Quét trực tiếp mã QR Vé tháng (Ticketless — Không cần thẻ từ)</strong></div>
          <div class="num">Kỳ hạn tích lũy: <strong>${m.months} tháng</strong> • Hiệu lực đến: <strong>${fmtDateOnly(m.end_date)}</strong></div>
          <div class="num">Tổng cước: <strong>${vnd(m.total_amount)}</strong></div>
        </div>
        <div class="mp-renew-bar">
          <select class="mp-renew-select num" data-renew-select="${m.id}" aria-label="Chọn số tháng gia hạn">
            <option value="1">Gia hạn +1 tháng (0%)</option>
            <option value="3" selected>Gia hạn +3 tháng (-5%)</option>
            <option value="6">Gia hạn +6 tháng (-10%)</option>
            <option value="12">Gia hạn +12 tháng (-15%)</option>
          </select>
          <button type="button" class="btn btn-emerald" data-renew-btn="${m.id}">Gia hạn</button>
          <button type="button" class="btn btn-outline" data-view-mp-qr="${m.id}">Vé QR</button>
        </div>
      </article>
    `).join('');

    listEl.querySelectorAll('[data-renew-btn]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const id = Number(btn.getAttribute('data-renew-btn'));
        const sel = listEl.querySelector(`[data-renew-select="${id}"]`);
        const addMonths = Number(sel?.value || 3);
        const found = myPasses.find((x) => x.id === id);
        if (found) openRenewMonthlyPassPaymentModal(found, addMonths);
      });
    });

    listEl.querySelectorAll('[data-view-mp-qr]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const id = Number(btn.getAttribute('data-view-mp-qr'));
        const found = myPasses.find((x) => x.id === id);
        if (found) showMonthlyPassQrModal(found);
      });
    });
  }

  // =========================================================================
  // Account Dropdown Menu & Header
  // =========================================================================
  function formatUserDisplayName(auth) {
    const rawName = (auth.fullName || auth.username || '').trim();
    const roleLabel = (auth.roleLabel || 'Khách Hàng').trim();
    if (rawName.includes('(') && rawName.includes(')')) return rawName;
    return `${rawName} (${roleLabel})`;
  }

  function openAccountMenuSection(action, auth) {
    if (action === 'my-vehicles') { openMyVehiclesModal(null); return; }
    if (action === 'my-bookings') { openCustomerBookingsListModal(); return; }
    if (action === 'my-history') { openMyHistoryModal(); return; }
    if (action === 'my-notifications') { openNotificationsModal(); return; }
    if (action === 'my-monthly-passes') {
      $('goi-ve-thang')?.scrollIntoView({ behavior: 'smooth' });
      return;
    }

    const cleanName = (auth.fullName || auth.username || '').replace(/\s*\(.*?\)\s*/g, '').trim();
    const roleLabel = auth.roleLabel || 'Khách hàng';

    openInfoDialog(
      'THÔNG TIN TÀI KHOẢN',
      'Hồ sơ cá nhân',
      `<dl class="ticket-rows">
        <dt>Họ và tên</dt><dd>${esc(cleanName)}</dd>
        <dt>Tên đăng nhập</dt><dd class="num">${esc(auth.username)}</dd>
        <dt>Vai trò hệ thống</dt><dd>${esc(roleLabel)}</dd>
        <dt>Số điện thoại</dt><dd class="num">${esc(auth.phone || '0906789012')}</dd>
      </dl>`
    );
  }

  function hydrateLoggedInUser() {
    try {
      const auth = JSON.parse(localStorage.getItem('smartpark_auth_user') || 'null');
      const guestBtn = $('nav-guest-login');
      const userWrap = $('nav-user-wrap');
      const welcomeBanner = $('welcome-banner');
      const welcomeText = $('welcome-banner-text');

      if (!auth || !auth.username) {
        if (guestBtn) { guestBtn.hidden = false; guestBtn.style.display = ''; }
        if (userWrap) userWrap.hidden = true;
        if ($('nav-notif-btn')) $('nav-notif-btn').hidden = true;
        if (welcomeBanner) welcomeBanner.hidden = true;
        return;
      }

      const displayName = formatUserDisplayName(auth);
      const roleSubtitle = auth.roleLabel || 'Khách hàng';

      if (guestBtn) { guestBtn.hidden = true; guestBtn.style.display = 'none'; }
      if (userWrap) { userWrap.hidden = false; userWrap.style.display = ''; }

      if ($('account-trigger-label')) $('account-trigger-label').textContent = displayName;
      if ($('dropdown-user-name')) $('dropdown-user-name').textContent = displayName;
      if ($('dropdown-user-role')) $('dropdown-user-role').textContent = roleSubtitle;

      const cleanName = (auth.fullName || '').replace(/\s*\(.*?\)\s*/g, '').trim();
      if (cleanName && $('mp-customer-name')) $('mp-customer-name').value = cleanName;
      if (auth.phone && $('mp-customer-phone')) $('mp-customer-phone').value = auth.phone;

      if (welcomeBanner && welcomeText) {
        const params = new URLSearchParams(window.location.search);
        if (params.get('login') === '1') {
          welcomeText.textContent = `Đăng nhập thành công! Chào mừng ${displayName}.`;
          welcomeBanner.hidden = false;
          // Xóa ?login=1 khỏi URL để khi F5 hoặc quay lại trang không lặp lại thông báo
          try { window.history.replaceState({}, document.title, window.location.pathname + window.location.hash); } catch {}
        } else {
          welcomeBanner.hidden = true;
        }
      }

      const triggerBtn = $('account-trigger-btn');
      const dropdown = $('account-dropdown');

      if (triggerBtn && dropdown) {
        triggerBtn.addEventListener('click', (e) => {
          e.stopPropagation();
          const willOpen = dropdown.hidden;
          dropdown.hidden = !willOpen;
          triggerBtn.setAttribute('aria-expanded', String(willOpen));
        });

        document.addEventListener('click', (e) => {
          if (!dropdown.hidden && !userWrap.contains(e.target)) {
            dropdown.hidden = true;
            triggerBtn.setAttribute('aria-expanded', 'false');
          }
        });
      }

      $('nav-notif-btn')?.addEventListener('click', () => openNotificationsModal());

      document.querySelectorAll('[data-menu-action]').forEach((itemBtn) => {
        itemBtn.addEventListener('click', () => {
          const action = itemBtn.getAttribute('data-menu-action');
          if (dropdown) dropdown.hidden = true;
          if (triggerBtn) triggerBtn.setAttribute('aria-expanded', 'false');
          openAccountMenuSection(action, auth);
        });
      });

      $('account-logout-btn')?.addEventListener('click', () => {
        try { localStorage.removeItem('smartpark_auth_user'); } catch {}
        window.location.href = '/';
      });
    } catch {}
  }

  document.addEventListener('DOMContentLoaded', () => {
    hydrateIcons();
    hydrateLoggedInUser();
    updateCounters();
    renderDynamicPricing();
    renderSlotMap();
    populateMonthlySlotDropdown();
    renderActiveMonthlyPasses();
    syncFromServer();

    // Filter listeners
    $('filter-search')?.addEventListener('input', (e) => {
      state.filters.search = e.target.value || '';
      renderSlotMap();
    });
    $('filter-zone')?.addEventListener('change', (e) => {
      state.filters.zone = e.target.value || 'ALL';
      updateCounters();
      renderSlotMap();
    });
    $('filter-vehicle')?.addEventListener('change', (e) => {
      state.filters.vehicle = e.target.value || 'ALL';
      renderSlotMap();
    });
    $('filter-only-available')?.addEventListener('change', (e) => {
      state.filters.onlyAvailable = Boolean(e.target.checked);
      renderSlotMap();
    });

    document.querySelectorAll('#status-filter-tabs .tab').forEach((tabBtn) => {
      tabBtn.addEventListener('click', () => {
        state.filters.status = tabBtn.getAttribute('data-status-filter') || 'ALL';
        document.querySelectorAll('#status-filter-tabs .tab').forEach((b) => b.classList.toggle('is-active', b === tabBtn));
        renderSlotMap();
      });
    });

    document.querySelectorAll('[data-zone-card]').forEach((card) => {
      const toggleZone = () => {
        const z = card.getAttribute('data-zone-card');
        state.filters.zone = state.filters.zone === z ? 'ALL' : z;
        if ($('filter-zone')) $('filter-zone').value = state.filters.zone;
        updateCounters();
        renderSlotMap();
      };
      card.addEventListener('click', toggleZone);
      card.addEventListener('keydown', (e) => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); toggleZone(); } });
    });

    $('nav-quick-book-btn')?.addEventListener('click', () => {
      const firstAvail = state.slots.find((s) => s.status === 'AVAILABLE');
      if (firstAvail) openCustomerBookingModal(firstAvail);
      else $('so-do-bai-xe')?.scrollIntoView({ behavior: 'smooth' });
    });

    document.querySelectorAll('#mp-term-tabs .seg').forEach((segBtn) => {
      segBtn.addEventListener('click', () => {
        state.selectedMonths = Number(segBtn.getAttribute('data-months')) || 1;
        document.querySelectorAll('#mp-term-tabs .seg').forEach((b) => {
          const active = b === segBtn;
          b.classList.toggle('is-active', active);
          b.setAttribute('aria-pressed', String(active));
        });
        populateMonthlySlotDropdown();
      });
    });

    $('mp-zone')?.addEventListener('change', () => {
      state.appliedVoucher = null;
      if ($('mp-voucher-status')) $('mp-voucher-status').textContent = '';
      populateMonthlySlotDropdown();
    });
    $('mp-vehicle-type')?.addEventListener('change', populateMonthlySlotDropdown);

    $('mp-apply-voucher-btn')?.addEventListener('click', async () => {
      const code = $('mp-voucher-code')?.value?.trim();
      const zoneKey = $('mp-zone')?.value || 'NT';
      const statusEl = $('mp-voucher-status');
      if (!code) {
        state.appliedVoucher = null;
        if (statusEl) statusEl.textContent = '';
        populateMonthlySlotDropdown();
        return;
      }
      const res = await fetch('/api/vouchers/validate', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ code, zoneCode: `ZONE-${zoneKey}` })
      });
      const data = await res.json();
      if (!res.ok || !data.voucher) {
        state.appliedVoucher = null;
        if (statusEl) { statusEl.style.color = '#B91C1C'; statusEl.textContent = data.message || 'Mã ưu đãi không hợp lệ.'; }
        populateMonthlySlotDropdown();
        return;
      }
      state.appliedVoucher = data.voucher;
      if (statusEl) { statusEl.style.color = '#047857'; statusEl.textContent = data.message; }
      populateMonthlySlotDropdown();
    });

    $('mp-register-form')?.addEventListener('submit', async (e) => {
      e.preventDefault();
      const slotCode = $('mp-slot-select')?.value;
      const licensePlate = $('mp-plate')?.value?.trim();
      if (!slotCode) { toast('Vui lòng chọn một vị trí ô cố định còn trống.'); return; }
      if (!licensePlate) { toast('Vui lòng nhập biển số xe đăng ký vé tháng.'); return; }

      const submitBtn = $('mp-submit-btn');
      if (submitBtn) submitBtn.disabled = true;

      const payload = {
        customerName: $('mp-customer-name')?.value,
        customerPhone: $('mp-customer-phone')?.value,
        licensePlate,
        vehicleType: $('mp-vehicle-type')?.value,
        slotCode,
        months: state.selectedMonths,
        voucherCode: state.appliedVoucher?.code || $('mp-voucher-code')?.value?.trim() || null
      };

      const res = await fetch('/api/monthly-passes', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });
      const data = await res.json();
      if (submitBtn) submitBtn.disabled = false;

      if (!res.ok) { toast(data.message || 'Không thể đăng ký vé tháng.'); return; }

      toast(data.message || 'Đăng ký vé tháng thành công!');
      if ($('mp-plate')) $('mp-plate').value = '';
      await syncFromServer();
      if (data.pass) showMonthlyPassQrModal(data.pass);
    });

    const dlg = $('info-dialog');
    document.querySelectorAll('[data-close]').forEach((btn) => btn.addEventListener('click', () => dlg?.close()));
    dlg?.addEventListener('click', (e) => { if (e.target === dlg) dlg.close(); });
  });
})();
