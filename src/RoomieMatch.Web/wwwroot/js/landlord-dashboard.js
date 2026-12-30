/* RoomieMatch Hoa Lac — Landlord Dashboard progressive enhancement */
(function () {
  "use strict";

  const feedback = document.getElementById("dashboard-feedback");
  function showBanner(type, message) {
    if (!feedback) return;
    feedback.innerHTML = `<div class="rm-alert rm-alert-${type}">${message}</div>`;
  }

  window.rmOpenUploadModal = function (roomId, roomCode) {
    const idEl = document.getElementById("upload-room-id");
    const codeEl = document.getElementById("upload-room-code");
    if (idEl) idEl.value = roomId;
    if (codeEl) codeEl.textContent = roomCode;
    window.rmOpenModal("modal-upload");
  };

  // 1-Click Publish
  document.querySelectorAll("[data-publish-room]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      const id = btn.getAttribute("data-publish-room");
      const resp = await fetch(`/api/v1/landlord/rooms/${id}/publish`, { method: "POST" });
      if (resp.ok) {
        showBanner("success", "Đã đẩy phòng lên sàn tìm kiếm thành công!");
        setTimeout(() => window.location.reload(), 600);
      } else {
        const problem = await resp.json().catch(() => ({}));
        showBanner("error", problem.detail || "Không thể đẩy tin. Vui lòng kiểm tra đủ chi phí & media.");
      }
    });
  });

  // Status update (Occupied auto-unpublishes atomically)
  document.querySelectorAll("[data-status-room]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      const id = btn.getAttribute("data-status-room");
      const resp = await fetch(`/api/v1/landlord/rooms/${id}/status`, {
        method: "PATCH",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ status: 3 })
      });
      if (resp.ok) {
        showBanner("success", "Đã chuyển sang Occupied và tự động ẩn khỏi sàn.");
        setTimeout(() => window.location.reload(), 600);
      } else {
        const problem = await resp.json().catch(() => ({}));
        showBanner("error", problem.detail || "Không thể đổi trạng thái phòng.");
      }
    });
  });

  // Preliminary fire-safety checklist save
  const safetyHouseSel = document.getElementById("safety-house");
  const chkFire = document.getElementById("chk-fire");
  const chkExit = document.getElementById("chk-exit");
  const chkLock = document.getElementById("chk-lock");
  const chkEv = document.getElementById("chk-ev");

  function syncSafetyCheckboxes() {
    const opt = safetyHouseSel?.options?.[safetyHouseSel.selectedIndex];
    if (!opt) return;
    if (chkFire) chkFire.checked = opt.getAttribute("data-fire") === "true";
    if (chkExit) chkExit.checked = opt.getAttribute("data-exit") === "true";
    if (chkLock) chkLock.checked = opt.getAttribute("data-lock") === "true";
    if (chkEv) chkEv.checked = opt.getAttribute("data-ev") === "true";
  }

  safetyHouseSel?.addEventListener("change", syncSafetyCheckboxes);
  syncSafetyCheckboxes();

  document.getElementById("safety-checklist-form")?.addEventListener("submit", async (event) => {
    event.preventDefault();
    const houseId = safetyHouseSel?.value;
    if (!houseId) { showBanner("error", "Chưa có khu trọ để cập nhật checklist."); return; }
    const resp = await fetch(`/api/v1/landlord/boarding-houses/${houseId}/safety-checklist`, {
      method: "PATCH",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        hasFireExtinguisher: Boolean(chkFire?.checked),
        hasSecondExit: Boolean(chkExit?.checked),
        hasFingerprintLock: Boolean(chkLock?.checked),
        hasSafeEvChargingArea: Boolean(chkEv?.checked)
      })
    });
    if (resp.ok) {
      window.rmCloseModal("modal-safety");
      showBanner("success", "Đã cập nhật checklist thông tin an toàn sơ bộ.");
      setTimeout(() => window.location.reload(), 600);
    } else {
      const problem = await resp.json().catch(() => ({}));
      showBanner("error", problem.detail || "Không thể cập nhật checklist an toàn.");
    }
  });

  // Media upload
  document.getElementById("upload-media-form")?.addEventListener("submit", async (event) => {
    event.preventDefault();
    const roomId = document.getElementById("upload-room-id")?.value;
    const fileInput = document.getElementById("upload-file");
    if (!roomId || !fileInput?.files?.length) return;
    const formData = new FormData();
    formData.append("file", fileInput.files[0]);
    formData.append("displayOrder", "0");
    const resp = await fetch(`/api/v1/landlord/rooms/${roomId}/media`, { method: "POST", body: formData });
    if (resp.ok) {
      window.rmCloseModal("modal-upload");
      showBanner("success", "Tải ảnh/video thành công!");
    } else {
      const problem = await resp.json().catch(() => ({}));
      showBanner("error", problem.detail || "Tệp không hợp lệ hoặc vượt giới hạn dung lượng.");
    }
  });

  // Monthly bill live preview + onBlur/onSubmit validation
  const billForm = document.getElementById("bill-form");
  if (!billForm) return;
  const roomSel = document.getElementById("bill-room");
  const monthEl = document.getElementById("bill-month");
  const yearEl = document.getElementById("bill-year");
  const eOld = document.getElementById("elec-old");
  const eNew = document.getElementById("elec-new");
  const wOld = document.getElementById("water-old");
  const wNew = document.getElementById("water-new");
  const wRate = document.getElementById("water-rate");
  const previewEl = document.getElementById("bill-preview-total");
  const zaloEl = document.getElementById("zalo-template");
  const errElec = document.getElementById("err-elec-new");
  const errWater = document.getElementById("err-water-new");
  const summaryEl = document.getElementById("bill-error-summary");

  function fmt(n) { return Number(n || 0).toLocaleString("vi-VN") + "đ"; }

  function validateMeters() {
    const errors = [];
    const invalidE = Number(eNew.value) < Number(eOld.value);
    const invalidW = Number(wNew.value) < Number(wOld.value);
    eNew.setAttribute("aria-invalid", String(invalidE));
    wNew.setAttribute("aria-invalid", String(invalidW));
    errElec.textContent = invalidE ? "Chỉ số điện mới phải ≥ chỉ số cũ." : "";
    errWater.textContent = invalidW ? "Chỉ số nước mới phải ≥ chỉ số cũ." : "";
    if (invalidE) errors.push("Chỉ số điện mới nhỏ hơn chỉ số cũ.");
    if (invalidW) errors.push("Chỉ số nước mới nhỏ hơn chỉ số cũ.");
    return errors;
  }

  function updatePreview() {
    const opt = roomSel?.options?.[roomSel.selectedIndex];
    const code = opt?.getAttribute("data-code") || "PHÒNG";
    const rent = Number(opt?.getAttribute("data-rent") || 0);
    const eRate = Number(opt?.getAttribute("data-elec-rate") || 0);
    const svc = Number(opt?.getAttribute("data-service") || 0);
    const eDiff = Math.max(0, Number(eNew.value) - Number(eOld.value));
    const wDiff = Math.max(0, Number(wNew.value) - Number(wOld.value));
    const eCost = eDiff * eRate;
    const wCost = wDiff * Number(wRate.value || 0);
    const total = rent + eCost + wCost + svc;
    if (previewEl) previewEl.textContent = fmt(total);
    if (zaloEl) {
      const m = String(monthEl.value || 1).padStart(2, "0");
      zaloEl.value = `[HÓA ĐƠN PHÒNG ${code} - THÁNG ${m}/${yearEl.value}]\n` +
        `• Tiền phòng: ${fmt(rent)}\n` +
        `• Điện (${eOld.value} → ${eNew.value} = ${eDiff} kWh): ${fmt(eCost)}\n` +
        `• Nước (${wOld.value} → ${wNew.value} = ${wDiff}): ${fmt(wCost)}\n` +
        `• Dịch vụ chung: ${fmt(svc)}\n=> TỔNG CỘNG: ${fmt(total)}`;
    }
  }

  [eNew, wNew].forEach((input) => input.addEventListener("blur", validateMeters));
  [roomSel, monthEl, yearEl, eOld, eNew, wOld, wNew, wRate].forEach((el) => el?.addEventListener("input", updatePreview));
  updatePreview();

  billForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const errors = validateMeters();
    if (errors.length > 0) {
      summaryEl.textContent = errors.join(" ");
      summaryEl.style.display = "block";
      summaryEl.focus();
      return;
    }
    summaryEl.style.display = "none";
    const roomId = roomSel?.value;
    if (!roomId) { showBanner("error", "Chưa có phòng để tạo hóa đơn."); return; }
    const resp = await fetch(`/api/v1/landlord/rooms/${roomId}/bills`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        billingYear: Number(yearEl.value), billingMonth: Number(monthEl.value),
        electricOld: Number(eOld.value), electricNew: Number(eNew.value),
        waterOld: Number(wOld.value), waterNew: Number(wNew.value),
        waterRatePerUnitVnd: Number(wRate.value)
      })
    });
    if (resp.ok) {
      const saved = await resp.json();
      zaloEl.value = saved.zaloMessageTemplate;
      showBanner("success", "Đã lưu hóa đơn! Bạn có thể bấm Copy hóa đơn gửi Zalo.");
    } else {
      const problem = await resp.json().catch(() => ({}));
      summaryEl.textContent = problem.detail || "Không thể lưu hóa đơn.";
      summaryEl.style.display = "block";
      summaryEl.focus();
    }
  });
})();
