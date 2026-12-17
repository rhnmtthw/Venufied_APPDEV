(() => {
  const dialog = document.querySelector("#confirm-action");
  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape") {
      const menu = document.querySelector("#primary-navigation.is-open");
      const toggle = document.querySelector("[data-menu-toggle]");
      if (menu && toggle) { menu.classList.remove("is-open"); toggle.setAttribute("aria-expanded", "false"); toggle.focus(); }
    }
  });
  let pending;
  const confirmed = new WeakSet();

  if (dialog instanceof HTMLDialogElement && dialog.showModal) {
    document.addEventListener("submit", (event) => {
      const form = event.target;
      if (!(form instanceof HTMLFormElement) || !form.dataset.confirm || confirmed.has(form)) return;

      event.preventDefault();
      event.stopImmediatePropagation();
      pending = { form, button: event.submitter };
      dialog.querySelector("#confirm-message").textContent = form.dataset.confirm;
      dialog.returnValue = "";
      dialog.showModal();
    }, true);

    dialog.addEventListener("close", () => {
      if (!pending) return;
      const { form, button } = pending;
      pending = undefined;
      button?.focus();
      if (dialog.returnValue !== "confirm") return;
      confirmed.add(form);
      try {
        form.requestSubmit(button ?? undefined);
      } finally {
        confirmed.delete(form);
      }
    });
  }
})();
