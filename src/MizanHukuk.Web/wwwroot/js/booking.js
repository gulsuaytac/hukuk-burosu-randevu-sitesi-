// Randevu formunu zenginleştirir. Form JavaScript olmadan da çalışır (aşamalı geliştirme):
//  - gün düğmeleriyle o günün saatlerini gösterir,
//  - özet kutusunu anlık günceller,
//  - /api/availability'den başkasının aldığı saatleri periyodik olarak kapatır.
(() => {
  "use strict";

  const REFRESH_INTERVAL_MS = 60_000;
  const form = document.querySelector("[data-booking-form]");
  if (!form) return;

  const summaryField = (name) => document.querySelector(`[data-summary="${name}"]`);
  const liveError = form.querySelector("[data-live-error]");

  function setSummary(name, text) {
    const field = summaryField(name);
    field.textContent = text || "Seçilmedi";
    field.classList.toggle("is-empty", !text);
  }

  function showDay(isoDate) {
    form.querySelectorAll(".day").forEach((button) => button.setAttribute("aria-pressed", String(button.dataset.day === isoDate)));
    form.querySelectorAll("[data-day-group]").forEach((group) => group.classList.toggle("is-active", group.dataset.dayGroup === isoDate));
  }

  function updateSlotSummary() {
    const checked = form.querySelector('input[name="Input.Slot"]:checked');
    const group = checked?.closest("[data-day-group]");
    setSummary("date", group?.dataset.label);
    setSummary("time", checked?.dataset.timeRange);
  }

  function showLiveError(message) {
    liveError.textContent = message;
    liveError.hidden = !message;
  }

  form.addEventListener("click", (event) => {
    const dayButton = event.target.closest(".day:not([disabled])");
    if (dayButton) showDay(dayButton.dataset.day);
  });

  form.addEventListener("change", (event) => {
    const input = event.target;
    switch (input.dataset.summarySource) {
      case "area": setSummary("area", input.value); break;
      case "type": setSummary("type", input.dataset.label); break;
      case "slot": showLiveError(""); updateSlotSummary(); break;
    }
  });

  function applyAvailability(days) {
    for (const day of days) {
      const dayButton = form.querySelector(`.day[data-day="${day.date}"]`);
      const status = dayButton?.querySelector("[data-day-status]");
      if (dayButton && status && status.textContent !== "Tatil") {
        status.textContent = day.bookable ? "" : "Dolu";
        dayButton.disabled = !day.bookable;
      }
      for (const slot of day.slots) {
        const input = form.querySelector(`input[name="Input.Slot"][value="${slot.value}"]`);
        if (!input) continue;
        if (!slot.free && input.checked) {
          input.checked = false;
          updateSlotSummary();
          showLiveError("Seçtiğiniz saat az önce başka biri tarafından alındı. Lütfen başka bir saat seçin.");
        }
        input.disabled = !slot.free;
      }
    }
  }

  async function refreshAvailability() {
    try {
      const response = await fetch(form.dataset.availabilityUrl, { headers: { Accept: "application/json" } });
      if (response.ok) applyAvailability(await response.json());
    } catch {
      // Bağlantı yoksa sessizce geç; sunucu gönderimde zaten tekrar kontrol eder.
    }
  }

  // Sunucu bir alanı hatalı bulduysa o alanı ekranın ortasına getir ve imleci oraya taşı.
  // Chrome, adreste #randevu varken autofocus'u yok sayar ve yükleme bitince bölüm başına kaydırır;
  // bu yüzden odaklama, tarayıcının kendi kaydırmasından sonra (load olayında) yapılır.
  const invalidField = form.querySelector("[autofocus]");
  if (invalidField) {
    window.addEventListener("load", () => setTimeout(() => {
      invalidField.scrollIntoView({ block: "center", behavior: "instant" });
      invalidField.focus({ preventScroll: true });
    }));
  }

  setInterval(refreshAvailability, REFRESH_INTERVAL_MS);
  document.addEventListener("visibilitychange", () => { if (!document.hidden) refreshAvailability(); });
})();
