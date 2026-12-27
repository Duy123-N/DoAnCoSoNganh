(() => {
  "use strict";

  const state = {
    user: null,
    activePage: "khenthuong",
    activeThongKeTab: "chitiet",
    khenThuongRows: [],
    giaoVienRows: [],
    toRows: [],
    danhHieuRows: [],
    userRows: [],
  };

  function isAdmin() {
    return String(state.user?.quyen || "").trim().toLowerCase() === "admin";
  }

  function applyRolePermissions() {
    const admin = isAdmin();
    document.querySelectorAll(".admin-only").forEach((el) => {
      el.classList.toggle("hidden", !admin);
    });
    $("readOnlyBanner").classList.toggle("hidden", admin);
  }

  function updateUserHeader(user) {
    state.user = user;
    $("userBadge").textContent = `🌸 Thầy/Cô: ${user.hoTen} | ${user.quyen}`;
    $("tkTaiKhoan").value = user.taiKhoan || "";
    $("tkQuyen").value = user.quyen || "";
    $("tkHoTen").value = user.hoTen || "";
  }

  const $ = (id) => document.getElementById(id);

  function escapeHtml(value) {
    return String(value ?? "")
      .replaceAll("&", "&amp;")
      .replaceAll("<", "&lt;")
      .replaceAll(">", "&gt;")
      .replaceAll('"', "&quot;")
      .replaceAll("'", "&#39;");
  }

  function formatMoney(val) {
    const num = Number(val || 0);
    return num.toLocaleString("vi-VN") + " VNĐ";
  }

  function setSelectValueSafe(selectEl, value) {
    const str = String(value ?? "");
    if (![...selectEl.options].some((o) => o.value === str)) {
      const opt = document.createElement("option");
      opt.value = str;
      opt.textContent = str;
      selectEl.appendChild(opt);
    }
    selectEl.value = str;
  }

  function showToast(msg, type = "success") {
    const container = $("toastContainer");
    const el = document.createElement("div");
    el.className = `toast toast-${type}`;
    el.textContent = msg;
    container.appendChild(el);
    setTimeout(() => el.remove(), 3600);
  }

  async function api(url, options = {}) {
    const res = await fetch(url, {
      credentials: "same-origin",
      headers: {
        "Content-Type": "application/json",
        ...(options.headers || {}),
      },
      ...options,
    });

    if (res.status === 401 && url !== "/api/auth/login" && url !== "/api/auth/me") {
      showLoginScreen();
      throw new Error("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
    }

    let data = null;
    const contentType = res.headers.get("content-type") || "";
    if (contentType.includes("application/json")) {
      data = await res.json();
    }

    if (!res.ok) {
      throw new Error(data?.message || `Lỗi máy chủ (${res.status})`);
    }
    return data;
  }

  // ================== ĐỒNG HỒ & KIỂM TRA CSDL ==================
  function startClock() {
    const update = () => {
      const now = new Date();
      $("clockBadge").textContent = now.toLocaleString("vi-VN");
    };
    update();
    setInterval(update, 1000);
  }

  async function checkDbHealth() {
    const loginBadge = $("loginDbBadge");
    const appBadge = $("dbStatusBadge");
    try {
      const health = await api("/api/health");
      if (health.ok) {
        loginBadge.className = "db-badge db-ok";
        loginBadge.textContent = `🟢 ${health.message} (${health.database})`;
        appBadge.textContent = `🟢 CSDL: ${health.database}`;
      } else {
        loginBadge.className = "db-badge db-error";
        loginBadge.textContent = `🔴 ${health.message}`;
        appBadge.textContent = "🔴 Lỗi kết nối CSDL";
      }
    } catch (err) {
      loginBadge.className = "db-badge db-error";
      loginBadge.textContent = `🔴 Không thể kiểm tra CSDL: ${err.message}`;
    }
  }

  // ================== ĐĂNG NHẬP / ĐĂNG XUẤT ==================
  function showLoginScreen() {
    state.user = null;
    $("appShell").classList.add("hidden");
    $("loginView").classList.remove("hidden");
    checkDbHealth();
  }

  async function showAppShell(user) {
    updateUserHeader(user);
    applyRolePermissions();
    state.activePage = "khenthuong";
    document.querySelectorAll(".nav-btn").forEach((b) => {
      b.classList.toggle("active", b.dataset.page === "khenthuong");
    });
    document.querySelectorAll(".page-panel").forEach((p) => {
      p.classList.toggle("active", p.id === "page-khenthuong");
    });
    $("loginView").classList.add("hidden");
    $("appShell").classList.remove("hidden");
    await checkDbHealth();
    await loadAllInitialData();
  }

  async function initSession() {
    try {
      const user = await api("/api/auth/me");
      await showAppShell(user);
    } catch {
      showLoginScreen();
    }
  }

  function bindAuthEvents() {
    $("togglePasswordBtn").addEventListener("click", () => {
      const input = $("loginMatKhau");
      input.type = input.type === "password" ? "text" : "password";
    });

    document.querySelectorAll(".chip-btn").forEach((btn) => {
      btn.addEventListener("click", () => {
        $("loginTaiKhoan").value = btn.dataset.user;
        $("loginMatKhau").value = btn.dataset.pass;
      });
    });

    $("loginForm").addEventListener("submit", async (e) => {
      e.preventDefault();
      const errBox = $("loginError");
      errBox.classList.add("hidden");
      try {
        const user = await api("/api/auth/login", {
          method: "POST",
          body: JSON.stringify({
            taiKhoan: $("loginTaiKhoan").value.trim(),
            matKhau: $("loginMatKhau").value.trim(),
          }),
        });
        showToast(`Đăng nhập thành công! Xin chào ${user.hoTen}`);
        await showAppShell(user);
      } catch (err) {
        errBox.textContent = err.message;
        errBox.classList.remove("hidden");
      }
    });

    $("logoutBtn").addEventListener("click", async () => {
      if (!confirm("Bạn có muốn đăng xuất khỏi hệ thống không?")) return;
      try {
        await api("/api/auth/logout", { method: "POST" });
      } finally {
        showLoginScreen();
      }
    });
  }

  async function openTeacherAchievementPage(maGV, namHoc = "") {
    if (!maGV) return;
    state.activePage = "thongke";
    document.querySelectorAll(".nav-btn").forEach((b) => b.classList.toggle("active", b.dataset.page === "thongke"));
    document.querySelectorAll(".page-panel").forEach((p) => p.classList.toggle("active", p.id === "page-thongke"));

    await loadComboOptions();
    if ($("tkNamHoc")) $("tkNamHoc").value = namHoc || "";
    if ($("tkMaTo")) $("tkMaTo").value = "";
    if ($("tkThang")) $("tkThang").value = "0";
    await loadThongKe();

    state.activeThongKeTab = "canhan";
    document.querySelectorAll(".subtab-btn").forEach((b) => b.classList.toggle("active", b.dataset.subtab === "canhan"));
    document.querySelectorAll(".subtab-panel").forEach((p) => p.classList.toggle("active", p.id === "subtab-canhan"));

    if (window.extModules) {
      await window.extModules.syncThongKeSubtab("canhan");
      if ($("cnMaGV")) {
        setSelectValueSafe($("cnMaGV"), maGV);
        await window.extModules.loadThanhTichCaNhan();
      }
    }
    window.scrollTo({ top: 0, behavior: "smooth" });
  }

  // ================== ĐIỀU HƯỚNG TAB ==================
  function bindNavigation() {
    document.querySelectorAll(".nav-btn").forEach((btn) => {
      btn.addEventListener("click", async () => {
        const page = btn.dataset.page;
        state.activePage = page;
        document.querySelectorAll(".nav-btn").forEach((b) => b.classList.remove("active"));
        btn.classList.add("active");
        document.querySelectorAll(".page-panel").forEach((p) => p.classList.remove("active"));
        $(`page-${page}`).classList.add("active");

        if (page === "khenthuong") await Promise.all([loadComboOptions(), loadKhenThuong()]);
        if (page === "giaovien") await Promise.all([loadComboOptions(), loadGiaoVien()]);
        if (page === "dangky") { await loadComboOptions(); if (window.extModules) await window.extModules.loadDangKy(); }
        if (page === "tieuchi") { if (window.extModules) await window.extModules.loadTieuChi(); }
        if (page === "minhchung") { await loadComboOptions(); if (window.extModules) await window.extModules.loadMinhChung(); }
        if (page === "huongdan") { await loadComboOptions(); if (window.extModules) await window.extModules.loadHuongDan(); }
        if (page === "phieudanhgia") { await loadComboOptions(); if (window.pdgModule) await window.pdgModule.openPage(); }
        if (page === "tochuyenmon") await loadToChuyenMon();
        if (page === "danhhieu") await loadDanhHieu();
        if (page === "thongke") {
          await loadComboOptions();
          await loadThongKe();
          if (window.extModules) await window.extModules.syncThongKeSubtab(state.activeThongKeTab);
        }
        if (page === "taikhoan") await loadTaiKhoanPage();
      });
    });
  }

  async function loadAllInitialData() {
    await loadComboOptions();
    await loadKhenThuong();
    await checkKhenThuongEligibility();
  }

  async function loadComboOptions() {
    const [gvRes, toRes, dhRes] = await Promise.all([
      api("/api/giaovien"),
      api("/api/tochuyenmon"),
      api("/api/danhhieu"),
    ]);

    state.giaoVienRows = gvRes.items;
    state.toRows = toRes.items;
    state.danhHieuRows = dhRes.items;

    // ComboBox Giáo viên trong Khen thưởng: chỉ hiển thị GV đã đăng ký thi đua theo năm học đang chọn
    await loadRegisteredTeachersForKt();

    // ComboBox Danh hiệu trong Khen thưởng
    const ktDhSel = $("ktMaDanhHieu");
    const prevKtDh = ktDhSel.value;
    ktDhSel.innerHTML = dhRes.items
      .map((d) => `<option value="${escapeHtml(d.maDanhHieu)}">${escapeHtml(d.tenDanhHieu)}</option>`)
      .join("");
    if (prevKtDh && dhRes.items.some((d) => d.maDanhHieu === prevKtDh)) ktDhSel.value = prevKtDh;

    // ComboBox Tổ chuyên môn trong Giáo viên, Quick Add GV và Bộ lọc
    const toOptions = toRes.items
      .map((t) => `<option value="${escapeHtml(t.maTo)}">${escapeHtml(t.tenTo)}</option>`)
      .join("");

    $("gvMaTo").innerHTML = `<option value="">-- Chưa xếp tổ --</option>` + toOptions;
    $("qgvMaTo").innerHTML = toOptions;

    const prevFilterTo = $("gvFilterTo").value;
    $("gvFilterTo").innerHTML = `<option value="">-- Tất cả các tổ --</option>` + toOptions;
    if (prevFilterTo) $("gvFilterTo").value = prevFilterTo;

    const tkToSel = $("tkMaTo");
    if (tkToSel) {
      const prevTkTo = tkToSel.value;
      tkToSel.innerHTML = `<option value="">-- Tất cả các tổ --</option>` + toOptions;
      if (prevTkTo) tkToSel.value = prevTkTo;
    }
  }

  async function loadRegisteredTeachersForKt() {
    const ktGvSel = $("ktMaGV");
    const namHoc = $("ktNamHoc").value;
    const prev = ktGvSel.value;
    try {
      const dkRes = await api(`/api/dangky?namHoc=${encodeURIComponent(namHoc)}`);
      state.ktRegisteredRows = dkRes.items || [];
      const seen = new Set();
      const uniqueTeachers = [];
      state.ktRegisteredRows.forEach((item) => {
        if (!seen.has(item.maGV)) {
          seen.add(item.maGV);
          uniqueTeachers.push(item);
        }
      });

      if (!uniqueTeachers.length) {
        ktGvSel.innerHTML = `<option value="">-- Chưa có giáo viên đăng ký năm học ${escapeHtml(namHoc)} --</option>`;
        $("ktMaDanhHieu").innerHTML = `<option value="">-- Chưa có danh hiệu đăng ký --</option>`;
        const box = $("ktLadderStatus");
        if (box) {
          box.className = "db-badge db-error";
          box.textContent = `⛔ Năm học ${namHoc} chưa có giáo viên nào đăng ký thi đua. Vui lòng vào mục [Đăng Ký Thi Đua] để đăng ký trước!`;
        }
        return;
      }

      ktGvSel.innerHTML = uniqueTeachers
        .map((g) => `<option value="${escapeHtml(g.maGV)}">${escapeHtml(g.maGV)} - ${escapeHtml(g.hoTenGV)} (${escapeHtml(g.tenTo)})</option>`)
        .join("");
      if (prev && uniqueTeachers.some((g) => g.maGV === prev)) ktGvSel.value = prev;
      filterKtDanhHieuBySelectedTeacher(true);
      await checkKhenThuongEligibility();
    } catch {
      // ignore transient error
    }
  }

  function filterKtDanhHieuBySelectedTeacher(autoSnapHocKy = false) {
    const ktDhSel = $("ktMaDanhHieu");
    const ktHocKySel = $("ktHocKy");
    const maGV = $("ktMaGV").value;
    const prev = ktDhSel.value;
    const teacherRegs = (state.ktRegisteredRows || []).filter((r) => r.maGV === maGV);
    if (!teacherRegs.length) {
      ktDhSel.innerHTML = `<option value="">-- Chưa có danh hiệu đăng ký --</option>`;
      return;
    }

    if (autoSnapHocKy && !teacherRegs.some((r) => r.hocKy === ktHocKySel.value)) {
      ktHocKySel.value = teacherRegs[0].hocKy;
    }

    const hocKy = ktHocKySel.value;
    const regs = teacherRegs.filter((r) => r.hocKy === hocKy);
    if (!regs.length) {
      const registeredTerms = [...new Set(teacherRegs.map((r) => r.hocKy))].join(", ");
      ktDhSel.innerHTML = `<option value="">-- Chưa đăng ký kỳ ${escapeHtml(hocKy)} --</option>`;
      const box = $("ktLadderStatus");
      if (box) {
        box.className = "db-badge db-error";
        box.textContent = `⛔ [Lệch kỳ xét] Giáo viên [${maGV}] chưa đăng ký thi đua cho kỳ [${hocKy}] (chỉ đăng ký: ${registeredTerms}). Vui lòng chọn đúng kỳ xét!`;
      }
      return;
    }

    const allowAll = regs.some((r) => !r.maDanhHieu);
    const allowedCodes = new Set(regs.map((r) => r.maDanhHieu).filter(Boolean));
    const optionsList = allowAll
      ? state.danhHieuRows
      : state.danhHieuRows.filter((d) => allowedCodes.has(d.maDanhHieu));

    if (!optionsList.length) {
      ktDhSel.innerHTML = `<option value="">-- Chưa đăng ký kỳ ${escapeHtml(hocKy)} --</option>`;
      return;
    }
    ktDhSel.innerHTML = optionsList
      .map((d) => `<option value="${escapeHtml(d.maDanhHieu)}">${escapeHtml(d.tenDanhHieu)}</option>`)
      .join("");
    if (prev && optionsList.some((d) => d.maDanhHieu === prev)) ktDhSel.value = prev;
  }

  // ================== 1. BẢNG VÀNG KHEN THƯỞNG ==================
  async function loadKhenThuong() {
    const keyword = $("ktSearchInput").value.trim();
    const namHoc = $("ktFilterNamHoc").value;
    const params = new URLSearchParams({ keyword, namHoc });
    const data = await api(`/api/khenthuong?${params.toString()}`);
    state.khenThuongRows = data.items;

    const tbody = $("ktTableBody");
    if (!data.items.length) {
      tbody.innerHTML = `<tr><td colspan="9" class="empty-cell">Chưa có hồ sơ khen thưởng phù hợp.</td></tr>`;
    } else {
      tbody.innerHTML = data.items
        .map(
          (r, idx) => `
          <tr data-id="${r.maKT}">
            <td>${idx + 1}</td>
            <td>${r.maKT}</td>
            <td><strong>${escapeHtml(r.hoTenGV)}</strong></td>
            <td>${escapeHtml(r.tenTo)}</td>
            <td>${escapeHtml(r.tenDanhHieu)}</td>
            <td>${escapeHtml(r.namHoc)}</td>
            <td>${escapeHtml(r.hocKy)}</td>
            <td>${formatMoney(r.tienThuong)}</td>
            <td>${escapeHtml(r.thanhTich)}</td>
          </tr>`
        )
        .join("");

      tbody.querySelectorAll("tr").forEach((tr) => {
        tr.addEventListener("click", () => {
          tbody.querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
          tr.classList.add("selected-row");
          const item = state.khenThuongRows.find((x) => x.maKT === Number(tr.dataset.id));
          if (!item) return;
          $("ktMaKT").value = item.maKT;
          setSelectValueSafe($("ktMaGV"), item.maGV);
          setSelectValueSafe($("ktNamHoc"), item.namHoc);
          setSelectValueSafe($("ktHocKy"), item.hocKy);
          setSelectValueSafe($("ktMaDanhHieu"), item.maDanhHieu);
          setSelectValueSafe($("ktHinhThuc"), item.hinhThucKhen || "Khen thưởng");
          $("ktSoQD").value = item.soQuyetDinh || "";
          $("ktNgayQD").value = item.ngayQuyetDinh || "";
          $("ktTienThuong").value = item.tienThuong ?? 0;
          $("ktThanhTich").value = item.thanhTich || "";
          checkKhenThuongEligibility();
        });
      });
    }

    $("ktQuickStats").textContent =
      `🌸 ${data.totalCount} Bông hoa thi đua | 💰 Tổng thưởng: ${Number(data.totalTienThuong || 0).toLocaleString("vi-VN")} đ 🌻`;
  }

  function resetKhenThuongForm() {
    $("ktMaKT").value = "";
    if ($("ktMaGV").options.length > 0) $("ktMaGV").selectedIndex = 0;
    $("ktNamHoc").value = "2024-2025";
    $("ktHocKy").value = "Cả năm";
    if ($("ktMaDanhHieu").options.length > 0) $("ktMaDanhHieu").selectedIndex = 0;
    $("ktHinhThuc").value = "Khen thưởng";
    $("ktSoQD").value = "";
    $("ktNgayQD").value = "";
    $("ktTienThuong").value = 0;
    $("ktThanhTich").value = "";
    $("ktTableBody").querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
    filterKtDanhHieuBySelectedTeacher(false);
    checkKhenThuongEligibility();
  }

  async function checkKhenThuongEligibility() {
    const box = $("ktLadderStatus");
    if (!box || !state.user) return;
    const maGV = $("ktMaGV").value;
    const maDanhHieu = $("ktMaDanhHieu").value;
    const namHoc = $("ktNamHoc").value;
    const hocKy = $("ktHocKy").value;
    if (!maGV || !namHoc) return;
    if (!maDanhHieu) {
      const teacherRegs = (state.ktRegisteredRows || []).filter((r) => r.maGV === maGV);
      if (teacherRegs.length && !teacherRegs.some((r) => r.hocKy === hocKy)) {
        const registeredTerms = [...new Set(teacherRegs.map((r) => r.hocKy))].join(", ");
        box.className = "db-badge db-error";
        box.textContent = `⛔ [Lệch kỳ xét] Giáo viên [${maGV}] chưa đăng ký thi đua cho kỳ [${hocKy}] (chỉ đăng ký: ${registeredTerms}). Vui lòng chọn đúng kỳ xét!`;
      } else {
        box.className = "db-badge db-error";
        box.textContent = `⛔ Giáo viên [${maGV}] chưa có danh hiệu đăng ký phù hợp trong năm học ${namHoc} (${hocKy}).`;
      }
      return;
    }
    const maKT = $("ktMaKT").value.trim();
    const params = new URLSearchParams({ maGV, maDanhHieu, namHoc, hocKy });
    if (maKT) params.set("excludeMaKT", maKT);
    try {
      const res = await api(`/api/khenthuong/kiemtra-dieukien?${params.toString()}`);
      box.className = `db-badge ${res.eligible ? "db-ok" : "db-error"}`;
      box.textContent = `${res.eligible ? "✅" : "⛔"} ${res.bac ? `[${res.bac}] ` : ""}${res.message}`;
    } catch {
      // ignore transient errors
    }
  }

  function getKhenThuongPayload() {
    return {
      maGV: $("ktMaGV").value,
      namHoc: $("ktNamHoc").value,
      hocKy: $("ktHocKy").value,
      maDanhHieu: $("ktMaDanhHieu").value,
      hinhThucKhen: $("ktHinhThuc").value,
      soQuyetDinh: $("ktSoQD").value.trim(),
      ngayQuyetDinh: $("ktNgayQD").value,
      tienThuong: Number($("ktTienThuong").value || 0),
      thanhTich: $("ktThanhTich").value.trim(),
    };
  }

  function bindKhenThuongEvents() {
    $("ktAddBtn").addEventListener("click", async () => {
      try {
        const payload = getKhenThuongPayload();
        const res = await api("/api/khenthuong", {
          method: "POST",
          body: JSON.stringify(payload),
        });
        showToast(res.message);
        if ($("ktFilterNamHoc").value && $("ktFilterNamHoc").value !== payload.namHoc) {
          $("ktFilterNamHoc").value = payload.namHoc;
        }
        resetKhenThuongForm();
        await loadKhenThuong();
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("ktEditBtn").addEventListener("click", async () => {
      const maKT = $("ktMaKT").value.trim();
      if (!maKT) {
        showToast("Vui lòng chọn hồ sơ khen thưởng từ bảng cần sửa!", "warn");
        return;
      }
      try {
        const res = await api(`/api/khenthuong/${maKT}`, {
          method: "PUT",
          body: JSON.stringify(getKhenThuongPayload()),
        });
        showToast(res.message);
        resetKhenThuongForm();
        await loadKhenThuong();
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("ktDeleteBtn").addEventListener("click", async () => {
      const maKT = $("ktMaKT").value.trim();
      if (!maKT) {
        showToast("Vui lòng chọn hồ sơ khen thưởng từ bảng cần xóa!", "warn");
        return;
      }
      if (!confirm(`Bạn có chắc muốn xóa hồ sơ khen thưởng [Mã #${maKT}] không?`)) return;
      try {
        const res = await api(`/api/khenthuong/${maKT}`, { method: "DELETE" });
        showToast(res.message);
        resetKhenThuongForm();
        await loadKhenThuong();
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("ktResetBtn").addEventListener("click", resetKhenThuongForm);
    $("ktSearchBtn").addEventListener("click", loadKhenThuong);
    $("ktFilterNamHoc").addEventListener("change", loadKhenThuong);
    $("ktMaGV").addEventListener("change", () => {
      filterKtDanhHieuBySelectedTeacher(true);
      checkKhenThuongEligibility();
    });
    $("ktHocKy").addEventListener("change", () => {
      filterKtDanhHieuBySelectedTeacher(false);
      checkKhenThuongEligibility();
    });
    $("ktMaDanhHieu").addEventListener("change", checkKhenThuongEligibility);
    $("ktNamHoc").addEventListener("change", async () => {
      await loadRegisteredTeachersForKt();
      await checkKhenThuongEligibility();
    });
    $("ktSearchInput").addEventListener("keydown", (e) => {
      if (e.key === "Enter") {
        e.preventDefault();
        loadKhenThuong();
      }
    });
    $("ktShowAllBtn").addEventListener("click", () => {
      $("ktFilterNamHoc").value = "";
      $("ktSearchInput").value = "";
      loadKhenThuong();
    });

    // Modal thêm nhanh giáo viên
    $("openQuickGvBtn").addEventListener("click", () => {
      $("quickGvForm").reset();
      $("quickGvModal").classList.remove("hidden");
    });
    $("closeQuickGvBtn").addEventListener("click", () => {
      $("quickGvModal").classList.add("hidden");
    });
    $("quickGvForm").addEventListener("submit", async (e) => {
      e.preventDefault();
      const maGV = $("qgvMaGV").value.trim();
      try {
        const res = await api("/api/giaovien", {
          method: "POST",
          body: JSON.stringify({
            maGV,
            hoTen: $("qgvHoTen").value.trim(),
            gioiTinh: $("qgvGioiTinh").value,
            ngaySinh: $("qgvNgaySinh").value,
            soDienThoai: "",
            email: "",
            maTo: $("qgvMaTo").value,
            chucVu: $("qgvChucVu").value,
          }),
        });
        showToast(res.message);
        $("quickGvModal").classList.add("hidden");
        await loadComboOptions();
        $("ktMaGV").value = maGV;
      } catch (err) {
        showToast(err.message, "error");
      }
    });
  }

  // ================== 2. HỒ SƠ GIÁO VIÊN ==================
  async function loadGiaoVien() {
    const keyword = $("gvSearchInput").value.trim();
    const maTo = $("gvFilterTo").value;
    const params = new URLSearchParams({ keyword, maTo });
    const data = await api(`/api/giaovien?${params.toString()}`);
    state.giaoVienRows = data.items;

    const tbody = $("gvTableBody");
    if (!data.items.length) {
      tbody.innerHTML = `<tr><td colspan="11" class="empty-cell">Không tìm thấy giáo viên nào.</td></tr>`;
    } else {
      tbody.innerHTML = data.items
        .map(
          (g, idx) => `
          <tr data-id="${escapeHtml(g.maGV)}">
            <td>${idx + 1}</td>
            <td><strong>${escapeHtml(g.maGV)}</strong></td>
            <td>${escapeHtml(g.hoTen)}</td>
            <td>${escapeHtml(g.gioiTinh)}</td>
            <td>${escapeHtml(g.ngaySinhDisplay)}</td>
            <td><span class="badge ${!g.du22Tuoi || g.daNghiHuu ? "badge-danger" : "badge-ok"}" title="${escapeHtml(g.tuoiChiTiet || (g.tuoi + " tuổi"))}${!g.du22Tuoi ? " — Chưa đủ 22 tuổi" : g.daNghiHuu ? " — Đã đến/vượt tuổi nghỉ hưu" : " — Trong độ tuổi công tác"}">${g.tuoi} tuổi</span></td>
            <td>${escapeHtml(g.soDienThoai)}</td>
            <td>${escapeHtml(g.email)}</td>
            <td>${escapeHtml(g.tenTo)}</td>
            <td>${escapeHtml(g.chucVu)}</td>
            <td>${g.namCongTac ? `${g.namCongTac}${g.soNamCongTac !== null ? ` <span class="field-hint">(${g.soNamCongTac} năm)</span>` : ""}` : `<span class="field-hint">—</span>`}</td>
          </tr>`
        )
        .join("");

      tbody.querySelectorAll("tr").forEach((tr) => {
        tr.addEventListener("click", () => {
          tbody.querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
          tr.classList.add("selected-row");
          const item = state.giaoVienRows.find((x) => x.maGV === tr.dataset.id);
          if (!item) return;
          $("gvMaGV").value = item.maGV;
          $("gvMaGV").readOnly = true;
          $("gvHoTen").value = item.hoTen;
          $("gvGioiTinh").value = item.gioiTinh;
          $("gvNgaySinh").value = item.ngaySinh;
          $("gvSDT").value = item.soDienThoai;
          $("gvEmail").value = item.email;
          setSelectValueSafe($("gvMaTo"), item.maTo);
          setSelectValueSafe($("gvChucVu"), item.chucVu);
          if ($("gvNamCongTac")) $("gvNamCongTac").value = item.namCongTac ?? "";
          loadGiaoVienDetailPanel(item.maGV);
        });
      });
    }

    $("gvQuickStats").textContent = `🌸 👩‍🏫 Tổng số: ${data.totalCount} Thầy Cô mẫu mực trong vườn trường 🌿`;
  }

  async function loadGiaoVienDetailPanel(maGV) {
    const panel = $("gvDetailPanel");
    const body = $("gvDetailBody");
    const title = $("gvDetailTitle");
    if (!panel || !body || !maGV) return;

    state.selectedGiaoVienDetail = maGV;
    panel.classList.remove("hidden");
    body.innerHTML = `<div class="field-hint">⏳ Đang tải thang điểm và thành tích của giáo viên...</div>`;

    try {
      const data = await api(`/api/thanhtichcanhan/${encodeURIComponent(maGV)}`);
      const g = data.giaoVien;
      const th = data.tongHop;
      title.textContent = `📊 Thang Điểm & Thành Tích: ${g.hoTen} (${g.maGV})`;

      body.innerHTML = `
        <div class="profile-meta-grid" style="margin-bottom:10px;">
          <div><strong>Tổ chuyên môn:</strong> ${escapeHtml(g.tenTo)}</div>
          <div><strong>Chức vụ:</strong> ${escapeHtml(g.chucVu)}</div>
          <div><strong>Ngày sinh / Tuổi:</strong> ${escapeHtml(g.ngaySinh)} (${g.tuoi} tuổi)</div>
          <div><strong>Năm công tác:</strong> ${g.namCongTac ? `${g.namCongTac}${g.soNamCongTac !== null ? ` (${g.soNamCongTac} năm)` : ""}` : "Chưa cập nhật"}</div>
          <div><strong>Liên hệ:</strong> ${escapeHtml(g.soDienThoai || "—")} ${g.email ? `| ${escapeHtml(g.email)}` : ""}</div>
        </div>
        <div class="personal-summary-grid" style="margin-bottom:12px;">
          <div class="kpi-card kpi-amber"><div class="kpi-label">🏆 Điểm Khen Thưởng (${th.soKhenThuong} lượt)</div><div class="kpi-val">${th.diemKhenThuong}đ</div><div class="field-hint">${formatMoney(th.tongTienThuong)}</div></div>
          <div class="kpi-card kpi-emerald"><div class="kpi-label">📎 Điểm Minh Chứng (${th.soMinhChung} hồ sơ)</div><div class="kpi-val">${th.diemMinhChung}đ</div></div>
          <div class="kpi-card kpi-sky"><div class="kpi-label">👦 Điểm HD Học Sinh (${th.soHuongDanHS} giải)</div><div class="kpi-val">${th.diemHuongDanHS}đ</div></div>
          <div class="kpi-card kpi-rose"><div class="kpi-label">⭐ Tổng Điểm / Đề Xuất</div><div class="kpi-val">${th.tongDiem}đ</div><div class="field-hint">${escapeHtml(th.deXuatXepLoai)}</div></div>
        </div>
        <div class="personal-section-title">🏆 Danh Hiệu &amp; Giấy Khen Thưởng</div>
        <table>
          <thead><tr><th>Danh Hiệu / Giấy Khen</th><th>Cấp</th><th>Năm Học</th><th>Kỳ</th><th>Số QĐ</th><th>Ngày QĐ</th><th>Tiền Thưởng</th><th>Thành Tích</th></tr></thead>
          <tbody>${data.khenThuong.length ? data.khenThuong.map(k => `<tr><td>${escapeHtml(k.tenDanhHieu)}</td><td>${escapeHtml(k.capKhenThuong)}</td><td>${escapeHtml(k.namHoc)}</td><td>${escapeHtml(k.hocKy)}</td><td>${escapeHtml(k.soQuyetDinh)}</td><td>${escapeHtml(k.ngayQuyetDinh)}</td><td>${formatMoney(k.tienThuong)}</td><td>${escapeHtml(k.thanhTich)}</td></tr>`).join("") : `<tr><td colspan="8" class="empty-cell">Chưa có giấy khen thưởng.</td></tr>`}</tbody>
        </table>
        <div class="personal-section-title" style="margin-top:10px;">📎 Minh Chứng &amp; Chứng Nhận Scan</div>
        <table>
          <thead><tr><th>Tên Minh Chứng</th><th>Tiêu Chí</th><th>Năm Học</th><th>Ngày Cấp</th><th>Điểm</th><th>Trạng Thái</th><th>File Scan</th></tr></thead>
          <tbody>${data.minhChung.length ? data.minhChung.map(m => `<tr><td>${escapeHtml(m.tenMinhChung)}</td><td>${escapeHtml(m.tenTieuChi)}</td><td>${escapeHtml(m.namHoc)}</td><td>${escapeHtml(m.ngayCap)}</td><td>${m.diemQuyDoi}đ</td><td>${escapeHtml(m.trangThaiDuyet)}</td><td>${m.fileUrl ? `<a class="file-link" href="${m.fileUrl}" target="_blank" rel="noopener">📎 ${escapeHtml(m.tenFile || "Xem file")}</a>` : "—"}</td></tr>`).join("") : `<tr><td colspan="7" class="empty-cell">Chưa có minh chứng.</td></tr>`}</tbody>
        </table>
        <div class="personal-section-title" style="margin-top:10px;">👦 Hướng Dẫn Học Sinh Giải Phong Trào</div>
        <table>
          <thead><tr><th>Năm Học</th><th>Tên Giải</th><th>Cấp</th><th>Học Sinh</th><th>Lớp</th><th>Thành Tích</th><th>Điểm</th></tr></thead>
          <tbody>${data.huongDanHS.length ? data.huongDanHS.map(h => `<tr><td>${escapeHtml(h.namHoc)}</td><td>${escapeHtml(h.tenGiaiPhongTrao)}</td><td>${escapeHtml(h.capToChuc)}</td><td>${escapeHtml(h.tenHocSinh)}</td><td>${escapeHtml(h.lop)}</td><td>${escapeHtml(h.thanhTichDatDuoc)}</td><td>${h.diemQuyDoi}đ</td></tr>`).join("") : `<tr><td colspan="7" class="empty-cell">Chưa có thành tích hướng dẫn HS.</td></tr>`}</tbody>
        </table>
      `;
    } catch (err) {
      body.innerHTML = `<div class="form-error">Không tải được thành tích: ${escapeHtml(err.message)}</div>`;
    }
  }

  function resetGiaoVienForm() {
    $("gvMaGV").readOnly = false;
    $("gvMaGV").value = "";
    $("gvHoTen").value = "";
    $("gvGioiTinh").value = "Nữ";
    $("gvNgaySinh").value = "";
    $("gvSDT").value = "";
    $("gvEmail").value = "";
    $("gvMaTo").selectedIndex = 0;
    $("gvChucVu").selectedIndex = 0;
    if ($("gvNamCongTac")) $("gvNamCongTac").value = "";
    $("gvTableBody").querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
  }

  function getGiaoVienPayload() {
    const nctRaw = $("gvNamCongTac") ? $("gvNamCongTac").value.trim() : "";
    return {
      maGV: $("gvMaGV").value.trim(),
      hoTen: $("gvHoTen").value.trim(),
      gioiTinh: $("gvGioiTinh").value,
      ngaySinh: $("gvNgaySinh").value,
      soDienThoai: $("gvSDT").value.trim(),
      email: $("gvEmail").value.trim(),
      maTo: $("gvMaTo").value,
      chucVu: $("gvChucVu").value,
      namCongTac: nctRaw ? Number(nctRaw) : null,
    };
  }

  function bindGiaoVienEvents() {
    $("gvAddBtn").addEventListener("click", async () => {
      try {
        const res = await api("/api/giaovien", {
          method: "POST",
          body: JSON.stringify(getGiaoVienPayload()),
        });
        showToast(res.message);
        resetGiaoVienForm();
        await Promise.all([loadComboOptions(), loadGiaoVien()]);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("gvEditBtn").addEventListener("click", async () => {
      const maGV = $("gvMaGV").value.trim();
      if (!maGV || !$("gvMaGV").readOnly) {
        showToast("Vui lòng chọn giáo viên cần sửa từ bảng!", "warn");
        return;
      }
      try {
        const res = await api(`/api/giaovien/${encodeURIComponent(maGV)}`, {
          method: "PUT",
          body: JSON.stringify(getGiaoVienPayload()),
        });
        showToast(res.message);
        resetGiaoVienForm();
        await Promise.all([loadComboOptions(), loadGiaoVien()]);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("gvDeleteBtn").addEventListener("click", async () => {
      const maGV = $("gvMaGV").value.trim();
      if (!maGV || !$("gvMaGV").readOnly) {
        showToast("Vui lòng chọn giáo viên cần xóa từ bảng!", "warn");
        return;
      }
      if (!confirm(`Bạn có chắc muốn xóa giáo viên [${maGV} - ${$("gvHoTen").value}] không?\n(Lưu ý: Các dữ liệu khen thưởng liên quan cũng sẽ bị xóa)`)) {
        return;
      }
      try {
        const res = await api(`/api/giaovien/${encodeURIComponent(maGV)}`, { method: "DELETE" });
        showToast(res.message);
        resetGiaoVienForm();
        await Promise.all([loadComboOptions(), loadGiaoVien()]);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("gvResetBtn").addEventListener("click", resetGiaoVienForm);
    $("gvSearchBtn").addEventListener("click", loadGiaoVien);
    $("gvFilterTo").addEventListener("change", loadGiaoVien);
    $("gvSearchInput").addEventListener("keydown", (e) => {
      if (e.key === "Enter") {
        e.preventDefault();
        loadGiaoVien();
      }
    });
  }

  // ================== 3. TỔ CHUYÊN MÔN ==================
  async function loadToChuyenMon() {
    const keyword = $("toSearchInput").value.trim();
    const params = new URLSearchParams({ keyword });
    const data = await api(`/api/tochuyenmon?${params.toString()}`);
    state.toRows = data.items;

    const tbody = $("toTableBody");
    if (!data.items.length) {
      tbody.innerHTML = `<tr><td colspan="5" class="empty-cell">Không tìm thấy tổ chuyên môn nào.</td></tr>`;
    } else {
      tbody.innerHTML = data.items
        .map(
          (t, idx) => `
          <tr data-id="${escapeHtml(t.maTo)}">
            <td>${idx + 1}</td>
            <td><strong>${escapeHtml(t.maTo)}</strong></td>
            <td>${escapeHtml(t.tenTo)}</td>
            <td>${escapeHtml(t.ghiChu)}</td>
            <td>${t.soLuongGiaoVien}</td>
          </tr>`
        )
        .join("");

      tbody.querySelectorAll("tr").forEach((tr) => {
        tr.addEventListener("click", () => {
          tbody.querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
          tr.classList.add("selected-row");
          const item = state.toRows.find((x) => x.maTo === tr.dataset.id);
          if (!item) return;
          $("toMaTo").value = item.maTo;
          $("toMaTo").readOnly = true;
          $("toTenTo").value = item.tenTo;
          $("toGhiChu").value = item.ghiChu;
          loadToChuyenMonTeachers(item);
        });
      });
    }

    $("toQuickStats").textContent = `Tổng số tổ chuyên môn: ${data.totalCount}`;
  }

  async function loadToChuyenMonTeachers(toItem) {
    const panel = $("toTeachersPanel");
    const title = $("toTeachersTitle");
    const meta = $("toTeachersMeta");
    const tbody = $("toTeachersBody");
    if (!panel || !toItem) return;

    panel.classList.remove("hidden");
    title.textContent = `👩‍🏫 Danh Sách Giáo Viên — ${toItem.tenTo} (${toItem.maTo})`;
    meta.textContent = "⏳ Đang tải danh sách giáo viên...";
    tbody.innerHTML = "";

    try {
      const data = await api(`/api/giaovien?maTo=${encodeURIComponent(toItem.maTo)}`);
      const rows = data.items || [];
      meta.innerHTML = `🏫 <strong>Tổ:</strong> ${escapeHtml(toItem.tenTo)} &nbsp;|&nbsp; 👩‍🏫 <strong>Tổng số giáo viên:</strong> ${rows.length} GV${toItem.ghiChu ? ` &nbsp;|&nbsp; 📝 ${escapeHtml(toItem.ghiChu)}` : ""}`;
      tbody.innerHTML = rows.length
        ? rows
            .map(
              (g, idx) => `
              <tr data-gv="${escapeHtml(g.maGV)}" style="cursor:pointer;" title="Nhấn để mở trang thành tích của ${escapeHtml(g.hoTen)}">
                <td>${idx + 1}</td>
                <td><strong>${escapeHtml(g.maGV)}</strong></td>
                <td><strong>${escapeHtml(g.hoTen)}</strong></td>
                <td>${escapeHtml(g.gioiTinh)}</td>
                <td>${escapeHtml(g.ngaySinhDisplay)}</td>
                <td><span class="badge ${!g.du22Tuoi || g.daNghiHuu ? "badge-danger" : "badge-ok"}">${g.tuoi} tuổi</span></td>
                <td>${escapeHtml(g.soDienThoai)}</td>
                <td>${escapeHtml(g.email)}</td>
                <td>${escapeHtml(g.chucVu)}</td>
              </tr>`
            )
            .join("")
        : `<tr><td colspan="9" class="empty-cell">Chưa có giáo viên nào trong tổ chuyên môn này.</td></tr>`;

      tbody.querySelectorAll("tr[data-gv]").forEach((tr) => {
        tr.addEventListener("click", () => openTeacherAchievementPage(tr.dataset.gv, ""));
      });
    } catch (err) {
      meta.textContent = `Không tải được danh sách: ${err.message}`;
    }
  }

  function resetToForm() {
    $("toMaTo").readOnly = false;
    $("toMaTo").value = "";
    $("toTenTo").value = "";
    $("toGhiChu").value = "";
    $("toTableBody").querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
    if ($("toTeachersPanel")) $("toTeachersPanel").classList.add("hidden");
  }

  function bindToEvents() {
    if ($("toTeachersCloseBtn")) {
      $("toTeachersCloseBtn").addEventListener("click", () => {
        $("toTeachersPanel").classList.add("hidden");
      });
    }
    $("toAddBtn").addEventListener("click", async () => {
      try {
        const res = await api("/api/tochuyenmon", {
          method: "POST",
          body: JSON.stringify({
            maTo: $("toMaTo").value.trim(),
            tenTo: $("toTenTo").value.trim(),
            ghiChu: $("toGhiChu").value.trim(),
          }),
        });
        showToast(res.message);
        resetToForm();
        await Promise.all([loadComboOptions(), loadToChuyenMon()]);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("toEditBtn").addEventListener("click", async () => {
      const maTo = $("toMaTo").value.trim();
      if (!maTo || !$("toMaTo").readOnly) {
        showToast("Vui lòng chọn tổ chuyên môn cần sửa từ bảng!", "warn");
        return;
      }
      try {
        const res = await api(`/api/tochuyenmon/${encodeURIComponent(maTo)}`, {
          method: "PUT",
          body: JSON.stringify({
            maTo,
            tenTo: $("toTenTo").value.trim(),
            ghiChu: $("toGhiChu").value.trim(),
          }),
        });
        showToast(res.message);
        resetToForm();
        await Promise.all([loadComboOptions(), loadToChuyenMon()]);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("toDeleteBtn").addEventListener("click", async () => {
      const maTo = $("toMaTo").value.trim();
      if (!maTo || !$("toMaTo").readOnly) {
        showToast("Vui lòng chọn tổ chuyên môn cần xóa từ bảng!", "warn");
        return;
      }
      if (!confirm(`Bạn có chắc muốn xóa tổ [${maTo} - ${$("toTenTo").value}] không?`)) return;
      try {
        const res = await api(`/api/tochuyenmon/${encodeURIComponent(maTo)}`, { method: "DELETE" });
        showToast(res.message);
        resetToForm();
        await Promise.all([loadComboOptions(), loadToChuyenMon()]);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("toResetBtn").addEventListener("click", resetToForm);
    $("toSearchBtn").addEventListener("click", loadToChuyenMon);
    $("toSearchInput").addEventListener("keydown", (e) => {
      if (e.key === "Enter") {
        e.preventDefault();
        loadToChuyenMon();
      }
    });
  }

  // ================== 4. DANH HIỆU THI ĐUA ==================
  async function loadDanhHieu() {
    const keyword = $("dhSearchInput").value.trim();
    const params = new URLSearchParams({ keyword });
    const data = await api(`/api/danhhieu?${params.toString()}`);
    state.danhHieuRows = data.items;

    const tbody = $("dhTableBody");
    if (!data.items.length) {
      tbody.innerHTML = `<tr><td colspan="6" class="empty-cell">Không tìm thấy danh hiệu thi đua nào.</td></tr>`;
    } else {
      tbody.innerHTML = data.items
        .map(
          (d, idx) => `
          <tr data-id="${escapeHtml(d.maDanhHieu)}">
            <td>${idx + 1}</td>
            <td><strong>${escapeHtml(d.maDanhHieu)}</strong></td>
            <td>${escapeHtml(d.tenDanhHieu)}</td>
            <td>${escapeHtml(d.capKhenThuong)}</td>
            <td>${escapeHtml(d.tieuChuan)}</td>
            <td>${d.luotKhenThuong}</td>
          </tr>`
        )
        .join("");

      tbody.querySelectorAll("tr").forEach((tr) => {
        tr.addEventListener("click", () => {
          tbody.querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
          tr.classList.add("selected-row");
          const item = state.danhHieuRows.find((x) => x.maDanhHieu === tr.dataset.id);
          if (!item) return;
          $("dhMa").value = item.maDanhHieu;
          $("dhMa").readOnly = true;
          $("dhTen").value = item.tenDanhHieu;
          setSelectValueSafe($("dhCap"), item.capKhenThuong);
          $("dhTieuChuan").value = item.tieuChuan;
          state.selectedDanhHieu = item.maDanhHieu;
          loadDanhHieuTeachers(item.maDanhHieu);
        });
      });
    }

    $("dhQuickStats").textContent = `Tổng số danh hiệu: ${data.totalCount}`;
    if (state.selectedDanhHieu && data.items.some((x) => x.maDanhHieu === state.selectedDanhHieu) && !$("dhTeachersPanel").classList.contains("hidden")) {
      await loadDanhHieuTeachers(state.selectedDanhHieu);
    }
  }

  async function loadDanhHieuTeachers(maDanhHieu) {
    if (!maDanhHieu) return;
    const namHoc = $("dhDetailNamHoc").value;
    const params = new URLSearchParams({ namHoc });
    const data = await api(`/api/danhhieu/${encodeURIComponent(maDanhHieu)}/giaovien?${params.toString()}`);

    const dh = data.danhHieu;
    $("dhTeachersTitle").textContent = `👩‍🏫 Danh Sách & Thông Tin Giáo Viên Đạt Danh Hiệu: ${dh.tenDanhHieu} (${dh.maDanhHieu})`;
    $("dhTeachersMeta").innerHTML =
      `🏅 <strong>Cấp:</strong> ${escapeHtml(dh.capKhenThuong)} &nbsp;|&nbsp; ` +
      `👩‍🏫 <strong>Số giáo viên:</strong> ${data.uniqueTeachers} GV &nbsp;|&nbsp; ` +
      `🏆 <strong>Số lượt đạt:</strong> ${data.totalCount} lượt &nbsp;|&nbsp; ` +
      `💰 <strong>Tổng tiền thưởng:</strong> ${formatMoney(data.totalTienThuong)}`;

    const tbody = $("dhTeachersBody");
    tbody.innerHTML = data.items.length
      ? data.items
          .map(
            (r, idx) => `
            <tr data-gv="${escapeHtml(r.maGV)}" data-nh="${escapeHtml(r.namHoc)}" style="cursor:pointer;" title="Nhấn để mở trang thành tích của ${escapeHtml(r.hoTen)}">
              <td>${idx + 1}</td>
              <td><strong>${escapeHtml(r.maGV)}</strong></td>
              <td><strong>${escapeHtml(r.hoTen)}</strong></td>
              <td>${escapeHtml(r.gioiTinh)}</td>
              <td>${escapeHtml(r.ngaySinh)}</td>
              <td>${r.tuoi}</td>
              <td>${escapeHtml(r.soDienThoai)}</td>
              <td>${escapeHtml(r.email)}</td>
              <td>${escapeHtml(r.tenTo)}</td>
              <td>${escapeHtml(r.chucVu)}</td>
              <td>${escapeHtml(r.namHoc)}</td>
              <td>${escapeHtml(r.hocKy)}</td>
              <td>${escapeHtml(r.hinhThucKhen)}</td>
              <td>${escapeHtml(r.soQuyetDinh)}</td>
              <td>${escapeHtml(r.ngayQuyetDinh)}</td>
              <td>${formatMoney(r.tienThuong)}</td>
              <td>${escapeHtml(r.thanhTich)}</td>
              <td>
                <div><strong>Tổng: ${Number(r.tongDiem || 0).toFixed(2)}đ</strong> <span class="badge badge-ok">${escapeHtml(r.deXuatXepLoai || "")}</span></div>
                <div class="field-hint">KT: ${Number(r.diemKhenThuong || 0).toFixed(0)}đ | MC: ${Number(r.diemMinhChung || 0).toFixed(2)}đ | HD HS: ${Number(r.diemHuongDanHS || 0).toFixed(2)}đ</div>
                ${
                  (r.minhChung || []).length
                    ? r.minhChung
                        .map(
                          (m) =>
                            `<div class="field-hint" style="margin-top:2px;">• <strong>${escapeHtml(m.tenTieuChi)}</strong>: ${m.diemQuyDoi}đ` +
                            `${Number(m.diemToiDa || 0) > 0 ? ` (chuẩn ${m.diemChuan} / tối đa ${m.diemToiDa})` : ""}` +
                            ` — <em>${escapeHtml(m.trangThaiDuyet)}</em></div>`
                        )
                        .join("")
                    : `<div class="field-hint">• Chưa có tiêu chí minh chứng gắn kèm.</div>`
                }
              </td>
              <td>${
                (r.minhChung || []).length
                  ? r.minhChung
                      .map((m) =>
                        m.fileUrl
                          ? `<div><a class="file-link" href="${m.fileUrl}" target="_blank" rel="noopener">📎 ${escapeHtml(m.tenMinhChung)}</a> <span class="field-hint">(${m.diemQuyDoi}đ - ${escapeHtml(m.trangThaiDuyet)})</span></div>`
                          : `<div>📄 ${escapeHtml(m.tenMinhChung)} <span class="field-hint">(${m.diemQuyDoi}đ - ${escapeHtml(m.trangThaiDuyet)})</span></div>`
                      )
                      .join("")
                  : `<span class="field-hint">Chưa có minh chứng</span>`
              }</td>
            </tr>`
          )
          .join("")
      : `<tr><td colspan="19" class="empty-cell">Chưa có giáo viên nào đạt danh hiệu này${namHoc ? ` trong năm học ${escapeHtml(namHoc)}` : ""}.</td></tr>`;

    $("dhTeachersBody").querySelectorAll("tr[data-gv]").forEach((tr) => {
      tr.addEventListener("click", (e) => {
        if (e.target.closest("a")) return; // giữ nguyên click mở file scan
        openTeacherAchievementPage(tr.dataset.gv, tr.dataset.nh || "");
      });
    });

    $("dhTeachersPanel").classList.remove("hidden");
  }

  function resetDanhHieuForm() {
    $("dhMa").readOnly = false;
    $("dhMa").value = "";
    $("dhTen").value = "";
    $("dhCap").selectedIndex = 0;
    $("dhTieuChuan").value = "";
    state.selectedDanhHieu = null;
    $("dhTeachersPanel").classList.add("hidden");
    $("dhTableBody").querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
  }

  function bindDanhHieuEvents() {
    $("dhAddBtn").addEventListener("click", async () => {
      const ma = $("dhMa").value.trim();
      const exists = state.danhHieuRows.some((d) => d.maDanhHieu.toLowerCase() === ma.toLowerCase());
      if ($("dhMa").readOnly && exists) {
        $("dhMa").readOnly = false;
        $("dhMa").focus();
        $("dhMa").select();
        showToast(`Mã DH [${ma}] đã tồn tại! Đã mở khóa ô Mã DH — hãy nhập mã mới (VD: LDT) rồi bấm Thêm lại.`, "warn");
        return;
      }
      try {
        const res = await api("/api/danhhieu", {
          method: "POST",
          body: JSON.stringify({
            maDanhHieu: ma,
            tenDanhHieu: $("dhTen").value.trim(),
            capKhenThuong: $("dhCap").value,
            tieuChuan: $("dhTieuChuan").value.trim(),
          }),
        });
        showToast(res.message);
        resetDanhHieuForm();
        await Promise.all([loadComboOptions(), loadDanhHieu()]);
      } catch (err) {
        if ($("dhMa").readOnly) {
          $("dhMa").readOnly = false;
          $("dhMa").focus();
        }
        showToast(err.message, "error");
      }
    });

    $("dhEditBtn").addEventListener("click", async () => {
      const ma = $("dhMa").value.trim();
      if (!ma || !$("dhMa").readOnly) {
        showToast("Vui lòng chọn danh hiệu cần sửa từ bảng!", "warn");
        return;
      }
      try {
        const res = await api(`/api/danhhieu/${encodeURIComponent(ma)}`, {
          method: "PUT",
          body: JSON.stringify({
            maDanhHieu: ma,
            tenDanhHieu: $("dhTen").value.trim(),
            capKhenThuong: $("dhCap").value,
            tieuChuan: $("dhTieuChuan").value.trim(),
          }),
        });
        showToast(res.message);
        resetDanhHieuForm();
        await Promise.all([loadComboOptions(), loadDanhHieu()]);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("dhDeleteBtn").addEventListener("click", async () => {
      const ma = $("dhMa").value.trim();
      if (!ma || !$("dhMa").readOnly) {
        showToast("Vui lòng chọn danh hiệu cần xóa từ bảng!", "warn");
        return;
      }
      if (!confirm(`Bạn có chắc muốn xóa danh hiệu [${ma} - ${$("dhTen").value}] không?\n(Lưu ý: Các bản ghi khen thưởng liên quan cũng sẽ bị xóa)`)) {
        return;
      }
      try {
        const res = await api(`/api/danhhieu/${encodeURIComponent(ma)}`, { method: "DELETE" });
        showToast(res.message);
        resetDanhHieuForm();
        await Promise.all([loadComboOptions(), loadDanhHieu()]);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("dhResetBtn").addEventListener("click", resetDanhHieuForm);
    $("dhSearchBtn").addEventListener("click", loadDanhHieu);
    $("dhDetailNamHoc").addEventListener("change", () => {
      if (state.selectedDanhHieu) loadDanhHieuTeachers(state.selectedDanhHieu);
    });
    $("dhCloseDetailBtn").addEventListener("click", () => {
      $("dhTeachersPanel").classList.add("hidden");
    });
    $("dhSearchInput").addEventListener("keydown", (e) => {
      if (e.key === "Enter") {
        e.preventDefault();
        loadDanhHieu();
      }
    });
  }

  // ================== 5. THỐNG KÊ & BÁO CÁO ==================
  async function loadThongKe() {
    const namHoc = $("tkNamHoc").value;
    const maTo = $("tkMaTo") ? $("tkMaTo").value : "";
    const thang = $("tkThang") ? $("tkThang").value : "0";
    const params = new URLSearchParams({ namHoc, maTo, thang });
    const data = await api(`/api/thongke?${params.toString()}`);

    $("kpiTongGV").textContent = `${data.kpi.tongGV} Giáo viên`;
    $("kpiTongTo").textContent = `${data.kpi.tongTo} Tổ`;
    $("kpiTongKT").textContent = `${data.kpi.tongKhenThuong} Lượt`;
    $("kpiTongTien").textContent = `${Number(data.kpi.tongTienThuong || 0).toLocaleString("vi-VN")} đ`;

    const ctRows = data.chiTietKhenThuong || [];
    $("tkChiTietBody").innerHTML = ctRows.length
      ? ctRows
          .map(
            (r) => `
            <tr>
              <td>${r.stt}</td>
              <td><strong>${escapeHtml(r.maGV)}</strong></td>
              <td><strong>${escapeHtml(r.hoTen)}</strong></td>
              <td>${escapeHtml(r.gioiTinh)}</td>
              <td>${escapeHtml(r.ngaySinh)}</td>
              <td>${r.tuoi}</td>
              <td>${escapeHtml(r.soDienThoai)}</td>
              <td>${escapeHtml(r.email)}</td>
              <td>${escapeHtml(r.tenTo)}</td>
              <td>${escapeHtml(r.chucVu)}</td>
              <td>${escapeHtml(r.tenDanhHieu)}</td>
              <td>${escapeHtml(r.capKhenThuong)}</td>
              <td>${escapeHtml(r.namHoc)}</td>
              <td>${escapeHtml(r.hocKy)}</td>
              <td>${escapeHtml(r.soQuyetDinh)}</td>
              <td>${escapeHtml(r.ngayQuyetDinh)}</td>
              <td>${formatMoney(r.tienThuong)}</td>
              <td>${escapeHtml(r.thanhTich)}</td>
            </tr>`
          )
          .join("")
      : `<tr><td colspan="18" class="empty-cell">Chưa có dữ liệu khen thưởng chi tiết.</td></tr>`;

    const thangRows = data.theoThang || [];
    if ($("tkThangBody")) {
      $("tkThangBody").innerHTML = thangRows.length
        ? thangRows
            .map(
              (r) => `
              <tr>
                <td><strong>${escapeHtml(r.tenThang)}</strong></td>
                <td>${r.soLuotKhenThuong}</td>
                <td>${formatMoney(r.tongTienThuong)}</td>
                <td>${r.soMinhChung}</td>
                <td>${Number(r.diemMinhChung || 0).toFixed(2)}đ</td>
                <td>${r.soHuongDanHS}</td>
                <td>${Number(r.diemHuongDanHS || 0).toFixed(2)}đ</td>
                <td><strong>${Number(r.tongDiemThang || 0).toFixed(2)}đ</strong></td>
              </tr>`
            )
            .join("")
        : `<tr><td colspan="8" class="empty-cell">Chưa có dữ liệu báo cáo tháng.</td></tr>`;
    }

    $("tkDanhHieuBody").innerHTML = data.theoDanhHieu.length
      ? data.theoDanhHieu
          .map(
            (r) => `
            <tr>
              <td><strong>${escapeHtml(r.maDanhHieu)}</strong></td>
              <td>${escapeHtml(r.tenDanhHieu)}</td>
              <td>${escapeHtml(r.capKhenThuong)}</td>
              <td>${r.soLuong}</td>
              <td>${formatMoney(r.tongTien)}</td>
            </tr>`
          )
          .join("")
      : `<tr><td colspan="5" class="empty-cell">Chưa có dữ liệu.</td></tr>`;

    $("tkToBody").innerHTML = data.theoToChuyenMon.length
      ? data.theoToChuyenMon
          .map(
            (r) => `
            <tr>
              <td><strong>${escapeHtml(r.maTo)}</strong></td>
              <td>${escapeHtml(r.tenTo)}</td>
              <td>${r.tongGV}</td>
              <td>${r.soLuotKhenThuong}</td>
              <td>${formatMoney(r.tongTien)}</td>
              <td>${Number(r.diemKhenThuong || 0).toFixed(2)}đ</td>
              <td>${Number(r.diemMinhChung || 0).toFixed(2)}đ</td>
              <td>${Number(r.diemHuongDanHS || 0).toFixed(2)}đ</td>
              <td><strong>${Number(r.tongDiemTo || 0).toFixed(2)}đ</strong></td>
            </tr>`
          )
          .join("")
      : `<tr><td colspan="9" class="empty-cell">Chưa có dữ liệu.</td></tr>`;

    $("tkGiaoVienBody").innerHTML = data.topGiaoVien.length
      ? data.topGiaoVien
          .map(
            (r) => `
            <tr data-gv="${escapeHtml(r.maGV)}" style="cursor:pointer;" title="Nhấn để mở trang thành tích của ${escapeHtml(r.hoTen)}">
              <td><strong>${escapeHtml(r.maGV)}</strong></td>
              <td>${escapeHtml(r.hoTen)}</td>
              <td>${escapeHtml(r.tenTo)}</td>
              <td>${escapeHtml(r.chucVu)}</td>
              <td>${r.soDanhHieu}</td>
              <td>${formatMoney(r.tongTien)}</td>
            </tr>`
          )
          .join("")
      : `<tr><td colspan="6" class="empty-cell">Chưa có dữ liệu khen thưởng trong năm học đã chọn.</td></tr>`;

    $("tkGiaoVienBody").querySelectorAll("tr[data-gv]").forEach((tr) => {
      tr.addEventListener("click", () => openTeacherAchievementPage(tr.dataset.gv, $("tkNamHoc").value || ""));
    });
  }

  function bindThongKeEvents() {
    const refreshTk = () => {
      loadThongKe();
      if (window.extModules) window.extModules.syncThongKeSubtab(state.activeThongKeTab);
    };
    $("tkNamHoc").addEventListener("change", refreshTk);
    if ($("tkMaTo")) $("tkMaTo").addEventListener("change", refreshTk);
    if ($("tkThang")) $("tkThang").addEventListener("change", refreshTk);
    $("tkRefreshBtn").addEventListener("click", refreshTk);

    if ($("gvDetailOpenPageBtn")) {
      $("gvDetailOpenPageBtn").addEventListener("click", () => {
        const maGV = state.selectedGiaoVienDetail || $("gvMaGV").value.trim();
        if (!maGV) return;
        openTeacherAchievementPage(maGV, "");
      });
    }
    if ($("gvDetailCloseBtn")) {
      $("gvDetailCloseBtn").addEventListener("click", () => {
        $("gvDetailPanel").classList.add("hidden");
      });
    }
    if ($("gvDetailExportBtn")) {
      $("gvDetailExportBtn").addEventListener("click", () => {
        const maGV = state.selectedGiaoVienDetail || $("gvMaGV").value.trim();
        if (!maGV) {
          showToast("Vui lòng chọn 1 giáo viên trước khi xuất file!", "warn");
          return;
        }
        window.location.href = `/api/thanhtichcanhan/${encodeURIComponent(maGV)}/export-excel`;
      });
    }

    document.querySelectorAll(".subtab-btn").forEach((btn) => {
      btn.addEventListener("click", () => {
        state.activeThongKeTab = btn.dataset.subtab;
        document.querySelectorAll(".subtab-btn").forEach((b) => b.classList.remove("active"));
        btn.classList.add("active");
        document.querySelectorAll(".subtab-panel").forEach((p) => p.classList.remove("active"));
        $(`subtab-${state.activeThongKeTab}`).classList.add("active");
        if (window.extModules) window.extModules.syncThongKeSubtab(state.activeThongKeTab);
      });
    });

    let previewRows = [];

    function renderExcelPreviewRows() {
      const kw = ($("excelPreviewSearch").value || "").trim().toLowerCase();
      const filtered = kw
        ? previewRows.filter((r) =>
            [r.maGV, r.hoTen, r.tenTo, r.chucVu, r.tenDanhHieu, r.soQuyetDinh, r.thanhTich]
              .some((v) => String(v || "").toLowerCase().includes(kw))
          )
        : previewRows;

      const uniqueGv = new Set(filtered.map((r) => r.maGV)).size;
      const tongTien = filtered.reduce((sum, r) => sum + Number(r.tienThuong || 0), 0);
      const namLabel = $("tkNamHoc").value || "Tất cả các năm";

      $("excelPreviewSummary").innerHTML =
        `📅 <strong>Năm học:</strong> ${escapeHtml(namLabel)} &nbsp;|&nbsp; ` +
        `👩‍🏫 <strong>Số giáo viên:</strong> ${uniqueGv} GV &nbsp;|&nbsp; ` +
        `🏆 <strong>Số lượt khen thưởng:</strong> ${filtered.length} lượt &nbsp;|&nbsp; ` +
        `💰 <strong>Tổng tiền:</strong> ${formatMoney(tongTien)}`;

      $("confirmExcelExportBtn").disabled = previewRows.length === 0;
      $("excelPreviewBody").innerHTML = filtered.length
        ? filtered
            .map(
              (r, idx) => `
              <tr>
                <td>${idx + 1}</td>
                <td><strong>${escapeHtml(r.maGV)}</strong></td>
                <td><strong>${escapeHtml(r.hoTen)}</strong></td>
                <td>${escapeHtml(r.gioiTinh)}</td>
                <td>${escapeHtml(r.ngaySinh)}</td>
                <td>${r.tuoi}</td>
                <td>${escapeHtml(r.soDienThoai)}</td>
                <td>${escapeHtml(r.email)}</td>
                <td>${escapeHtml(r.tenTo)}</td>
                <td>${escapeHtml(r.chucVu)}</td>
                <td>${escapeHtml(r.tenDanhHieu)}</td>
                <td>${escapeHtml(r.capKhenThuong)}</td>
                <td>${escapeHtml(r.namHoc)}</td>
                <td>${escapeHtml(r.hocKy)}</td>
                <td>${escapeHtml(r.hinhThucKhen)}</td>
                <td>${escapeHtml(r.soQuyetDinh)}</td>
                <td>${escapeHtml(r.ngayQuyetDinh)}</td>
                <td>${formatMoney(r.tienThuong)}</td>
                <td>${escapeHtml(r.thanhTich)}</td>
              </tr>`
            )
            .join("")
        : `<tr><td colspan="19" class="empty-cell">Không có dữ liệu giáo viên được khen thưởng để xuất.</td></tr>`;
    }

    function closeExcelPreview() {
      $("excelPreviewModal").classList.add("hidden");
    }

    $("tkExportBtn").addEventListener("click", async () => {
      try {
        const params = new URLSearchParams({
          namHoc: $("tkNamHoc").value,
          maTo: $("tkMaTo") ? $("tkMaTo").value : "",
          thang: $("tkThang") ? $("tkThang").value : "0",
        });
        const data = await api(`/api/thongke?${params.toString()}`);
        previewRows = data.chiTietKhenThuong || [];
        $("excelPreviewSearch").value = "";
        renderExcelPreviewRows();
        $("excelPreviewModal").classList.remove("hidden");
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("excelPreviewSearch").addEventListener("input", renderExcelPreviewRows);
    $("closeExcelPreviewBtn").addEventListener("click", closeExcelPreview);
    $("closeExcelPreviewTopBtn").addEventListener("click", closeExcelPreview);
    $("excelPreviewModal").addEventListener("click", (e) => {
      if (e.target.id === "excelPreviewModal") closeExcelPreview();
    });

    $("confirmExcelExportBtn").addEventListener("click", () => {
      if (!previewRows.length) {
        showToast("Không có dữ liệu giáo viên được khen thưởng để xuất!", "warn");
        return;
      }
      const params = new URLSearchParams({
        tab: state.activeThongKeTab,
        namHoc: $("tkNamHoc").value,
        maTo: $("tkMaTo") ? $("tkMaTo").value : "",
        thang: $("tkThang") ? $("tkThang").value : "0",
      });
      closeExcelPreview();
      window.location.href = `/api/thongke/export?${params.toString()}`;
      showToast("Đang tải xuống file Excel (.xlsx) danh sách khen thưởng!");
    });

    $("gvExportBtn").addEventListener("click", () => {
      const params = new URLSearchParams({
        keyword: $("gvSearchInput").value.trim(),
        maTo: $("gvFilterTo").value,
      });
      window.location.href = `/api/giaovien/export?${params.toString()}`;
    });
  }

  // ================== 6. TÀI KHOẢN & ĐỔI MẬT KHẨU ==================
  async function loadTaiKhoanPage() {
    if (state.user) {
      updateUserHeader(state.user);
    }
    $("tkOldPass").value = "";
    $("tkNewPass").value = "";
    $("tkConfirmPass").value = "";

    if (!isAdmin()) return;
    await loadUsersList();
  }

  async function loadUsersList() {
    const data = await api("/api/users");
    state.userRows = data.items;
    const tbody = $("usrTableBody");

    if (!data.items.length) {
      tbody.innerHTML = `<tr><td colspan="4" class="empty-cell">Chưa có tài khoản nào.</td></tr>`;
      return;
    }

    tbody.innerHTML = data.items
      .map(
        (u, idx) => `
        <tr data-id="${escapeHtml(u.taiKhoan)}">
          <td>${idx + 1}</td>
          <td><strong>${escapeHtml(u.taiKhoan)}</strong></td>
          <td>${escapeHtml(u.hoTen)}</td>
          <td>${escapeHtml(u.quyen)}</td>
        </tr>`
      )
      .join("");

    tbody.querySelectorAll("tr").forEach((tr) => {
      tr.addEventListener("click", () => {
        tbody.querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
        tr.classList.add("selected-row");
        const item = state.userRows.find((x) => x.taiKhoan === tr.dataset.id);
        if (!item) return;
        $("usrTaiKhoan").value = item.taiKhoan;
        $("usrTaiKhoan").readOnly = true;
        $("usrHoTen").value = item.hoTen;
        setSelectValueSafe($("usrQuyen"), item.quyen);
        $("usrMatKhau").value = "";
      });
    });
  }

  function resetUserAdminForm() {
    $("usrTaiKhoan").readOnly = false;
    $("usrTaiKhoan").value = "";
    $("usrHoTen").value = "";
    $("usrQuyen").value = "Giáo viên";
    $("usrMatKhau").value = "";
    $("usrTableBody").querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
  }

  function bindTaiKhoanEvents() {
    $("profileForm").addEventListener("submit", async (e) => {
      e.preventDefault();
      try {
        const res = await api("/api/auth/profile", {
          method: "PUT",
          body: JSON.stringify({
            hoTen: $("tkHoTen").value.trim(),
          }),
        });
        if (res.user) updateUserHeader(res.user);
        showToast(res.message);
        if (isAdmin()) await loadUsersList();
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("passwordForm").addEventListener("submit", async (e) => {
      e.preventDefault();
      const matKhauCu = $("tkOldPass").value.trim();
      const matKhauMoi = $("tkNewPass").value.trim();
      const confirmPass = $("tkConfirmPass").value.trim();

      if (matKhauMoi !== confirmPass) {
        showToast("Mật khẩu mới và nhập lại mật khẩu chưa khớp!", "warn");
        return;
      }

      try {
        const res = await api("/api/auth/password", {
          method: "PUT",
          body: JSON.stringify({ matKhauCu, matKhauMoi }),
        });
        $("tkOldPass").value = "";
        $("tkNewPass").value = "";
        $("tkConfirmPass").value = "";
        showToast(res.message);
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("usrAddBtn").addEventListener("click", async () => {
      try {
        const res = await api("/api/users", {
          method: "POST",
          body: JSON.stringify({
            taiKhoan: $("usrTaiKhoan").value.trim(),
            hoTen: $("usrHoTen").value.trim(),
            quyen: $("usrQuyen").value,
            matKhau: $("usrMatKhau").value.trim(),
          }),
        });
        showToast(res.message);
        resetUserAdminForm();
        await loadUsersList();
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("usrEditBtn").addEventListener("click", async () => {
      const taiKhoan = $("usrTaiKhoan").value.trim();
      if (!taiKhoan || !$("usrTaiKhoan").readOnly) {
        showToast("Vui lòng chọn tài khoản cần sửa từ bảng!", "warn");
        return;
      }
      try {
        const res = await api(`/api/users/${encodeURIComponent(taiKhoan)}`, {
          method: "PUT",
          body: JSON.stringify({
            hoTen: $("usrHoTen").value.trim(),
            quyen: $("usrQuyen").value,
            matKhauMoi: $("usrMatKhau").value.trim(),
          }),
        });
        if (res.isCurrentUser && res.user) {
          updateUserHeader(res.user);
        }
        showToast(res.message);
        resetUserAdminForm();
        await loadUsersList();
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("usrDeleteBtn").addEventListener("click", async () => {
      const taiKhoan = $("usrTaiKhoan").value.trim();
      if (!taiKhoan || !$("usrTaiKhoan").readOnly) {
        showToast("Vui lòng chọn tài khoản cần xóa từ bảng!", "warn");
        return;
      }
      if (!confirm(`Bạn có chắc muốn xóa tài khoản [${taiKhoan}] không?`)) return;
      try {
        const res = await api(`/api/users/${encodeURIComponent(taiKhoan)}`, { method: "DELETE" });
        showToast(res.message);
        resetUserAdminForm();
        await loadUsersList();
      } catch (err) {
        showToast(err.message, "error");
      }
    });

    $("usrResetBtn").addEventListener("click", resetUserAdminForm);
  }

  // Expose helpers cho extended.js
  window.appHelpers = {
    state,
    $,
    api,
    showToast,
    escapeHtml,
    formatMoney,
    setSelectValueSafe,
    isAdmin,
  };

  // ================== KHỞI TẠO ỨNG DỤNG ==================
  document.addEventListener("DOMContentLoaded", () => {
    startClock();
    bindAuthEvents();
    bindNavigation();
    bindKhenThuongEvents();
    bindGiaoVienEvents();
    bindToEvents();
    bindDanhHieuEvents();
    bindThongKeEvents();
    bindTaiKhoanEvents();
    initSession();
  });
})();
