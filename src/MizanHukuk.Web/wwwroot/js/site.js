// Tüm formlar için bekleme durumu: gönderilen formun düğmesi devre dışı kalır ve "Gönderiliyor…" yazar.
// Böylece yavaş bağlantıda düğmeye iki kez basılıp aynı talep iki kez gönderilemez.
// Kullanım: <button type="submit" data-loading-text="Gönderiliyor…">
(() => {
  "use strict";

  document.addEventListener("submit", (event) => {
    const button = event.submitter ?? event.target.querySelector("[type=submit]");
    if (!button?.dataset.loadingText) return;

    // Düğme, form gönderildikten hemen sonra kilitlenir; önce kilitlenirse değeri gönderilmez.
    setTimeout(() => {
      button.dataset.originalText = button.textContent;
      button.textContent = button.dataset.loadingText;
      button.setAttribute("aria-busy", "true");
      button.disabled = true;
    });
  });

  // Tarayıcının "geri" düğmesiyle sayfaya dönülürse düğmeler yeniden kullanılabilir olsun.
  window.addEventListener("pageshow", () => {
    document.querySelectorAll("[aria-busy=true][data-original-text]").forEach((button) => {
      button.textContent = button.dataset.originalText;
      button.removeAttribute("aria-busy");
      button.disabled = false;
    });
  });
})();
