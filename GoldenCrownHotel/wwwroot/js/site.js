// Golden Crown Hotel — UI interactions
(function () {
  "use strict";

  /* ---------- Sidebar ---------- */
  const sidebar = document.getElementById("sidebar");
  const backdrop = document.getElementById("sidebarBackdrop");

  function closeSidebar() {
    if (!sidebar) return;
    sidebar.classList.remove("open");
    backdrop?.classList.remove("show");
  }

  document.querySelectorAll("[data-sidebar-toggle]").forEach((btn) => {
    btn.addEventListener("click", () => {
      if (!sidebar) return;
      sidebar.classList.toggle("open");
      backdrop?.classList.toggle("show", sidebar.classList.contains("open"));
    });
  });

  backdrop?.addEventListener("click", closeSidebar);

  /* ---------- Alerts ---------- */
  document.querySelectorAll(".alert-toast[data-auto-dismiss]").forEach((alert) => {
    window.setTimeout(() => {
      alert.style.transition = "opacity .3s, transform .3s";
      alert.style.opacity = "0";
      alert.style.transform = "translateY(-6px)";
      window.setTimeout(() => alert.remove(), 320);
    }, 6000);
  });

  /* ---------- Confirm modal ---------- */
  const confirmEl = document.getElementById("confirmModal");
  if (confirmEl && window.bootstrap) {
    const modal = new bootstrap.Modal(confirmEl);
    const messageEl = confirmEl.querySelector("[data-confirm-message]");
    const okBtn = confirmEl.querySelector("[data-confirm-ok]");
    let pendingForm = null;

    document.querySelectorAll("form[data-confirm]").forEach((form) => {
      form.addEventListener("submit", (event) => {
        if (form.dataset.confirmed === "true") return;
        event.preventDefault();
        pendingForm = form;
        if (messageEl) messageEl.textContent = form.dataset.confirm;
        modal.show();
      });
    });

    okBtn?.addEventListener("click", () => {
      if (!pendingForm) return;
      pendingForm.dataset.confirmed = "true";
      const form = pendingForm;
      pendingForm = null;
      modal.hide();
      form.requestSubmit();
    });

    confirmEl.addEventListener("hidden.bs.modal", () => {
      pendingForm = null;
    });
  }

  /* ---------- Password visibility ---------- */
  document.querySelectorAll("[data-toggle-password]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const target = document.querySelector(btn.getAttribute("data-toggle-password"));
      if (!target) return;
      const show = target.type === "password";
      target.type = show ? "text" : "password";
      btn.setAttribute("aria-label", show ? "Hide password" : "Show password");
    });
  });

  /* ---------- Print ---------- */
  document.querySelectorAll("[data-print]").forEach((btn) => {
    btn.addEventListener("click", () => window.print());
  });

  /* ---------- Reservation form ---------- */
  const form = document.getElementById("reservationForm");
  if (form) {
    const checkIn = document.getElementById("checkIn");
    const checkOut = document.getElementById("checkOut");
    const roomSelect = document.getElementById("roomSelect");
    const customerSelect = document.getElementById("customerSelect");
    const taxRate = parseFloat(form.dataset.taxRate || "0");
    const currency = form.dataset.currency || "$";
    const excludeId = form.dataset.excludeId || "";
    const roomHelp = document.getElementById("roomHelp");

    const sumNights = document.getElementById("sumNights");
    const sumRate = document.getElementById("sumRate");
    const sumSubtotal = document.getElementById("sumSubtotal");
    const sumTax = document.getElementById("sumTax");
    const sumTotal = document.getElementById("sumTotal");
    const taxLabel = document.getElementById("taxLabel");

    const money = (value) =>
      currency + Number(value || 0).toLocaleString("en-US", {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2
      });

    function selectedOption() {
      return roomSelect?.selectedOptions?.[0];
    }

    function recompute() {
      const option = selectedOption();
      const rate = parseFloat(option?.dataset.rate || "0");
      const inDate = checkIn?.value ? new Date(checkIn.value + "T00:00:00") : null;
      const outDate = checkOut?.value ? new Date(checkOut.value + "T00:00:00") : null;
      let nights = 1;

      if (inDate && outDate && outDate > inDate) {
        nights = Math.round((outDate - inDate) / 86400000);
      }

      const subtotal = rate * nights;
      const tax = Math.round(subtotal * taxRate) / 100;
      const total = subtotal + tax;

      if (sumNights) sumNights.textContent = String(nights);
      if (sumRate) sumRate.textContent = money(rate);
      if (sumSubtotal) sumSubtotal.textContent = money(subtotal);
      if (sumTax) sumTax.textContent = money(tax);
      if (sumTotal) sumTotal.textContent = money(total);
      if (taxLabel) taxLabel.textContent = "Tax (" + taxRate + "%)";
    }

    function syncDateBounds() {
      if (!checkIn || !checkOut) return;
      if (checkIn.value) {
        const next = new Date(checkIn.value + "T00:00:00");
        next.setDate(next.getDate() + 1);
        const min = next.toISOString().slice(0, 10);
        checkOut.min = min;
        if (!checkOut.value || checkOut.value < min) checkOut.value = min;
      }
      recompute();
    }

    async function reloadRooms() {
      if (!checkIn?.value || !checkOut?.value || !roomSelect) return;

      const previous = roomSelect.value;
      roomSelect.disabled = true;
      if (roomHelp) roomHelp.textContent = "Checking availability…";

      try {
        const url = `/Reservations/AvailableRooms?checkIn=${checkIn.value}&checkOut=${checkOut.value}` +
          (excludeId ? `&excludeId=${excludeId}` : "");
        const response = await fetch(url, { headers: { "Accept": "application/json" } });
        if (!response.ok) throw new Error("availability request failed");

        const rooms = await response.json();
        roomSelect.innerHTML = '<option value="">Select a room…</option>';
        rooms.forEach((room) => {
          const option = document.createElement("option");
          option.value = String(room.id);
          option.textContent = `${room.roomNumber} · ${room.typeName} · ${money(room.rate)}`;
          option.dataset.rate = room.rate;
          option.dataset.capacity = room.capacity;
          roomSelect.appendChild(option);
        });

        if ([...roomSelect.options].some((o) => o.value === previous)) {
          roomSelect.value = previous;
        } else if (rooms.length === 1) {
          roomSelect.value = String(rooms[0].id);
        }

        if (roomHelp) {
          roomHelp.textContent = rooms.length === 0
            ? "No rooms available for these dates — try different dates."
            : `${rooms.length} room${rooms.length === 1 ? "" : "s"} available for these dates.`;
        }
      } catch {
        if (roomHelp) roomHelp.textContent = "Could not check availability. Please refresh and try again.";
      } finally {
        roomSelect.disabled = false;
        recompute();
      }
    }

    checkIn?.addEventListener("change", () => {
      syncDateBounds();
      reloadRooms();
    });

    checkOut?.addEventListener("change", () => {
      recompute();
      reloadRooms();
    });

    roomSelect?.addEventListener("change", recompute);
    customerSelect?.addEventListener("change", () => {});

    if (form.dataset.initialRoom && roomSelect) {
      roomSelect.value = form.dataset.initialRoom;
    }

    syncDateBounds();
    recompute();
  }

  /* ---------- Self-service date chips ---------- */
  document.querySelectorAll("[data-today]").forEach((el) => {
    const now = new Date();
    el.textContent = now.toLocaleDateString("en-US", {
      weekday: "short", day: "2-digit", month: "short", year: "numeric"
    });
  });
})();
