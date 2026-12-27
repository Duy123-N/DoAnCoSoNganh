(() => {
  "use strict";

  const H = () => window.appHelpers;
  const ext = {
    dangKyRows: [],
    tieuChiRows: [],
    minhChungRows: [],
    huongDanRows: [],
    danhGiaRows: [],
  };

  function populateGvAndDhSelects() {
    const { state, $, escapeHtml } = H();
    const gvOpts = state.giaoVienRows
      .map((g) => `<option value="${escapeHtml(g.maGV)}">${escapeHtml(g.maGV)} - ${escapeHtml(g.hoTen)} (${escapeHtml(g.tenTo)})</option>`)
      .join("");
    const dhOpts = `<option value="">-- Không chọn --</option>` + state.danhHieuRows
      .map((d) => `<option value="${escapeHtml(d.maDanhHieu)}">${escapeHtml(d.tenDanhHieu)}</option>`)
      .join("");

    ["dkMaGV", "mcMaGV", "hdMaGV", "cnMaGV", "dgMaGV"].forEach((id) => {
      const el = $(id);
      if (!el) return;
      const prev = el.value;
      el.innerHTML = gvOpts;
      if (prev && state.giaoVienRows.some((g) => g.maGV === prev)) el.value = prev;
    });
    const mcFilterGV = $("mcFilterGV");
    if (mcFilterGV) {
      const prev = mcFilterGV.value;
      mcFilterGV.innerHTML = `<option value="">-- Tất cả GV --</option>` + gvOpts;
      if (prev) mcFilterGV.value = prev;
    }
    const dkDH = $("dkMaDanhHieu");
    if (dkDH) {
      const prev = dkDH.value;
      dkDH.innerHTML = dhOpts;
      if (prev) dkDH.value = prev;
    }
  }

  async function ensureTieuChiOptions() {
    const { $, api, escapeHtml } = H();
    const res = await api("/api/tieuchi");
    ext.tieuChiRows = res.items;
    const opts = `<option value="">-- Chọn tiêu chí --</option>` + res.items
      .map((t) => `<option value="${escapeHtml(t.maTieuChi)}" data-diem="${t.diemChuan}">${escapeHtml(t.maTieuChi)} - ${escapeHtml(t.tenTieuChi)} (${t.diemChuan}–${t.diemToiDa}đ)</option>`)
      .join("");
    ["mcMaTieuChi", "hdMaTieuChi"].forEach((id) => {
      const el = $(id);
      if (!el) return;
      const prev = el.value;
      el.innerHTML = opts;
      if (prev) el.value = prev;
    });
  }

  async function uploadForm(url, method, formData) {
    const res = await fetch(url, { method, credentials: "same-origin", body: formData });
    let data = null;
    if ((res.headers.get("content-type") || "").includes("application/json")) data = await res.json();
    if (!res.ok) throw new Error(data?.message || `Lỗi máy chủ (${res.status})`);
    return data;
  }

  function openPreview(title, url) {
    const { $ } = H();
    $("previewTitle").textContent = `📄 ${title}`;
    const body = $("previewBody");
    if (url.toLowerCase().endsWith(".pdf")) {
      body.innerHTML = `<iframe class="preview-frame" src="${url}"></iframe><div style="margin-top:8px;text-align:right;"><a class="btn btn-sky btn-sm" href="${url}" target="_blank" rel="noopener">🔗 Mở tab mới / Tải về</a></div>`;
    } else {
      body.innerHTML = `<img class="preview-img" src="${url}" alt="${title}" /><div style="margin-top:8px;text-align:right;"><a class="btn btn-sky btn-sm" href="${url}" target="_blank" rel="noopener">🔗 Mở ảnh gốc / Tải về</a></div>`;
    }
    $("filePreviewModal").classList.remove("hidden");
  }

  function badgeClass(status) {
    const s = String(status || "").toLowerCase();
    if (s.includes("duyệt") && !s.includes("chờ") || s.includes("hoàn thành") && !s.includes("chưa") || s.includes("xuất sắc")) return "badge-ok";
    if (s.includes("giỏi") || s.includes("đã đăng ký")) return "badge-info";
    if (s.includes("khá") || s.includes("chờ") || s.includes("đạt")) return "badge-warn";
    if (s.includes("chưa") || s.includes("bổ sung")) return "badge-danger";
    return "badge-violet";
  }

  // ================== 3. ĐĂNG KÝ THI ĐUA ==================
  async function loadDangKy() {
    const { $, api, escapeHtml, setSelectValueSafe } = H();
    populateGvAndDhSelects();
    const params = new URLSearchParams({
      namHoc: $("dkFilterNamHoc").value,
      mucXepLoai: $("dkFilterMuc").value,
      keyword: $("dkSearchInput").value.trim(),
    });
    const data = await api(`/api/dangky?${params.toString()}`);
    ext.dangKyRows = data.items;
    const tbody = $("dkTableBody");
    $("dkQuickStats").textContent = `Tổng số đăng ký: ${data.totalCount}`;
    if (!data.items.length) {
      tbody.innerHTML = `<tr><td colspan="11" class="empty-cell">Chưa có đăng ký thi đua phù hợp.</td></tr>`;
      return;
    }
    tbody.innerHTML = data.items.map((r, i) => `
      <tr data-id="${r.maDK}">
        <td>${i + 1}</td>
        <td><strong>${escapeHtml(r.maGV)}</strong></td>
        <td>${escapeHtml(r.hoTenGV)}</td>
        <td>${escapeHtml(r.tenTo)}</td>
        <td>${escapeHtml(r.namHoc)}</td>
        <td>${escapeHtml(r.hocKy)}</td>
        <td>${escapeHtml(r.tenDanhHieu)}</td>
        <td><span class="badge ${badgeClass(r.mucXepLoai)}">${escapeHtml(r.mucXepLoai)}</span></td>
        <td>${escapeHtml(r.ngayDangKyDisplay)}</td>
        <td><span class="badge ${badgeClass(r.trangThai)}">${escapeHtml(r.trangThai)}</span></td>
        <td>${escapeHtml(r.ghiChu)}</td>
      </tr>`).join("");
    tbody.querySelectorAll("tr").forEach((tr) => {
      tr.addEventListener("click", () => {
        tbody.querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
        tr.classList.add("selected-row");
        const it = ext.dangKyRows.find((x) => x.maDK === Number(tr.dataset.id));
        if (!it) return;
        $("dkMaDK").value = it.maDK;
        setSelectValueSafe($("dkMaGV"), it.maGV);
        setSelectValueSafe($("dkNamHoc"), it.namHoc);
        setSelectValueSafe($("dkHocKy"), it.hocKy);
        setSelectValueSafe($("dkMaDanhHieu"), it.maDanhHieu || "");
        setSelectValueSafe($("dkMucXepLoai"), it.mucXepLoai);
        $("dkNgayDK").value = it.ngayDangKy;
        syncDkDateRange("rangeOnly");
        setSelectValueSafe($("dkTrangThai"), it.trangThai);
        $("dkGhiChu").value = it.ghiChu;
      });
    });
  }

  function getSchoolYearRange(namHoc) {
    const parts = String(namHoc || "").split("-");
    if (parts.length !== 2) return null;
    const y1 = Number(parts[0]);
    const y2 = Number(parts[1]);
    if (!Number.isInteger(y1) || y2 !== y1 + 1) return null;
    return {
      min: `${y1}-08-01`,
      max: `${y2}-07-31`,
      def: `${y1}-09-01`,
      label: `01/08/${y1} – 31/07/${y2}`,
    };
  }

  function syncDkDateRange(mode = "keepValid") {
    const { $ } = H();
    const range = getSchoolYearRange($("dkNamHoc").value);
    const input = $("dkNgayDK");
    const hint = $("dkNgayDKHint");
    if (!range || !input) return;
    input.min = range.min;
    input.max = range.max;
    const cur = input.value;
    if (mode === "snap" || (mode === "keepValid" && (!cur || cur < range.min || cur > range.max))) {
      const today = new Date().toISOString().slice(0, 10);
      input.value = (today >= range.min && today <= range.max) ? today : range.def;
    }
    const nowVal = input.value;
    if (hint) {
      if (nowVal && (nowVal < range.min || nowVal > range.max)) {
        hint.style.color = "#be123c";
        hint.textContent = `⚠️ Ngày đang lệch năm học! Hợp lệ: ${range.label}`;
      } else {
        hint.style.color = "";
        hint.textContent = `Hợp lệ: ${range.label}`;
      }
    }
  }

  function resetDangKyForm() {
    const { $ } = H();
    $("dkMaDK").value = "";
    $("dkGhiChu").value = "";
    $("dkTrangThai").value = "Đã đăng ký";
    $("dkMucXepLoai").value = "Giỏi";
    syncDkDateRange("snap");
    $("dkTableBody").querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
  }

  // ================== 5. BỘ TIÊU CHÍ & THANG ĐIỂM ==================
  async function loadTieuChi() {
    const { $, api, escapeHtml, setSelectValueSafe } = H();
    const params = new URLSearchParams({ keyword: $("tcSearchInput").value.trim() });
    const data = await api(`/api/tieuchi?${params.toString()}`);
    ext.tieuChiRows = data.items;
    const tbody = $("tcTableBody");
    $("tcQuickStats").textContent = `Tổng số tiêu chí: ${data.totalCount}`;
    if (!data.items.length) {
      tbody.innerHTML = `<tr><td colspan="8" class="empty-cell">Chưa có tiêu chí nào.</td></tr>`;
      return;
    }
    tbody.innerHTML = data.items.map((t, i) => `
      <tr data-id="${escapeHtml(t.maTieuChi)}">
        <td>${i + 1}</td>
        <td><strong>${escapeHtml(t.maTieuChi)}</strong></td>
        <td>${escapeHtml(t.tenTieuChi)}</td>
        <td><span class="badge badge-info">${escapeHtml(t.nhomTieuChi)}</span></td>
        <td><strong>${t.diemChuan}đ</strong></td>
        <td><strong>${t.diemToiDa}đ</strong></td>
        <td>${escapeHtml(t.moTaThangDiem)}</td>
        <td>${escapeHtml(t.yeuCauMinhChung)}</td>
      </tr>`).join("");
    tbody.querySelectorAll("tr").forEach((tr) => {
      tr.addEventListener("click", () => {
        tbody.querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
        tr.classList.add("selected-row");
        const it = ext.tieuChiRows.find((x) => x.maTieuChi === tr.dataset.id);
        if (!it) return;
        $("tcMa").value = it.maTieuChi;
        $("tcMa").readOnly = true;
        $("tcTen").value = it.tenTieuChi;
        setSelectValueSafe($("tcNhom"), it.nhomTieuChi);
        $("tcDiemChuan").value = it.diemChuan;
        $("tcDiemToiDa").value = it.diemToiDa;
        $("tcMoTa").value = it.moTaThangDiem;
        $("tcYeuCau").value = it.yeuCauMinhChung;
      });
    });
  }

  function resetTieuChiForm() {
    const { $ } = H();
    $("tcMa").readOnly = false;
    $("tcMa").value = "";
    $("tcTen").value = "";
    $("tcDiemChuan").value = "5";
    $("tcDiemToiDa").value = "10";
    $("tcMoTa").value = "";
    $("tcYeuCau").value = "";
    $("tcTableBody").querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
  }

  // ================== 4. MINH CHỨNG & SCAN ==================
  async function loadMinhChung() {
    const { $, api, escapeHtml, setSelectValueSafe } = H();
    populateGvAndDhSelects();
    await ensureTieuChiOptions();
    const params = new URLSearchParams({
      maGV: $("mcFilterGV").value,
      namHoc: $("mcFilterNamHoc").value,
      trangThai: $("mcFilterTrangThai").value,
    });
    const data = await api(`/api/minhchung?${params.toString()}`);
    ext.minhChungRows = data.items;
    $("mcQuickStats").textContent = `Tổng minh chứng: ${data.totalCount} | Tổng điểm: ${Number(data.totalDiem || 0).toFixed(1)}đ`;
    const tbody = $("mcTableBody");
    if (!data.items.length) {
      tbody.innerHTML = `<tr><td colspan="12" class="empty-cell">Chưa có minh chứng scan nào.</td></tr>`;
      return;
    }
    tbody.innerHTML = data.items.map((m, i) => `
      <tr data-id="${m.maMC}">
        <td>${i + 1}</td>
        <td><strong>${m.maMC}</strong></td>
        <td><strong>${escapeHtml(m.maGV)}</strong></td>
        <td><strong>${escapeHtml(m.hoTenGV)}</strong></td>
        <td>${escapeHtml(m.tenTieuChi)}</td>
        <td>${escapeHtml(m.tenMinhChung)}</td>
        <td>${escapeHtml(m.soChungNhan)}</td>
        <td>${escapeHtml(m.ngayCapDisplay)}</td>
        <td>${escapeHtml(m.namHoc)}</td>
        <td><strong>${m.diemQuyDoi}đ</strong></td>
        <td>${m.fileUrl ? `<a class="file-link preview-trigger" data-title="${escapeHtml(m.tenFile || m.tenMinhChung)}" data-url="${m.fileUrl}">📎 ${escapeHtml(m.tenFile || "Xem file")}</a>` : `<span class="field-hint">Chưa đính kèm</span>`}</td>
        <td><span class="badge ${badgeClass(m.trangThaiDuyet)}">${escapeHtml(m.trangThaiDuyet)}</span></td>
      </tr>`).join("");

    tbody.querySelectorAll(".preview-trigger").forEach((a) => {
      a.addEventListener("click", (e) => {
        e.stopPropagation();
        openPreview(a.dataset.title, a.dataset.url);
      });
    });

    tbody.querySelectorAll("tr").forEach((tr) => {
      tr.addEventListener("click", () => {
        tbody.querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
        tr.classList.add("selected-row");
        const it = ext.minhChungRows.find((x) => x.maMC === Number(tr.dataset.id));
        if (!it) return;
        $("mcMaMC").value = it.maMC;
        setSelectValueSafe($("mcMaGV"), it.maGV);
        setSelectValueSafe($("mcMaTieuChi"), it.maTieuChi || "");
        setSelectValueSafe($("mcNamHoc"), it.namHoc);
        $("mcDiem").value = it.diemQuyDoi;
        $("mcTen").value = it.tenMinhChung;
        $("mcSoCN").value = it.soChungNhan;
        $("mcNgayCap").value = it.ngayCap;
        $("mcCoQuan").value = it.coQuanCap;
        setSelectValueSafe($("mcTrangThai"), it.trangThaiDuyet);
        $("mcGhiChu").value = it.ghiChu;
        $("mcCurrentFile").textContent = it.tenFile ? `File hiện tại: ${it.tenFile}` : "";
      });
    });
  }

  function resetMinhChungForm() {
    const { $ } = H();
    $("mcMaMC").value = "";
    $("mcTen").value = "";
    $("mcSoCN").value = "";
    $("mcCoQuan").value = "";
    $("mcDiem").value = "0";
    $("mcNgayCap").value = new Date().toISOString().slice(0, 10);
    $("mcGhiChu").value = "";
    $("mcFile").value = "";
    $("mcCurrentFile").textContent = "";
    $("mcTrangThai").value = "Đã duyệt";
    $("mcTableBody").querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
  }

  // ================== 6. HƯỚNG DẪN HỌC SINH ==================
  async function loadHuongDan() {
    const { $, api, escapeHtml, setSelectValueSafe } = H();
    populateGvAndDhSelects();
    await ensureTieuChiOptions();
    const params = new URLSearchParams({
      namHoc: $("hdFilterNamHoc").value,
      keyword: $("hdSearchInput").value.trim(),
    });
    const data = await api(`/api/huongdanhocsinh?${params.toString()}`);
    ext.huongDanRows = data.items;
    $("hdQuickStats").textContent = `Tổng lượt hướng dẫn: ${data.totalCount}`;
    const tbody = $("hdTableBody");
    if (!data.items.length) {
      tbody.innerHTML = `<tr><td colspan="11" class="empty-cell">Chưa có dữ liệu hướng dẫn học sinh.</td></tr>`;
      return;
    }
    tbody.innerHTML = data.items.map((r, i) => `
      <tr data-id="${r.maHD}">
        <td>${i + 1}</td>
        <td><strong>${escapeHtml(r.hoTenGV)}</strong></td>
        <td>${escapeHtml(r.tenTo)}</td>
        <td>${escapeHtml(r.namHoc)}</td>
        <td>${escapeHtml(r.tenGiaiPhongTrao)}</td>
        <td>${escapeHtml(r.capToChuc)}</td>
        <td>${escapeHtml(r.tenHocSinh)}</td>
        <td>${escapeHtml(r.lop)}</td>
        <td><span class="badge badge-ok">${escapeHtml(r.thanhTichDatDuoc)}</span></td>
        <td><strong>${r.diemQuyDoi}đ</strong></td>
        <td>${r.fileUrl ? `<a class="file-link preview-trigger" data-title="${escapeHtml(r.tenFileScan || r.tenGiaiPhongTrao)}" data-url="${r.fileUrl}">📎 Xem</a>` : `<span class="field-hint">—</span>`}</td>
      </tr>`).join("");

    tbody.querySelectorAll(".preview-trigger").forEach((a) => {
      a.addEventListener("click", (e) => {
        e.stopPropagation();
        openPreview(a.dataset.title, a.dataset.url);
      });
    });

    tbody.querySelectorAll("tr").forEach((tr) => {
      tr.addEventListener("click", () => {
        tbody.querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
        tr.classList.add("selected-row");
        const it = ext.huongDanRows.find((x) => x.maHD === Number(tr.dataset.id));
        if (!it) return;
        $("hdMaHD").value = it.maHD;
        setSelectValueSafe($("hdMaGV"), it.maGV);
        setSelectValueSafe($("hdMaTieuChi"), it.maTieuChi || "");
        setSelectValueSafe($("hdNamHoc"), it.namHoc);
        $("hdDiem").value = it.diemQuyDoi;
        $("hdTenGiai").value = it.tenGiaiPhongTrao;
        setSelectValueSafe($("hdCap"), it.capToChuc);
        $("hdTenHS").value = it.tenHocSinh;
        $("hdLop").value = it.lop;
        setSelectValueSafe($("hdThanhTich"), it.thanhTichDatDuoc);
        $("hdNgayDatGiai").value = it.ngayDatGiai;
        $("hdGhiChu").value = it.ghiChu;
      });
    });
  }

  function resetHuongDanForm() {
    const { $ } = H();
    $("hdMaHD").value = "";
    $("hdTenGiai").value = "";
    $("hdTenHS").value = "";
    $("hdLop").value = "";
    $("hdDiem").value = "0";
    $("hdNgayDatGiai").value = "";
    $("hdGhiChu").value = "";
    $("hdFile").value = "";
    $("hdTableBody").querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
  }

  // ================== 4. THÀNH TÍCH CÁ NHÂN & ĐÁNH GIÁ VIÊN CHỨC ==================
  async function loadThanhTichCaNhan() {
    const { $, api, escapeHtml, formatMoney } = H();
    populateGvAndDhSelects();
    const maGV = $("cnMaGV").value;
    if (!maGV) return;
    const namHoc = $("tkNamHoc").value;
    const data = await api(`/api/thanhtichcanhan/${encodeURIComponent(maGV)}?namHoc=${encodeURIComponent(namHoc)}`);
    const g = data.giaoVien;
    const th = data.tongHop;

    $("cnResultContainer").innerHTML = `
      <div class="card">
        <h3 class="card-title">👤 Hồ Sơ Cá Nhân: ${escapeHtml(g.hoTen)} (${escapeHtml(g.maGV)})</h3>
        <div class="profile-meta-grid">
          <div><strong>Tổ chuyên môn:</strong> ${escapeHtml(g.tenTo)}</div>
          <div><strong>Chức vụ:</strong> ${escapeHtml(g.chucVu)}</div>
          <div><strong>Ngày sinh / Tuổi:</strong> ${escapeHtml(g.ngaySinh)} (${g.tuoi} tuổi)</div>
          <div><strong>Năm công tác:</strong> ${g.namCongTac ? `${g.namCongTac}${g.soNamCongTac !== null ? ` (${g.soNamCongTac} năm)` : ""}` : "Chưa cập nhật"}</div>
          <div><strong>Giới tính:</strong> ${escapeHtml(g.gioiTinh)}</div>
          <div><strong>Điện thoại:</strong> ${escapeHtml(g.soDienThoai || "—")}</div>
          <div><strong>Email:</strong> ${escapeHtml(g.email || "—")}</div>
        </div>
      </div>
      <div class="personal-summary-grid">
        <div class="kpi-card kpi-amber"><div class="kpi-label">Khen thưởng</div><div class="kpi-val">${th.soKhenThuong} lượt</div></div>
        <div class="kpi-card kpi-emerald"><div class="kpi-label">Minh chứng scan</div><div class="kpi-val">${th.soMinhChung} hồ sơ</div></div>
        <div class="kpi-card kpi-sky"><div class="kpi-label">Hướng dẫn HS</div><div class="kpi-val">${th.soHuongDanHS} giải</div></div>
        <div class="kpi-card kpi-rose"><div class="kpi-label">Tổng điểm / Đề xuất</div><div class="kpi-val">${th.tongDiem}đ</div><div class="field-hint">${escapeHtml(th.deXuatXepLoai)}</div></div>
      </div>
      <div class="card">
        <div class="personal-section-title">🏆 Danh hiệu & Khen thưởng (${formatMoney(th.tongTienThuong)})</div>
        <table><thead><tr><th>Danh Hiệu</th><th>Cấp</th><th>Năm Học</th><th>Kỳ</th><th>Số QĐ</th><th>Ngày QĐ</th><th>Tiền Thưởng</th><th>Thành Tích</th></tr></thead>
        <tbody>${data.khenThuong.length ? data.khenThuong.map(k => `<tr><td>${escapeHtml(k.tenDanhHieu)}</td><td>${escapeHtml(k.capKhenThuong)}</td><td>${escapeHtml(k.namHoc)}</td><td>${escapeHtml(k.hocKy)}</td><td>${escapeHtml(k.soQuyetDinh)}</td><td>${escapeHtml(k.ngayQuyetDinh)}</td><td>${formatMoney(k.tienThuong)}</td><td>${escapeHtml(k.thanhTich)}</td></tr>`).join("") : `<tr><td colspan="8" class="empty-cell">Chưa có khen thưởng.</td></tr>`}</tbody></table>
        <div class="personal-section-title">📎 Minh chứng scan chi tiết</div>
        <table><thead><tr><th>Tên Minh Chứng</th><th>Tiêu Chí</th><th>Năm Học</th><th>Ngày Cấp</th><th>Điểm</th><th>Trạng Thái</th><th>Scan</th></tr></thead>
        <tbody>${data.minhChung.length ? data.minhChung.map(m => `<tr><td>${escapeHtml(m.tenMinhChung)}</td><td>${escapeHtml(m.tenTieuChi)}</td><td>${escapeHtml(m.namHoc)}</td><td>${escapeHtml(m.ngayCap)}</td><td>${m.diemQuyDoi}đ</td><td>${escapeHtml(m.trangThaiDuyet)}</td><td>${m.fileUrl ? `<a class="file-link cn-preview" data-title="${escapeHtml(m.tenFile || m.tenMinhChung)}" data-url="${m.fileUrl}">Xem file</a>` : "—"}</td></tr>`).join("") : `<tr><td colspan="7" class="empty-cell">Chưa có minh chứng.</td></tr>`}</tbody></table>
        <div class="personal-section-title">👦 Hướng dẫn học sinh giải phong trào</div>
        <table><thead><tr><th>Năm Học</th><th>Tên Giải</th><th>Cấp</th><th>Học Sinh</th><th>Lớp</th><th>Thành Tích</th><th>Điểm</th></tr></thead>
        <tbody>${data.huongDanHS.length ? data.huongDanHS.map(h => `<tr><td>${escapeHtml(h.namHoc)}</td><td>${escapeHtml(h.tenGiaiPhongTrao)}</td><td>${escapeHtml(h.capToChuc)}</td><td>${escapeHtml(h.tenHocSinh)}</td><td>${escapeHtml(h.lop)}</td><td>${escapeHtml(h.thanhTichDatDuoc)}</td><td>${h.diemQuyDoi}đ</td></tr>`).join("") : `<tr><td colspan="7" class="empty-cell">Chưa có thành tích hướng dẫn HS.</td></tr>`}</tbody></table>
      </div>`;
    $("cnResultContainer").querySelectorAll(".cn-preview").forEach((a) => {
      a.addEventListener("click", () => openPreview(a.dataset.title, a.dataset.url));
    });
  }

  async function loadDanhGiaVienChuc() {
    const { $, api, escapeHtml, setSelectValueSafe } = H();
    populateGvAndDhSelects();
    const nh = $("tkNamHoc").value || $("dgNamHoc").value || "2024-2025";
    setSelectValueSafe($("dgNamHoc"), nh);
    const data = await api(`/api/danhgiavienchuc?namHoc=${encodeURIComponent(nh)}`);
    ext.danhGiaRows = data.items;
    const tbody = $("dgTableBody");
    tbody.innerHTML = data.items.length
      ? data.items.map((r) => `
        <tr data-id="${escapeHtml(r.maGV)}">
          <td><strong>${escapeHtml(r.maGV)}</strong></td>
          <td>${escapeHtml(r.hoTen)}</td>
          <td>${escapeHtml(r.tenTo)}</td>
          <td>${escapeHtml(r.dangKyXepLoai)}</td>
          <td>${r.soKhenThuong}</td>
          <td>${r.soMinhChung}</td>
          <td>${r.soHuongDanHS}</td>
          <td>${r.diemKhenThuong}</td>
          <td>${r.diemMinhChung}</td>
          <td>${r.diemHuongDanHS}</td>
          <td><strong>${r.tongDiem}</strong></td>
          <td><span class="badge ${badgeClass(r.deXuatXepLoai)}">${escapeHtml(r.deXuatXepLoai)}</span></td>
          <td>${r.xepLoaiChinhThuc ? `<span class="badge badge-ok">${escapeHtml(r.xepLoaiChinhThuc)}</span>` : `<span class="field-hint">Chưa chốt</span>`}</td>
          <td>${escapeHtml(r.nhanXet)}</td>
        </tr>`).join("")
      : `<tr><td colspan="14" class="empty-cell">Chưa có dữ liệu giáo viên.</td></tr>`;

    tbody.querySelectorAll("tr").forEach((tr) => {
      tr.addEventListener("click", () => {
        tbody.querySelectorAll("tr").forEach((x) => x.classList.remove("selected-row"));
        tr.classList.add("selected-row");
        const it = ext.danhGiaRows.find((x) => x.maGV === tr.dataset.id);
        if (!it) return;
        setSelectValueSafe($("dgMaGV"), it.maGV);
        $("dgTongDiem").value = it.tongDiem;
        setSelectValueSafe($("dgXepLoai"), it.xepLoaiChinhThuc || it.deXuatXepLoai);
        $("dgNhanXet").value = it.nhanXet;
      });
    });
  }

  async function syncThongKeSubtab(subtab) {
    if (subtab === "canhan") await loadThanhTichCaNhan();
    if (subtab === "danhgia") await loadDanhGiaVienChuc();
  }

  function bindAllExtendedEvents() {
    const { $, api, showToast } = H();

    $("closePreviewBtn").addEventListener("click", () => {
      $("filePreviewModal").classList.add("hidden");
      $("previewBody").innerHTML = "";
    });
    $("filePreviewModal").addEventListener("click", (e) => {
      if (e.target.id === "filePreviewModal") {
        $("filePreviewModal").classList.add("hidden");
        $("previewBody").innerHTML = "";
      }
    });

    // Đăng ký thi đua
    syncDkDateRange("snap");
    $("dkNamHoc").addEventListener("change", () => syncDkDateRange("snap"));
    $("dkNgayDK").addEventListener("input", () => syncDkDateRange("rangeOnly"));
    $("dkAddBtn").addEventListener("click", async () => {
      try {
        const res = await api("/api/dangky", {
          method: "POST",
          body: JSON.stringify({
            maGV: $("dkMaGV").value, namHoc: $("dkNamHoc").value, hocKy: $("dkHocKy").value,
            maDanhHieu: $("dkMaDanhHieu").value || null, mucXepLoai: $("dkMucXepLoai").value,
            ngayDangKy: $("dkNgayDK").value, trangThai: $("dkTrangThai").value, ghiChu: $("dkGhiChu").value.trim(),
          }),
        });
        showToast(res.message); resetDangKyForm(); await loadDangKy();
      } catch (err) { showToast(err.message, "error"); }
    });
    $("dkEditBtn").addEventListener("click", async () => {
      const id = $("dkMaDK").value;
      if (!id) return showToast("Vui lòng chọn dòng đăng ký cần sửa!", "warn");
      try {
        const res = await api(`/api/dangky/${id}`, {
          method: "PUT",
          body: JSON.stringify({
            maGV: $("dkMaGV").value, namHoc: $("dkNamHoc").value, hocKy: $("dkHocKy").value,
            maDanhHieu: $("dkMaDanhHieu").value || null, mucXepLoai: $("dkMucXepLoai").value,
            ngayDangKy: $("dkNgayDK").value, trangThai: $("dkTrangThai").value, ghiChu: $("dkGhiChu").value.trim(),
          }),
        });
        showToast(res.message); resetDangKyForm(); await loadDangKy();
      } catch (err) { showToast(err.message, "error"); }
    });
    $("dkDeleteBtn").addEventListener("click", async () => {
      const id = $("dkMaDK").value;
      if (!id) return showToast("Vui lòng chọn dòng đăng ký cần xóa!", "warn");
      if (!confirm("Xóa phiếu đăng ký thi đua này sẽ đồng thời xóa các lượt khen thưởng tương ứng của giáo viên trong năm học đó để đồng bộ Danh hiệu thi đua & Báo cáo Vườn thi đua. Tiếp tục?")) return;
      try { const res = await api(`/api/dangky/${id}`, { method: "DELETE" }); showToast(res.message); resetDangKyForm(); await loadDangKy(); }
      catch (err) { showToast(err.message, "error"); }
    });
    $("dkResetBtn").addEventListener("click", resetDangKyForm);
    $("dkSearchBtn").addEventListener("click", loadDangKy);
    $("dkFilterNamHoc").addEventListener("change", loadDangKy);
    $("dkFilterMuc").addEventListener("change", loadDangKy);
    $("dkExportBtn").addEventListener("click", () => {
      window.location.href = `/api/dangky/export?namHoc=${encodeURIComponent($("dkFilterNamHoc").value)}`;
    });

    // Tiêu chí & thang điểm
    $("tcAddBtn").addEventListener("click", async () => {
      try {
        const res = await api("/api/tieuchi", {
          method: "POST",
          body: JSON.stringify({
            maTieuChi: $("tcMa").value.trim(), tenTieuChi: $("tcTen").value.trim(), nhomTieuChi: $("tcNhom").value,
            diemChuan: Number($("tcDiemChuan").value || 0), diemToiDa: Number($("tcDiemToiDa").value || 0),
            moTaThangDiem: $("tcMoTa").value.trim(), yeuCauMinhChung: $("tcYeuCau").value.trim(),
          }),
        });
        showToast(res.message); resetTieuChiForm(); await loadTieuChi();
      } catch (err) { showToast(err.message, "error"); }
    });
    $("tcEditBtn").addEventListener("click", async () => {
      const ma = $("tcMa").value.trim();
      if (!ma || !$("tcMa").readOnly) return showToast("Vui lòng chọn tiêu chí cần sửa!", "warn");
      try {
        const res = await api(`/api/tieuchi/${encodeURIComponent(ma)}`, {
          method: "PUT",
          body: JSON.stringify({
            maTieuChi: ma, tenTieuChi: $("tcTen").value.trim(), nhomTieuChi: $("tcNhom").value,
            diemChuan: Number($("tcDiemChuan").value || 0), diemToiDa: Number($("tcDiemToiDa").value || 0),
            moTaThangDiem: $("tcMoTa").value.trim(), yeuCauMinhChung: $("tcYeuCau").value.trim(),
          }),
        });
        showToast(res.message); resetTieuChiForm(); await loadTieuChi();
      } catch (err) { showToast(err.message, "error"); }
    });
    $("tcDeleteBtn").addEventListener("click", async () => {
      const ma = $("tcMa").value.trim();
      if (!ma || !$("tcMa").readOnly) return showToast("Vui lòng chọn tiêu chí cần xóa!", "warn");
      if (!confirm(`Xóa tiêu chí [${ma}]?`)) return;
      try { const res = await api(`/api/tieuchi/${encodeURIComponent(ma)}`, { method: "DELETE" }); showToast(res.message); resetTieuChiForm(); await loadTieuChi(); }
      catch (err) { showToast(err.message, "error"); }
    });
    $("tcResetBtn").addEventListener("click", resetTieuChiForm);
    $("tcSearchBtn").addEventListener("click", loadTieuChi);

    // Auto fill điểm chuẩn khi chọn tiêu chí
    $("mcMaTieuChi").addEventListener("change", (e) => {
      const opt = e.target.selectedOptions[0];
      if (opt && opt.dataset.diem && Number($("mcDiem").value) === 0) $("mcDiem").value = opt.dataset.diem;
    });
    $("hdMaTieuChi").addEventListener("change", (e) => {
      const opt = e.target.selectedOptions[0];
      if (opt && opt.dataset.diem && Number($("hdDiem").value) === 0) $("hdDiem").value = opt.dataset.diem;
    });

    // Minh chứng & scan
    $("mcNgayCap").value = new Date().toISOString().slice(0, 10);
    const buildMcForm = () => {
      const fd = new FormData();
      fd.append("maGV", $("mcMaGV").value);
      fd.append("maTieuChi", $("mcMaTieuChi").value);
      fd.append("namHoc", $("mcNamHoc").value);
      fd.append("diemQuyDoi", $("mcDiem").value || "0");
      fd.append("tenMinhChung", $("mcTen").value.trim());
      fd.append("soChungNhan", $("mcSoCN").value.trim());
      fd.append("ngayCap", $("mcNgayCap").value);
      fd.append("coQuanCap", $("mcCoQuan").value.trim());
      fd.append("trangThaiDuyet", $("mcTrangThai").value);
      fd.append("ghiChu", $("mcGhiChu").value.trim());
      if ($("mcFile").files[0]) fd.append("file", $("mcFile").files[0]);
      return fd;
    };
    $("mcAddBtn").addEventListener("click", async () => {
      try { const res = await uploadForm("/api/minhchung", "POST", buildMcForm()); showToast(res.message); resetMinhChungForm(); await loadMinhChung(); }
      catch (err) { showToast(err.message, "error"); }
    });
    $("mcEditBtn").addEventListener("click", async () => {
      const id = $("mcMaMC").value;
      if (!id) return showToast("Vui lòng chọn minh chứng cần cập nhật!", "warn");
      try { const res = await uploadForm(`/api/minhchung/${id}`, "PUT", buildMcForm()); showToast(res.message); resetMinhChungForm(); await loadMinhChung(); }
      catch (err) { showToast(err.message, "error"); }
    });
    $("mcDeleteBtn").addEventListener("click", async () => {
      const id = $("mcMaMC").value;
      if (!id) return showToast("Vui lòng chọn minh chứng cần xóa!", "warn");
      if (!confirm("Xóa minh chứng này và file scan đính kèm?")) return;
      try { const res = await api(`/api/minhchung/${id}`, { method: "DELETE" }); showToast(res.message); resetMinhChungForm(); await loadMinhChung(); }
      catch (err) { showToast(err.message, "error"); }
    });
    $("mcResetBtn").addEventListener("click", resetMinhChungForm);
    $("mcSearchBtn").addEventListener("click", loadMinhChung);

    // Hướng dẫn học sinh
    const buildHdForm = () => {
      const fd = new FormData();
      fd.append("maGV", $("hdMaGV").value);
      fd.append("maTieuChi", $("hdMaTieuChi").value);
      fd.append("namHoc", $("hdNamHoc").value);
      fd.append("diemQuyDoi", $("hdDiem").value || "0");
      fd.append("tenGiaiPhongTrao", $("hdTenGiai").value.trim());
      fd.append("capToChuc", $("hdCap").value);
      fd.append("tenHocSinh", $("hdTenHS").value.trim());
      fd.append("lop", $("hdLop").value.trim());
      fd.append("thanhTichDatDuoc", $("hdThanhTich").value);
      fd.append("ngayDatGiai", $("hdNgayDatGiai").value);
      fd.append("ghiChu", $("hdGhiChu").value.trim());
      if ($("hdFile").files[0]) fd.append("file", $("hdFile").files[0]);
      return fd;
    };
    $("hdAddBtn").addEventListener("click", async () => {
      try { const res = await uploadForm("/api/huongdanhocsinh", "POST", buildHdForm()); showToast(res.message); resetHuongDanForm(); await loadHuongDan(); }
      catch (err) { showToast(err.message, "error"); }
    });
    $("hdEditBtn").addEventListener("click", async () => {
      const id = $("hdMaHD").value;
      if (!id) return showToast("Vui lòng chọn dòng cần cập nhật!", "warn");
      try { const res = await uploadForm(`/api/huongdanhocsinh/${id}`, "PUT", buildHdForm()); showToast(res.message); resetHuongDanForm(); await loadHuongDan(); }
      catch (err) { showToast(err.message, "error"); }
    });
    $("hdDeleteBtn").addEventListener("click", async () => {
      const id = $("hdMaHD").value;
      if (!id) return showToast("Vui lòng chọn dòng cần xóa!", "warn");
      if (!confirm("Xóa thành tích hướng dẫn học sinh này?")) return;
      try { const res = await api(`/api/huongdanhocsinh/${id}`, { method: "DELETE" }); showToast(res.message); resetHuongDanForm(); await loadHuongDan(); }
      catch (err) { showToast(err.message, "error"); }
    });
    $("hdResetBtn").addEventListener("click", resetHuongDanForm);
    $("hdSearchBtn").addEventListener("click", loadHuongDan);
    $("hdFilterNamHoc").addEventListener("change", loadHuongDan);
    $("hdExportBtn").addEventListener("click", () => {
      window.location.href = `/api/huongdanhocsinh/export?namHoc=${encodeURIComponent($("hdFilterNamHoc").value)}`;
    });

    // Thành tích cá nhân & Đánh giá viên chức
    $("cnLoadBtn").addEventListener("click", loadThanhTichCaNhan);
    $("cnMaGV").addEventListener("change", loadThanhTichCaNhan);
    $("cnExportBtn").addEventListener("click", () => {
      const maGV = $("cnMaGV").value;
      if (!maGV) { showToast("Vui lòng chọn giáo viên trước khi xuất file!", "warn"); return; }
      const nh = $("tkNamHoc").value || "";
      window.location.href = `/api/thanhtichcanhan/${encodeURIComponent(maGV)}/export-excel?namHoc=${encodeURIComponent(nh)}`;
    });
    $("dgSaveBtn").addEventListener("click", async () => {
      try {
        const res = await api("/api/danhgiavienchuc", {
          method: "POST",
          body: JSON.stringify({
            maGV: $("dgMaGV").value, namHoc: $("dgNamHoc").value,
            tongDiem: Number($("dgTongDiem").value || 0),
            xepLoaiChinhThuc: $("dgXepLoai").value,
            nhanXet: $("dgNhanXet").value.trim(),
          }),
        });
        showToast(res.message); await loadDanhGiaVienChuc();
      } catch (err) { showToast(err.message, "error"); }
    });
    const exportDg = () => {
      const nh = $("tkNamHoc").value || $("dgNamHoc").value || "2024-2025";
      window.location.href = `/api/danhgiavienchuc/export?namHoc=${encodeURIComponent(nh)}`;
    };
    $("dgExportBtn").addEventListener("click", exportDg);
    $("dgExportBtn2").addEventListener("click", exportDg);
  }

  window.extModules = {
    loadDangKy,
    loadTieuChi,
    loadMinhChung,
    loadHuongDan,
    loadThanhTichCaNhan,
    loadDanhGiaVienChuc,
    syncThongKeSubtab,
  };

  document.addEventListener("DOMContentLoaded", () => {
    if (window.appHelpers) bindAllExtendedEvents();
  });
})();
