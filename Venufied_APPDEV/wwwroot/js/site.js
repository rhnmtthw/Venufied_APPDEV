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

  const photoViewer = document.querySelector("[data-venue-photo-viewer]");
  if (photoViewer instanceof HTMLDialogElement && photoViewer.showModal) {
    const viewerImage = photoViewer.querySelector(".venue-photo-viewer__image");
    let lastPhotoTrigger;

    document.addEventListener("click", (event) => {
      if (!(event.target instanceof Element)) return;
      const trigger = event.target.closest("[data-photo-viewer-trigger]");
      const thumbnail = trigger?.querySelector("img");
      if (!trigger || !thumbnail || !(viewerImage instanceof HTMLImageElement)) return;

      lastPhotoTrigger = trigger;
      viewerImage.src = thumbnail.currentSrc || thumbnail.src;
      viewerImage.alt = thumbnail.alt || trigger.getAttribute("aria-label") || "Venue photo";
      photoViewer.showModal();
    });

    photoViewer.addEventListener("click", (event) => {
      if (event.target === photoViewer) photoViewer.close();
    });

    photoViewer.addEventListener("close", () => {
      viewerImage?.removeAttribute("src");
      if (lastPhotoTrigger instanceof HTMLElement && lastPhotoTrigger.isConnected) lastPhotoTrigger.focus();
      lastPhotoTrigger = undefined;
    });
  }

  const sparkleCanvas = document.querySelector("[data-hero-sparkles]");
  const hero = sparkleCanvas?.closest(".v-home-hero");
  const canHover = window.matchMedia("(hover: hover) and (pointer: fine)").matches;
  const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

  if (sparkleCanvas instanceof HTMLCanvasElement && hero && canHover && !reducedMotion) {
    const context = sparkleCanvas.getContext("2d");
    if (context) {
      const spacing = 22;
      const radius = 66;
      let width = 0;
      let height = 0;
      let pointerX = -radius;
      let pointerY = -radius;
      let frame = 0;

      const resizeCanvas = () => {
        const bounds = hero.getBoundingClientRect();
        const scale = Math.min(window.devicePixelRatio || 1, 2);
        width = bounds.width;
        height = bounds.height;
        sparkleCanvas.width = Math.round(width * scale);
        sparkleCanvas.height = Math.round(height * scale);
        context.setTransform(scale, 0, 0, scale, 0, 0);
      };

      const drawStar = (x, y, size, brightness) => {
        context.beginPath();
        context.moveTo(x, y - size);
        context.quadraticCurveTo(x - size * .14, y - size * .14, x - size, y);
        context.quadraticCurveTo(x - size * .14, y + size * .14, x, y + size);
        context.quadraticCurveTo(x + size * .14, y + size * .14, x + size, y);
        context.quadraticCurveTo(x + size * .14, y - size * .14, x, y - size);
        context.closePath();
        context.fillStyle = `rgba(255, 222, 155, ${brightness})`;
        context.fill();
      };

      const paint = () => {
        frame = 0;
        context.clearRect(0, 0, width, height);
        const firstX = Math.max(0, Math.floor((pointerX - radius) / spacing) * spacing);
        const lastX = Math.min(width, pointerX + radius);
        const firstY = Math.max(0, Math.floor((pointerY - radius) / spacing) * spacing);
        const lastY = Math.min(height, pointerY + radius);

        for (let y = firstY; y <= lastY; y += spacing) {
          for (let x = firstX; x <= lastX; x += spacing) {
            const distance = Math.hypot(x - pointerX, y - pointerY);
            if (distance >= radius) continue;
            const closeness = 1 - distance / radius;
            drawStar(x, y, 1.2 + closeness * 3.3, .12 + closeness * .78);
          }
        }
      };

      const schedulePaint = () => {
        if (!frame) frame = window.requestAnimationFrame(paint);
      };

      resizeCanvas();
      const resizeObserver = new ResizeObserver(() => {
        resizeCanvas();
        schedulePaint();
      });
      resizeObserver.observe(hero);
      window.addEventListener("resize", resizeCanvas, { passive: true });

      hero.addEventListener("pointermove", (event) => {
        if (event.pointerType === "touch") return;
        const bounds = hero.getBoundingClientRect();
        pointerX = event.clientX - bounds.left;
        pointerY = event.clientY - bounds.top;
        sparkleCanvas.classList.add("is-active");
        schedulePaint();
      }, { passive: true });

      hero.addEventListener("pointerleave", () => {
        sparkleCanvas.classList.remove("is-active");
        pointerX = -radius;
        pointerY = -radius;
        schedulePaint();
      }, { passive: true });
    }
  }
})();
