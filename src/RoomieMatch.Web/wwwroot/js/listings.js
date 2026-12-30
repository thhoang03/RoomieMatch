/* RoomieMatch Hoa Lac — Dev 2 Progressive Enhancement JS (zero external deps) */
(function () {
  "use strict";

  // 1. Testimonials carousel (manual Prev/Next + Arrow keys, zero auto-rotate)
  const track = document.querySelector("[data-testimonial-track]");
  if (track) {
    const cards = Array.from(track.querySelectorAll("[data-testimonial-card]"));
    const prevBtn = document.querySelector("[data-carousel-prev]");
    const nextBtn = document.querySelector("[data-carousel-next]");
    const statusEl = document.querySelector("[data-carousel-status]");
    let activeIndex = 0;

    function renderActive() {
      cards.forEach((card, idx) => card.classList.toggle("is-active", idx === activeIndex));
      if (statusEl) {
        statusEl.textContent = `Đang xem phản hồi ${activeIndex + 1} trên ${cards.length}`;
      }
    }

    function step(delta) {
      activeIndex = (activeIndex + delta + cards.length) % cards.length;
      renderActive();
    }

    prevBtn?.addEventListener("click", () => step(-1));
    nextBtn?.addEventListener("click", () => step(1));
    track.addEventListener("keydown", (event) => {
      if (event.key === "ArrowLeft") step(-1);
      if (event.key === "ArrowRight") step(1);
    });
    renderActive();
  }

  // 2. Mobile filter drawer on /rooms
  const filterPanel = document.querySelector("[data-filter-panel]");
  const filterBackdrop = document.querySelector("[data-filter-backdrop]");
  const openFilterBtn = document.querySelector("[data-open-filter]");
  const closeFilterBtn = document.querySelector("[data-close-filter]");

  function setFilterOpen(open) {
    filterPanel?.classList.toggle("is-open", open);
    filterBackdrop?.classList.toggle("is-open", open);
    openFilterBtn?.setAttribute("aria-expanded", String(open));
  }

  openFilterBtn?.addEventListener("click", () => setFilterOpen(true));
  closeFilterBtn?.addEventListener("click", () => setFilterOpen(false));
  filterBackdrop?.addEventListener("click", () => setFilterOpen(false));

  // 3. Copy Zalo bill text helper
  document.addEventListener("click", async (event) => {
    const btn = event.target.closest("[data-copy-target]");
    if (!btn) return;
    const selector = btn.getAttribute("data-copy-target");
    const target = selector ? document.querySelector(selector) : null;
    if (!target) return;
    const text = target.value !== undefined ? target.value : target.textContent;
    const status = btn.parentElement?.querySelector("[data-copy-status]");

    try {
      await navigator.clipboard.writeText(text || "");
      if (status) status.textContent = "Đã sao chép!";
      setTimeout(() => {
        if (status) status.textContent = "";
      }, 2000);
    } catch {
      if (status) status.textContent = "Không thể tự sao chép, vui lòng bôi đen thủ công.";
    }
  });

  // 4. Generic modal toggle helpers
  window.rmOpenModal = function (id) {
    const el = document.getElementById(id);
    if (el) el.classList.add("is-open");
  };
  window.rmCloseModal = function (id) {
    const el = document.getElementById(id);
    if (el) el.classList.remove("is-open");
  };
  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape") {
      document.querySelectorAll(".rm-modal-backdrop.is-open").forEach((m) => m.classList.remove("is-open"));
      setFilterOpen(false);
    }
  });
})();
