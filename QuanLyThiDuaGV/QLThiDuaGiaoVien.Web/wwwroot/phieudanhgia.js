(() => {
  "use strict";

  const H = () => window.appHelpers;
  const P = {
    groups: [],
    criteria: [],
    currentMaPhieu: 0,
    list: [],
  };

  function populateGvSelect() {
    const { state, $, escapeHtml } = H();
    const sel = $("pdgMaGV");
    if (!sel) return;
    const prev = sel.value;
    sel.innerHTML = state.giaoVienRows
      .map((g) => `<option value="${escapeHtml(g.maGV)}">${escapeHtml(g.maGV)} - ${escapeHtml(g.hoTen)} (${escapeHtml(g.tenTo)})</option>`)
      .join("");
    if (prev && state.giaoVienRows.some((g) => g.maGV === prev)) sel.value = prev;
  }

  async function ensureTemplate() {
    if (P.criteria.length > 0) return;
    const data = await H().api("/api/phieudanhgia/template");
    P.groups = data.groups || [];
    P.criteria = data.criteria || [];
  }

  function evaluateLocal(scoresMap) {
    const { $ } = H();
    const hasSkkn = $("pdgCoSKKN").checked;
    const pct = Number($("pdgTyLeHS").value || 0);
    const hasViolation = $("pdgViPham").checked;
    const hasDiscipline = $("pdgKyLuat").checked;

    let total = 0;
    const below60 = [];
    const below50 = [];
    P.criteria.forEach((c) => {
      const s = Number(scoresMap[c.ma] || 0);
      total += s;
      if (s < c.diemToiDa * 0.6) below60.push(c.ma);
      if (s < c.diemToiDa * 0.5) below50.push(c.ma);
    });
    total = Math.round(total * 100) / 100;

    if (hasDiscipline) return { total, rating: "Không hoàn thành nhiệm vụ", reason: "Bị kỷ luật từ mức Khiển trách trở lên." };
    if (total <= 0) return { total: 0, rating: "Chưa nhập điểm", reason: "" };
    if (total < 35) return { total, rating: "Không hoàn thành nhiệm vụ", reason: "Tổng điểm dưới 35 điểm." };

    const reasons = [];
    if (total >= 63) {
      if (below60.length) reasons.push(`tiêu chí [${below60.join(", ")}] < 60% tối đa`);
      if (!hasSkkn) reasons.push("chưa có SKKN/GVDG cấp trường+");
      if (pct < 99) reasons.push(`tỉ lệ HS hoàn thành ${pct}% < 99%`);
      if (!reasons.length) return { total, rating: "Hoàn thành xuất sắc nhiệm vụ", reason: "" };
    }
    if (total >= 50) {
      const goodFail = [];
      if (below50.length) goodFail.push(`tiêu chí [${below50.join(", ")}] < 50% tối đa`);
      if (hasViolation) goodFail.push("có vi phạm quy chế lập biên bản");
      if (!goodFail.length)
        return { total, rating: "Hoàn thành tốt nhiệm vụ", reason: reasons.length ? `Hạ từ Xuất sắc (${reasons.join("; ")})` : "" };
      reasons.push(...goodFail);
    }
    return { total, rating: "Hoàn thành nhiệm vụ", reason: reasons.length ? `Hạ mức (${reasons.join("; ")})` : "" };
  }

  function recalcTotals() {
    const { $ } = H();
    const selfMap = {};
    const schoolMap = {};

    P.groups.forEach((g) => {
      let gSelf = 0;
      let gSchool = 0;
      P.criteria.filter((c) => c.groupCode === g.code).forEach((c) => {
        const sEl = $(`pdg-s-${c.ma}`);
        const tEl = $(`pdg-t-${c.ma}`);
        const s = Math.max(0, Math.min(c.diemToiDa, Number(sEl?.value || 0)));
        const t = Math.max(0, Math.min(c.diemToiDa, Number(tEl?.value || 0)));
        selfMap[c.ma] = s;
        schoolMap[c.ma] = t;
        gSelf += s;
        gSchool += t;
      });
      const gsEl = $(`pdg-gs-${g.code}`);
      const gtEl = $(`pdg-gt-${g.code}`);
      if (gsEl) gsEl.textContent = (Math.round(gSelf * 100) / 100).toString();
      if (gtEl) gtEl.textContent = (Math.round(gSchool * 100) / 100).toString();
    });

    const selfEval = evaluateLocal(selfMap);
    const schoolEval = evaluateLocal(schoolMap);

    $("pdgTotalSelf").textContent = selfEval.total.toString();
    $("pdgTotalSchool").textContent = schoolEval.total.toString();
    $("pdgRatingSelf").textContent = selfEval.rating;
    $("pdgRatingSchool").textContent = schoolEval.rating;

    const noteParts = [];
    if (selfEval.reason) noteParts.push(`Tự chấm: ${selfEval.reason}`);
    if (schoolEval.reason) noteParts.push(`Tổ/Trường: ${schoolEval.reason}`);
    const alert = $("pdgAlertBox");
    if (noteParts.length) {
      alert.className = "db-badge db-error";
      alert.textContent = `⚠️ Lưu ý điều kiện cứng — ${noteParts.join(" | ")}`;
    } else if (selfEval.total === 0 && schoolEval.total === 0) {
      alert.className = "db-badge db-checking";
      alert.textContent = "Nhập điểm ở từng tiêu chí thành phần để hệ thống tự động tính tổng điểm (/70) và xét điều kiện cứng xếp loại.";
    } else {
      alert.className = "db-badge db-ok";
      alert.textContent = `✅ Tổng tự chấm: ${selfEval.total}/70 (${selfEval.rating}) | Tổng tổ/trường chấm: ${schoolEval.total}/70 (${schoolEval.rating})`;
    }
  }

  function renderMatrix(chiTietRows) {
    const { $, escapeHtml, isAdmin } = H();
    const map = {};
    (chiTietRows || []).forEach((r) => { map[r.maTieuChi] = r; });
    const ro = isAdmin() ? "" : "readonly";

    let html = "";
    P.groups.forEach((g) => {
      html += `
        <tr class="pdg-group-row">
          <td style="text-align:center;">${escapeHtml(g.code)}</td>
          <td colspan="2" style="white-space:pre-line;">${escapeHtml(g.title)}</td>
          <td style="text-align:center;">${g.maxScore}</td>
          <td id="pdg-gs-${g.code}" style="text-align:center;">0</td>
          <td id="pdg-gt-${g.code}" style="text-align:center;">0</td>
          <td></td>
        </tr>`;
      P.criteria.filter((c) => c.groupCode === g.code).forEach((c) => {
        const saved = map[c.ma] || { diemTuCham: 0, diemToTruong: 0, ghiChuMinhChung: "" };
        html += `
          <tr>
            <td style="text-align:center;"><strong>${escapeHtml(c.ma)}</strong></td>
            <td><strong>${escapeHtml(c.ten)}</strong></td>
            <td class="pdg-chiso">${escapeHtml(c.chiSo)}</td>
            <td style="text-align:center;"><strong>${c.diemToiDa}</strong></td>
            <td style="text-align:center;"><input id="pdg-s-${c.ma}" class="pdg-score-input" type="number" step="0.5" min="0" max="${c.diemToiDa}" value="${saved.diemTuCham}" ${ro} /></td>
            <td style="text-align:center;"><input id="pdg-t-${c.ma}" class="pdg-score-input" type="number" step="0.5" min="0" max="${c.diemToiDa}" value="${saved.diemToTruong}" ${ro} /></td>
            <td>
              <div class="field-hint" style="margin-bottom:4px;">${escapeHtml(c.minhChung)}</div>
              <input id="pdg-n-${c.ma}" class="pdg-note-input" data-ma="${escapeHtml(c.ma)}" type="text" placeholder="Ghi chú hoặc dán link minh chứng (https://...)" value="${escapeHtml(saved.ghiChuMinhChung || "")}" style="width:100%;padding:5px 7px;border:1px solid #cbd5e1;border-radius:6px;font-size:12px;" ${ro} />
              <div id="pdg-link-${c.ma}" style="margin-top:4px;font-size:12px;"></div>
            </td>
          </tr>`;
      });
    });

    html += `
      <tr class="pdg-total-row">
        <td colspan="3">TỔNG ĐIỂM THỰC HIỆN NHIỆM VỤ (TỐI ĐA 70 ĐIỂM)</td>
        <td style="text-align:center;">70</td>
        <td id="pdgTotalSelf" style="text-align:center;">0</td>
        <td id="pdgTotalSchool" style="text-align:center;">0</td>
        <td></td>
      </tr>
      <tr class="pdg-rating-row">
        <td colspan="3">GỢI Ý XẾP LOẠI THEO TỔNG ĐIỂM (TỰ ĐỘNG)</td>
        <td style="text-align:center;">-</td>
        <td id="pdgRatingSelf" style="text-align:center;">Chưa nhập điểm</td>
        <td id="pdgRatingSchool" style="text-align:center;">Chưa nhập điểm</td>
        <td class="field-hint">Đối chiếu điều kiện cứng bên dưới</td>
      </tr>`;

    $("pdgMatrixBody").innerHTML = html;
    P.criteria.forEach((c) => {
      $(`pdg-s-${c.ma}`).addEventListener("input", recalcTotals);
      $(`pdg-t-${c.ma}`).addEventListener("input", recalcTotals);
    });
    function updateEvidenceLinkPreview(ma) {
      const inp = $(`pdg-n-${ma}`);
      const box = $(`pdg-link-${ma}`);
      if (!inp || !box) return;
      const val = (inp.value || "").trim();
      const match = val.match(/(https?:\/\/[^\s]+|\/api\/files\/[^\s]+)/i);
      if (match) {
        const url = match[1];
        box.innerHTML = `<a class="file-link" href="${escapeHtml(url)}" target="_blank" rel="noopener">🔗 Mở link minh chứng</a>`;
      } else {
        box.innerHTML = "";
      }
    }

    $("pdgMatrixBody").querySelectorAll(".pdg-note-input").forEach((inp) => {
      updateEvidenceLinkPreview(inp.dataset.ma);
      inp.addEventListener("input", () => updateEvidenceLinkPreview(inp.dataset.ma));
    });

    recalcTotals();
  }

  async function loadDetail() {
    const { $, api } = H();
    await ensureTemplate();
    const maGV = $("pdgMaGV").value;
    const namHoc = $("pdgNamHoc").value;
    if (!maGV) return;
    const d = await api(`/api/phieudanhgia/detail?maGV=${encodeURIComponent(maGV)}&namHoc=${encodeURIComponent(namHoc)}`);
    P.currentMaPhieu = d.maPhieu || 0;
    $("pdgTenTo").value = d.tenTo || "";
    $("pdgChucDanh").value = d.chucDanhNgheNghiep || "";
    $("pdgNhiemVu").value = d.nhiemVuDuocGiao || "";
    $("pdgNhanXet").value = d.nhanXet || "";
    $("pdgCoSKKN").checked = !!d.coSKKN_HoacGVDG;
    $("pdgSkknHint").textContent = d.autoHasSkkn ? "(Đã phát hiện SKKN/GVDG trên hệ thống)" : "";
    $("pdgTyLeHS").value = d.tyLeHSHoanThanh ?? 100;
    $("pdgViPham").checked = !!d.viPhamQuyCheLapBienBan;
    $("pdgKyLuat").checked = !!d.biKyLuatKhienTrach;
    $("pdgExportBtn").disabled = !d.exists;
    $("pdgDeleteBtn").disabled = !d.exists;
    renderMatrix(d.chiTiet);
  }

  async function loadList() {
    const { $, api, escapeHtml, setSelectValueSafe } = H();
    const data = await api(`/api/phieudanhgia?namHoc=`);
    P.list = data.items || [];
    const tbody = $("pdgListBody");
    if (!P.list.length) {
      tbody.innerHTML = `<tr><td colspan="11" class="empty-cell">Chưa có phiếu chấm điểm 70đ nào được lưu.</td></tr>`;
      return;
    }
    tbody.innerHTML = P.list.map((p, i) => `
      <tr data-gv="${escapeHtml(p.maGV)}" data-nh="${escapeHtml(p.namHoc)}">
        <td>${i + 1}</td>
        <td><strong>${escapeHtml(p.maGV)}</strong></td>
        <td>${escapeHtml(p.hoTen)}</td>
        <td>${escapeHtml(p.tenTo)}</td>
        <td>${escapeHtml(p.namHoc)}</td>
        <td style="text-align:center;"><strong>${p.tongDiemTuCham}/70</strong></td>
        <td>${escapeHtml(p.xepLoaiTuCham)}</td>
        <td style="text-align:center;"><strong>${p.tongDiemToTruong}/70</strong></td>
        <td>${escapeHtml(p.xepLoaiToTruong)}</td>
        <td>${escapeHtml(p.ngayLap)}</td>
        <td><a class="file-link pdg-dl" data-id="${p.maPhieu}">📥 Excel</a></td>
      </tr>`).join("");

    tbody.querySelectorAll(".pdg-dl").forEach((a) => {
      a.addEventListener("click", (e) => {
        e.stopPropagation();
        window.location.href = `/api/phieudanhgia/${a.dataset.id}/export`;
      });
    });

    tbody.querySelectorAll("tr").forEach((tr) => {
      tr.addEventListener("click", async () => {
        setSelectValueSafe($("pdgMaGV"), tr.dataset.gv);
        setSelectValueSafe($("pdgNamHoc"), tr.dataset.nh);
        await loadDetail();
        window.scrollTo({ top: 0, behavior: "smooth" });
      });
    });
  }

  async function savePhieu() {
    const { $, api, showToast } = H();
    const payload = {
      maGV: $("pdgMaGV").value,
      namHoc: $("pdgNamHoc").value,
      chucDanhNgheNghiep: $("pdgChucDanh").value.trim(),
      nhiemVuDuocGiao: $("pdgNhiemVu").value.trim(),
      coSKKN_HoacGVDG: $("pdgCoSKKN").checked,
      tyLeHSHoanThanh: Number($("pdgTyLeHS").value || 0),
      viPhamQuyCheLapBienBan: $("pdgViPham").checked,
      biKyLuatKhienTrach: $("pdgKyLuat").checked,
      nhanXet: $("pdgNhanXet").value.trim(),
      chiTiet: P.criteria.map((c) => ({
        maTieuChi: c.ma,
        diemTuCham: Number($(`pdg-s-${c.ma}`).value || 0),
        diemToTruong: Number($(`pdg-t-${c.ma}`).value || 0),
        ghiChuMinhChung: $(`pdg-n-${c.ma}`).value.trim(),
      })),
    };
    try {
      const res = await api("/api/phieudanhgia", {
        method: "POST",
        body: JSON.stringify(payload),
      });
      P.currentMaPhieu = res.maPhieu;
      $("pdgExportBtn").disabled = false;
      $("pdgDeleteBtn").disabled = false;
      showToast(res.message);
      await loadList();
    } catch (err) {
      showToast(err.message, "error");
    }
  }

  async function openPage() {
    populateGvSelect();
    await loadDetail();
    await loadList();
  }

  function bindEvents() {
    const { $, api, showToast } = H();
    $("pdgMaGV").addEventListener("change", loadDetail);
    $("pdgNamHoc").addEventListener("change", loadDetail);
    ["pdgCoSKKN", "pdgTyLeHS", "pdgViPham", "pdgKyLuat"].forEach((id) => {
      $(id).addEventListener("change", recalcTotals);
      $(id).addEventListener("input", recalcTotals);
    });
    $("pdgSaveBtn").addEventListener("click", savePhieu);
    $("pdgExportBtn").addEventListener("click", () => {
      if (!P.currentMaPhieu) return showToast("Vui lòng bấm Lưu Phiếu trước khi xuất Excel!", "warn");
      window.location.href = `/api/phieudanhgia/${P.currentMaPhieu}/export`;
    });
    $("pdgPrintBtn").addEventListener("click", () => window.print());
    $("pdgDeleteBtn").addEventListener("click", async () => {
      if (!P.currentMaPhieu) return;
      if (!confirm("Bạn có chắc muốn xóa phiếu chấm điểm 70đ này?")) return;
      try {
        const res = await api(`/api/phieudanhgia/${P.currentMaPhieu}`, { method: "DELETE" });
        showToast(res.message);
        await loadDetail();
        await loadList();
      } catch (err) { showToast(err.message, "error"); }
    });
  }

  window.pdgModule = { openPage };
  document.addEventListener("DOMContentLoaded", () => {
    if (window.appHelpers) bindEvents();
  });
})();
