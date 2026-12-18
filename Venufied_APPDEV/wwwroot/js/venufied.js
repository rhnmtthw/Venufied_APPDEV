(() => {
  const reduceMotion = window.matchMedia?.("(prefers-reduced-motion: reduce)")?.matches ?? false;
  const pageProgress = document.querySelector("[data-page-progress]");
  const modalTriggers = new WeakMap();
  const wiredDialogs = new WeakSet();
  const submitButtonStates = new WeakMap();
  let modalBodyOverflow = null;
  let progressHideTimer = 0;

  const focusableElements = (container) => Array.from(
    container?.querySelectorAll('a[href], button:not(:disabled), input:not(:disabled), select:not(:disabled), textarea:not(:disabled), [tabindex]:not([tabindex="-1"])') ?? []
  ).filter((element) => element instanceof HTMLElement && element.getClientRects().length > 0);

  const startPageProgress = () => {
    if (!pageProgress) {
      return;
    }

    window.clearTimeout(progressHideTimer);
    pageProgress.classList.remove("is-complete");
    pageProgress.classList.add("is-active");
  };

  const finishPageProgress = () => {
    if (!pageProgress) {
      return;
    }

    pageProgress.classList.add("is-complete");
    window.clearTimeout(progressHideTimer);
    progressHideTimer = window.setTimeout(() => {
      pageProgress.classList.remove("is-active", "is-complete");
    }, 240);
  };

  document.addEventListener("click", (event) => {
    const target = event.target;
    if (!(target instanceof Element) || event.defaultPrevented || event.button !== 0 ||
        event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
      return;
    }

    const anchor = target.closest("a[href]");
    if (!(anchor instanceof HTMLAnchorElement) || anchor.target || anchor.hasAttribute("download")) {
      return;
    }

    const destination = new URL(anchor.href, window.location.href);
    if (destination.origin === window.location.origin &&
        (destination.pathname !== window.location.pathname || destination.search !== window.location.search)) {
      startPageProgress();
    }
  });

  document.addEventListener("submit", startPageProgress, true);
  window.addEventListener("pageshow", finishPageProgress);

  const menuToggle = document.querySelector("[data-menu-toggle]");
  const primaryNavigation = document.querySelector("#primary-navigation");

  const closeNavigation = (restoreFocus = false) => {
    if (!menuToggle || !primaryNavigation) {
      return;
    }

    menuToggle.setAttribute("aria-expanded", "false");
    primaryNavigation.classList.remove("is-open");
    if (restoreFocus) {
      menuToggle.focus();
    }
  };

  if (menuToggle && primaryNavigation) {
    menuToggle.addEventListener("click", () => {
      const isExpanded = menuToggle.getAttribute("aria-expanded") === "true";
      menuToggle.setAttribute("aria-expanded", String(!isExpanded));
      primaryNavigation.classList.toggle("is-open", !isExpanded);
      if (!isExpanded) {
        primaryNavigation.querySelector("a[href]")?.focus();
      }
    });

    primaryNavigation.addEventListener("click", (event) => {
      if (event.target instanceof Element && event.target.closest("a")) {
        closeNavigation();
      }
    });

    window.addEventListener("resize", () => {
      if (window.innerWidth >= 992) {
        closeNavigation();
      }
    });

    document.addEventListener("click", (event) => {
      const target = event.target;
      if (target instanceof Node && primaryNavigation.classList.contains("is-open") &&
          !primaryNavigation.contains(target) && !menuToggle.contains(target)) {
        closeNavigation();
      }
    });
    document.documentElement.classList.add("v-js-ready");
  }

  document.querySelectorAll("[data-otp-group]").forEach((group) => {
    const slots = Array.from(group.querySelectorAll("[data-otp-slot]"));
    const valueInput = group.parentElement?.querySelector("[data-otp-value]");
    if (!valueInput || slots.length === 0) {
      return;
    }

    const syncValue = () => {
      valueInput.value = slots.map((slot) => slot.value).join("");
    };

    slots.forEach((slot, index) => {
      slot.addEventListener("input", () => {
        const digits = slot.value.replace(/\D/g, "");
        if (digits.length > 1) {
          digits.slice(0, slots.length - index).split("").forEach((digit, offset) => {
            slots[index + offset].value = digit;
          });
        } else {
          slot.value = digits.slice(0, 1);
        }

        syncValue();
        if (slot.value && index < slots.length - 1) {
          (slots.slice(index + 1).find((candidate) => !candidate.value) ?? slots[index + 1]).focus();
        }
      });

      slot.addEventListener("keydown", (event) => {
        if (event.key === "Backspace" && !slot.value && index > 0) {
          slots[index - 1].value = "";
          syncValue();
          slots[index - 1].focus();
        } else if (event.key === "ArrowLeft" && index > 0) {
          slots[index - 1].focus();
        } else if (event.key === "ArrowRight" && index < slots.length - 1) {
          slots[index + 1].focus();
        }
      });
    });

    group.addEventListener("paste", (event) => {
      const target = event.target instanceof Element ? event.target.closest("[data-otp-slot]") : null;
      const startIndex = Math.max(0, slots.indexOf(target));
      const pastedDigits = (event.clipboardData?.getData("text") ?? "")
        .replace(/\D/g, "")
        .slice(0, slots.length - startIndex);
      if (!pastedDigits) {
        return;
      }

      event.preventDefault();
      pastedDigits.split("").forEach((digit, offset) => {
        slots[startIndex + offset].value = digit;
      });
      syncValue();
      slots[Math.min(startIndex + pastedDigits.length, slots.length - 1)].focus();
    });
  });

  document.documentElement.classList.add("v-js-ready");

  const header = document.querySelector(".v-header");
  const updateHeaderHeight = () => {
    if (!header) {
      return;
    }

    const headerHeight = `${header.getBoundingClientRect().height}px`;
    document.documentElement.style.setProperty("--vf-header-h", headerHeight);
    document.documentElement.style.setProperty("--v-sticky-header-offset", headerHeight);
  };

  let scrollFrame = 0;
  const updateHeaderShadow = () => {
    scrollFrame = 0;
    if (!header) {
      return;
    }

    header.classList.toggle("v-header--scrolled", window.scrollY > 0);
  };

  updateHeaderHeight();
  updateHeaderShadow();

  window.addEventListener("scroll", () => {
    if (!scrollFrame) {
      scrollFrame = window.requestAnimationFrame(updateHeaderShadow);
    }
  }, { passive: true });
  window.addEventListener("resize", updateHeaderHeight, { passive: true });

  const scrollRegions = Array.from(document.querySelectorAll("[data-v-scroll]"));
  const updateScrollRegion = (region) => {
    const axis = region.getAttribute("data-scroll-axis") ?? "both";
    const allowX = axis === "x" || axis === "both";
    const allowY = axis === "y" || axis === "both";
    const maxX = Math.max(0, region.scrollWidth - region.clientWidth);
    const maxY = Math.max(0, region.scrollHeight - region.clientHeight);
    const left = allowX && maxX > 1 && region.scrollLeft > 1;
    const right = allowX && maxX > 1 && region.scrollLeft < maxX - 1;
    const top = allowY && maxY > 1 && region.scrollTop > 1;
    const bottom = allowY && maxY > 1 && region.scrollTop < maxY - 1;

    region.dataset.scrollLeft = String(left);
    region.dataset.scrollRight = String(right);
    region.dataset.scrollTop = String(top);
    region.dataset.scrollBottom = String(bottom);
    region.dataset.scrollStart = String(allowY && maxY > 1 ? top : left);
    region.dataset.scrollEnd = String(allowY && maxY > 1 ? bottom : right);
  };

  let scrollMeasureFrame = 0;
  const scheduleScrollMeasure = () => {
    if (scrollMeasureFrame) {
      return;
    }
    scrollMeasureFrame = window.requestAnimationFrame(() => {
      scrollMeasureFrame = 0;
      scrollRegions.forEach(updateScrollRegion);
    });
  };

  scrollRegions.forEach((region) => {
    updateScrollRegion(region);
    region.addEventListener("scroll", scheduleScrollMeasure, { passive: true });
  });
  window.addEventListener("resize", scheduleScrollMeasure, { passive: true });

  if ("ResizeObserver" in window) {
    const scrollRegionObserver = new ResizeObserver(scheduleScrollMeasure);
    scrollRegions.forEach((region) => scrollRegionObserver.observe(region));
  }

  const userMenus = Array.from(document.querySelectorAll("[data-user-menu]"));
  userMenus.forEach((userMenu) => {
    const summary = userMenu.querySelector("summary");
    userMenu.addEventListener("toggle", () => {
      if (userMenu.open) {
        userMenus.filter((otherMenu) => otherMenu !== userMenu).forEach((otherMenu) => {
          otherMenu.open = false;
        });
      }
    });

    userMenu.addEventListener("keydown", (event) => {
      if (event.key === "Escape" && userMenu.open) {
        userMenu.open = false;
        summary?.focus();
        event.stopPropagation();
      }
    });
  });

  const sidebar = document.querySelector("[data-v-sidebar]");
  const sidebarToggle = document.querySelector("[data-sidebar-toggle]");

  if (sidebar && sidebarToggle) {
    const appShell = sidebar.closest(".v-app-shell");
    const tabletLayout = window.matchMedia("(max-width: 1099px)");
    const sidebarPreferenceKey = "venufied-sidebar-expanded";
    let warnedAboutSidebarStorage = false;

    const handleSidebarStorageError = (error) => {
      if (!(error instanceof DOMException) || !["SecurityError", "QuotaExceededError"].includes(error.name)) {
        throw error;
      }

      if (!warnedAboutSidebarStorage) {
        console.warn("Venufied could not access the saved sidebar preference.", error);
        warnedAboutSidebarStorage = true;
      }
    };

    const getSidebarPreference = () => {
      try {
        const preference = window.localStorage.getItem(sidebarPreferenceKey);
        return preference === "expanded" ? true : preference === "collapsed" ? false : null;
      } catch (error) {
        handleSidebarStorageError(error);
        return null;
      }
    };

    const saveSidebarPreference = (isExpanded) => {
      try {
        window.localStorage.setItem(sidebarPreferenceKey, isExpanded ? "expanded" : "collapsed");
      } catch (error) {
        handleSidebarStorageError(error);
      }
    };

    const setSidebarExpanded = (isExpanded, remember = false) => {
      const collapsed = !isExpanded && !tabletLayout.matches;
      sidebar.dataset.expanded = String(isExpanded);
      appShell?.classList.toggle("v-app-shell--sidebar-collapsed", collapsed);
      sidebarToggle.setAttribute("aria-expanded", String(isExpanded));

      const action = isExpanded ? "Collapse" : "Expand";
      sidebarToggle.setAttribute("aria-label", `${action} sidebar`);
      sidebarToggle.setAttribute("title", `${action} sidebar`);
      const label = sidebarToggle.querySelector("[data-sidebar-toggle-label]");
      if (label) {
        label.textContent = `${action} sidebar`;
      }

      if (remember && !tabletLayout.matches) {
        saveSidebarPreference(isExpanded);
      }
    };

    const syncSidebar = () => {
      const savedPreference = tabletLayout.matches ? null : getSidebarPreference();
      setSidebarExpanded(tabletLayout.matches ? true : savedPreference ?? true);
    };

    syncSidebar();
    tabletLayout.addEventListener("change", syncSidebar);

    sidebarToggle.addEventListener("click", () => {
      const isExpanded = sidebar.dataset.expanded === "true";
      setSidebarExpanded(!isExpanded, true);
    });

    sidebar.querySelectorAll("[data-sidebar-section-link]").forEach((link) => {
      link.addEventListener("click", (event) => {
        if (sidebar.dataset.expanded === "true" || !(link instanceof HTMLAnchorElement)) {
          return;
        }

        const target = document.querySelector(link.hash);
        if (!target) {
          return;
        }

        event.preventDefault();
        setSidebarExpanded(true, true);
        window.requestAnimationFrame(() => target.scrollIntoView({ block: "nearest" }));
      });
    });
  }

  const searchClearButtons = Array.from(document.querySelectorAll("[data-clear-search]"));
  searchClearButtons.forEach((clearButton) => {
    const wrapper = clearButton.closest(".v-input-wrap");
    const input = wrapper?.querySelector("input");
    if (!(clearButton instanceof HTMLButtonElement) || !(input instanceof HTMLInputElement)) {
      return;
    }

    const updateClearButton = () => {
      clearButton.hidden = input.value.length === 0;
    };
    updateClearButton();
    input.addEventListener("input", updateClearButton);
    clearButton.addEventListener("click", () => {
      input.value = "";
      input.dispatchEvent(new Event("input", { bubbles: true }));
      input.focus();
    });
  });

  const searchableSelects = Array.from(document.querySelectorAll("[data-searchable-select]"));
  searchableSelects.forEach((select) => {
    const input = select.querySelector('input[role="combobox"]');
    const dropdown = select.querySelector("[data-search-dropdown]");
    const listbox = select.querySelector('[role="listbox"]');
    if (!(input instanceof HTMLInputElement) || !(dropdown instanceof HTMLElement) ||
        !(listbox instanceof HTMLElement)) {
      return;
    }

    const options = Array.from(listbox.querySelectorAll('[role="option"]'))
      .filter((option) => option instanceof HTMLElement);
    if (options.length === 0) {
      return;
    }

    const visibleOptions = () => options.filter((option) => !option.hidden);
    let activeIndex = -1;

    const clearActiveOption = () => {
      options.forEach((option) => {
        option.classList.remove("is-active");
        option.setAttribute("aria-selected", "false");
      });
      input.removeAttribute("aria-activedescendant");
      activeIndex = -1;
    };

    const closeDropdown = () => {
      dropdown.hidden = true;
      input.setAttribute("aria-expanded", "false");
      clearActiveOption();
    };

    const updateOptions = (open = input === document.activeElement) => {
      const query = input.value.trim().toLocaleLowerCase();
      options.forEach((option) => {
        option.hidden = query.length > 0 && !option.textContent.trim().toLocaleLowerCase().includes(query);
      });
      clearActiveOption();

      const hasResults = visibleOptions().length > 0;
      dropdown.hidden = !open || !hasResults;
      input.setAttribute("aria-expanded", String(!dropdown.hidden));
    };

    const setActiveOption = (nextIndex) => {
      const matches = visibleOptions();
      if (matches.length === 0) {
        clearActiveOption();
        return;
      }

      activeIndex = (nextIndex + matches.length) % matches.length;
      const activeOption = matches[activeIndex];
      options.forEach((option) => {
        const isActive = option === activeOption;
        option.classList.toggle("is-active", isActive);
        option.setAttribute("aria-selected", String(isActive));
      });
      if (activeOption.id) {
        input.setAttribute("aria-activedescendant", activeOption.id);
      }
      activeOption.scrollIntoView({ block: "nearest" });
    };

    const selectOption = (option) => {
      input.value = option.textContent.trim();
      input.dispatchEvent(new Event("change", { bubbles: true }));
      closeDropdown();
    };

    input.removeAttribute("list");
    updateOptions(false);
    input.addEventListener("focus", () => updateOptions(true));
    input.addEventListener("input", () => updateOptions(true));
    input.addEventListener("keydown", (event) => {
      if (event.key === "ArrowDown" || event.key === "ArrowUp") {
        event.preventDefault();
        if (dropdown.hidden) {
          updateOptions(true);
        }
        const matches = visibleOptions();
        if (matches.length > 0) {
          const next = event.key === "ArrowDown" ? activeIndex + 1 : activeIndex - 1;
          setActiveOption(next < -1 ? matches.length - 1 : next);
        }
      } else if (event.key === "Enter" && !dropdown.hidden && activeIndex >= 0) {
        event.preventDefault();
        const match = visibleOptions()[activeIndex];
        if (match) {
          selectOption(match);
        }
      } else if (event.key === "Escape" && !dropdown.hidden) {
        event.preventDefault();
        closeDropdown();
      }
    });

    listbox.addEventListener("pointerdown", (event) => {
      if (event.target instanceof Element && event.target.closest('[role="option"]')) {
        event.preventDefault();
      }
    });
    listbox.addEventListener("click", (event) => {
      if (!(event.target instanceof Element)) {
        return;
      }
      const option = event.target.closest('[role="option"]');
      if (option instanceof HTMLElement && options.includes(option)) {
        selectOption(option);
        input.focus();
      }
    });

    select.addEventListener("focusout", (event) => {
      if (!(event.relatedTarget instanceof Node) || !select.contains(event.relatedTarget)) {
        closeDropdown();
      }
    });
    document.addEventListener("pointerdown", (event) => {
      if (event.target instanceof Node && !select.contains(event.target)) {
        closeDropdown();
      }
    });
  });

  const lockModalScroll = () => {
    if (modalBodyOverflow !== null) {
      return;
    }

    modalBodyOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
  };

  const unlockModalScroll = () => {
    if (document.querySelector("dialog[open]")) {
      return;
    }

    if (modalBodyOverflow !== null) {
      document.body.style.overflow = modalBodyOverflow;
      modalBodyOverflow = null;
    }
  };

  const prepareDialog = (dialog) => {
    if (wiredDialogs.has(dialog)) {
      return;
    }

    wiredDialogs.add(dialog);
    dialog.addEventListener("keydown", (event) => {
      if (event.key === "Escape") {
        event.preventDefault();
        dialog.close();
        return;
      }

      if (event.key !== "Tab") {
        return;
      }

      const focusable = focusableElements(dialog);
      if (focusable.length === 0) {
        event.preventDefault();
        dialog.focus();
        return;
      }

      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (event.shiftKey && (document.activeElement === first || !dialog.contains(document.activeElement))) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && (document.activeElement === last || !dialog.contains(document.activeElement))) {
        event.preventDefault();
        first.focus();
      }
    });

    dialog.addEventListener("close", () => {
      unlockModalScroll();
      const trigger = modalTriggers.get(dialog);
      if (trigger instanceof HTMLElement && trigger.isConnected) {
        window.requestAnimationFrame(() => trigger.focus());
      }
    });
  };

  const openDialog = (dialog, trigger) => {
    prepareDialog(dialog);
    modalTriggers.set(dialog, trigger);
    if (!dialog.open) {
      lockModalScroll();
      dialog.showModal();
    }
    focusableElements(dialog)[0]?.focus();
  };

  const toastTimers = new WeakMap();
  const toastTypes = {
    success: { title: "Success", role: "status", className: "v-toast--success", icon: "M5 12.5 9.2 17 19 7" },
    info: { title: "Information", role: "status", className: "v-toast--info", icon: "M12 11v6m0-10h.01M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0Z" },
    warning: { title: "Attention", role: "alert", className: "v-toast--warning", icon: "M12 3 2.8 20h18.4L12 3Zm0 6v5m0 3h.01" },
    error: { title: "Error", role: "alert", className: "v-toast--error", icon: "M12 8v5m0 3h.01M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0Z" }
  };

  const createToastIcon = (pathData) => {
    const icon = document.createElementNS("http://www.w3.org/2000/svg", "svg");
    icon.setAttribute("viewBox", "0 0 24 24");
    icon.setAttribute("width", "20");
    icon.setAttribute("height", "20");
    icon.setAttribute("fill", "none");
    icon.setAttribute("stroke", "currentColor");
    icon.setAttribute("stroke-width", "1.8");
    icon.setAttribute("stroke-linecap", "round");
    icon.setAttribute("stroke-linejoin", "round");
    icon.setAttribute("aria-hidden", "true");
    const path = document.createElementNS("http://www.w3.org/2000/svg", "path");
    path.setAttribute("d", pathData);
    icon.append(path);
    return icon;
  };

  window.venufiedToast = (type, message) => {
    const settings = toastTypes[type] ?? toastTypes.info;
    let region = document.querySelector("#venufied-toast-region");
    if (!region) {
      region = document.createElement("div");
      region.id = "venufied-toast-region";
      region.className = "v-toast-region";
      region.setAttribute("aria-live", "polite");
      region.setAttribute("aria-relevant", "additions");
      region.setAttribute("aria-label", "Notifications");
      document.body.append(region);
    }

    const toast = document.createElement("div");
    toast.className = `v-toast ${settings.className}`;
    toast.dataset.vToast = "";
    toast.setAttribute("role", settings.role);

    const icon = document.createElement("span");
    icon.className = "v-toast__icon";
    icon.append(createToastIcon(settings.icon));

    const content = document.createElement("div");
    content.className = "v-toast__content";
    const heading = document.createElement("strong");
    heading.textContent = settings.title;
    const body = document.createElement("p");
    body.textContent = String(message ?? "");
    content.append(heading, body);

    const close = document.createElement("button");
    close.className = "v-toast__close";
    close.type = "button";
    close.setAttribute("aria-label", "Dismiss notification");
    close.setAttribute("data-dismiss-toast", "");
    close.append(createToastIcon("M6 6l12 12M18 6 6 18"));

    const progress = document.createElement("span");
    progress.className = "v-toast__progress";
    progress.setAttribute("aria-hidden", "true");
    toast.append(icon, content, close, progress);
    region.append(toast);

    let remaining = 5000;
    let startedAt = 0;
    const pauseTimer = () => {
      const timer = toastTimers.get(toast);
      if (timer) {
        window.clearTimeout(timer);
        toastTimers.delete(toast);
        remaining = Math.max(0, remaining - (performance.now() - startedAt));
      }
      progress.style.animationPlayState = "paused";
    };
    const resumeTimer = () => {
      if (toast.matches(":hover") || toast.contains(document.activeElement)) {
        return;
      }
      if (remaining <= 0) {
        dismiss(toast);
        return;
      }
      progress.classList.remove("is-running");
      progress.style.animationDuration = `${remaining}ms`;
      void progress.offsetWidth;
      progress.style.animationPlayState = "running";
      progress.classList.add("is-running");
      startedAt = performance.now();
      toastTimers.set(toast, window.setTimeout(() => dismiss(toast), remaining));
    };

    toast.addEventListener("mouseenter", pauseTimer);
    toast.addEventListener("mouseleave", resumeTimer);
    toast.addEventListener("focusin", pauseTimer);
    toast.addEventListener("focusout", (event) => {
      if (!(event.relatedTarget instanceof Node) || !toast.contains(event.relatedTarget)) {
        resumeTimer();
      }
    });
    resumeTimer();
    return toast;
  };

  const dismiss = (element) => {
    const timer = toastTimers.get(element);
    if (timer) {
      window.clearTimeout(timer);
      toastTimers.delete(element);
    }
    if (reduceMotion) {
      element.remove();
      return;
    }

    element.classList.add("is-dismissing");
    const removeElement = () => element.remove();
    element.addEventListener("transitionend", removeElement, { once: true });
    window.setTimeout(removeElement, 300);
  };

  document.addEventListener("click", (event) => {
    const target = event.target;
    if (!(target instanceof Element)) {
      return;
    }

    const toastDemo = target.closest("[data-toast-demo]");
    if (toastDemo) {
      window.venufiedToast(toastDemo.getAttribute("data-toast-demo") ?? "info", toastDemo.getAttribute("data-toast-message") ?? "");
      return;
    }

    const toggle = target.closest("[data-password-toggle]");
    const field = toggle?.closest(".v-password-field");
    const input = field?.querySelector("input");
    if (!(toggle instanceof HTMLButtonElement) || !(input instanceof HTMLInputElement)) {
      return;
    }

    const showPassword = input.type === "password";
    input.type = showPassword ? "text" : "password";
    toggle.setAttribute("aria-pressed", String(showPassword));
    toggle.setAttribute("aria-label", showPassword ? "Hide password" : "Show password");
    const showIcon = toggle.querySelector("[data-password-icon-show]");
    const hideIcon = toggle.querySelector("[data-password-icon-hide]");
    if (showIcon instanceof HTMLElement) {
      showIcon.hidden = showPassword;
    }
    if (hideIcon instanceof HTMLElement) {
      hideIcon.hidden = !showPassword;
    }
  });

  const setActiveTab = (tab, moveFocus = false) => {
    const tabList = tab.closest('[role="tablist"]');
    if (!tabList) {
      return;
    }

    const tabs = Array.from(tabList.querySelectorAll('[role="tab"]'));
    const tabSet = tabList.closest("[data-tabs]");
    tabs.forEach((item) => {
      const active = item === tab;
      item.setAttribute("aria-selected", String(active));
      item.tabIndex = active ? 0 : -1;

      const panelId = item.getAttribute("aria-controls");
      const panel = panelId ? document.getElementById(panelId) : null;
      if (panel) {
        panel.hidden = !active;
      }
    });

    if (moveFocus) {
      tab.focus();
    }
    tabSet?.setAttribute("data-active-tab", tab.id);
    window.requestAnimationFrame(() => {
      const scrollContainer = tabList.closest(".v-tabs__scroll") ?? tabList;
      const containerBounds = scrollContainer.getBoundingClientRect();
      const tabBounds = tab.getBoundingClientRect();
      if (scrollContainer !== tabList) {
        if (tabBounds.left < containerBounds.left) {
          scrollContainer.scrollLeft -= containerBounds.left - tabBounds.left;
        } else if (tabBounds.right > containerBounds.right) {
          scrollContainer.scrollLeft += tabBounds.right - containerBounds.right;
        }
      }
      const tabListBounds = tabList.getBoundingClientRect();
      const updatedTabBounds = tab.getBoundingClientRect();
      const scrollOffset = scrollContainer.scrollLeft;
      tabList.style.setProperty("--v-tab-indicator-width", `${updatedTabBounds.width}px`);
      tabList.style.setProperty("--v-tab-indicator-x", `${updatedTabBounds.left - tabListBounds.left + scrollOffset}px`);
    });
  };

  const updateTabIndicators = () => {
    document.querySelectorAll('[role="tablist"]').forEach((tabList) => {
      const activeTab = tabList.querySelector('[role="tab"][aria-selected="true"]');
      if (activeTab instanceof HTMLElement) {
        const scrollContainer = tabList.closest(".v-tabs__scroll") ?? tabList;
        const tabListBounds = tabList.getBoundingClientRect();
        const tabBounds = activeTab.getBoundingClientRect();
        tabList.style.setProperty("--v-tab-indicator-width", `${tabBounds.width}px`);
        tabList.style.setProperty("--v-tab-indicator-x", `${tabBounds.left - tabListBounds.left + scrollContainer.scrollLeft}px`);
      }
    });
  };

  window.addEventListener("resize", updateTabIndicators);

  document.querySelectorAll("[data-tabs]").forEach((tabSet) => {
    const tabs = Array.from(tabSet.querySelectorAll('[role="tab"]'));
    if (tabs.length === 0) {
      return;
    }

    const initiallySelected = tabs.find((tab) => tab.getAttribute("aria-selected") === "true") ?? tabs[0];
    setActiveTab(initiallySelected);
  });

  document.addEventListener("click", (event) => {
    const target = event.target;
    if (!(target instanceof Element)) {
      return;
    }

    const dismissButton = target.closest("[data-dismiss-alert]");
    if (dismissButton) {
      const alert = dismissButton.closest("[data-v-alert]");
      if (alert) {
        dismiss(alert);
      }
      return;
    }

    const dismissToast = target.closest("[data-dismiss-toast]");
    if (dismissToast) {
      const toast = dismissToast.closest("[data-v-toast]");
      if (toast) {
        dismiss(toast);
      }
      return;
    }

    const closeButton = target.closest("[data-modal-close]");
    if (closeButton) {
      closeButton.closest("dialog")?.close();
      return;
    }

    const confirmButton = target.closest("[data-confirm-trigger]");
    if (confirmButton) {
      const modalSelector = confirmButton.getAttribute("data-confirm-target");
      const modal = modalSelector ? document.querySelector(modalSelector) : null;

      if (typeof HTMLDialogElement !== "undefined" && modal instanceof HTMLDialogElement) {
        const message = confirmButton.getAttribute("data-confirm-message");
        const messageTarget = modal.querySelector("[data-confirm-message]");
        if (message && messageTarget) {
          messageTarget.textContent = message;
        }

        modal.dataset.confirmForm = confirmButton.getAttribute("data-confirm-form") ?? "";
        openDialog(modal, confirmButton);
      }
      return;
    }

    const modalConfirmButton = target.closest("[data-confirm-submit]");
    if (modalConfirmButton) {
      const modal = modalConfirmButton.closest("dialog");
      const formId = modal?.dataset.confirmForm;
      const form = formId ? document.getElementById(formId) : null;

      if (form instanceof HTMLFormElement) {
        form.requestSubmit();
      }

      modal?.close();
      return;
    }

    if (typeof HTMLDialogElement !== "undefined" && target instanceof HTMLDialogElement && target.hasAttribute("data-v-modal")) {
      target.close();
    }
  });

  document.addEventListener("click", (event) => {
    const target = event.target;
    if (!(target instanceof Node)) {
      return;
    }

    userMenus.forEach((userMenu) => {
      if (userMenu.open && !userMenu.contains(target)) {
        userMenu.open = false;
      }
    });
  });

  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape" && primaryNavigation?.classList.contains("is-open")) {
      closeNavigation(true);
    }

    if (event.key === "Tab" && menuToggle?.getAttribute("aria-expanded") === "true" && primaryNavigation) {
      const focusable = focusableElements(primaryNavigation);
      if (focusable.length === 0) {
        event.preventDefault();
        menuToggle.focus();
      } else {
        const first = focusable[0];
        const last = focusable[focusable.length - 1];
        if (event.shiftKey && (document.activeElement === first || !primaryNavigation.contains(document.activeElement))) {
          event.preventDefault();
          last.focus();
        } else if (!event.shiftKey && (document.activeElement === last || !primaryNavigation.contains(document.activeElement))) {
          event.preventDefault();
          first.focus();
        }
      }
    }

    if (event.key === "Escape") {
      userMenus.forEach((userMenu) => {
        if (userMenu.open) {
          userMenu.open = false;
          userMenu.querySelector("summary")?.focus();
        }
      });
    }

    if (!["ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown", "Home", "End"].includes(event.key)) {
      return;
    }

    const activeTab = event.target instanceof Element ? event.target.closest('[role="tab"]') : null;
    if (!activeTab) {
      return;
    }

    const tabList = activeTab.closest('[role="tablist"]');
    const tabs = tabList ? Array.from(tabList.querySelectorAll('[role="tab"]')) : [];
    if (tabs.length === 0) {
      return;
    }

    let nextIndex = tabs.indexOf(activeTab);
    if (event.key === "Home") {
      nextIndex = 0;
    } else if (event.key === "End") {
      nextIndex = tabs.length - 1;
    } else if (event.key === "ArrowRight" || event.key === "ArrowDown") {
      nextIndex = (nextIndex + 1) % tabs.length;
    } else {
      nextIndex = (nextIndex - 1 + tabs.length) % tabs.length;
    }

    event.preventDefault();
    setActiveTab(tabs[nextIndex], true);
  });

  document.addEventListener("click", (event) => {
    const target = event.target;
    if (!(target instanceof Element)) {
      return;
    }

    const loadingDemo = target.closest("[data-loading-demo]");
    if (loadingDemo instanceof HTMLButtonElement && !loadingDemo.disabled) {
      const originalLabel = loadingDemo.innerHTML;
      const originalWidth = loadingDemo.style.width;
      loadingDemo.style.width = `${loadingDemo.getBoundingClientRect().width}px`;
      loadingDemo.classList.add("v-button--loading");
      loadingDemo.setAttribute("aria-busy", "true");
      loadingDemo.disabled = true;
      window.setTimeout(() => {
        loadingDemo.innerHTML = originalLabel;
        loadingDemo.style.width = originalWidth;
        loadingDemo.classList.remove("v-button--loading");
        loadingDemo.removeAttribute("aria-busy");
        loadingDemo.disabled = false;
      }, 1200);
      return;
    }

    const clickedTab = target.closest('[role="tab"]');
    if (clickedTab) {
      setActiveTab(clickedTab);
    }
  });

  const formRestoreTimers = new WeakMap();
  const restoreSubmittingForm = (form) => {
    const timer = formRestoreTimers.get(form);
    if (timer) {
      window.clearTimeout(timer);
      formRestoreTimers.delete(form);
    }

    const button = form.querySelector("[data-v-submit-loading]");
    if (button instanceof HTMLButtonElement) {
      const state = submitButtonStates.get(button);
      if (state) {
        button.disabled = state.disabled;
        button.style.width = state.width;
        if (state.ariaBusy === null) {
          button.removeAttribute("aria-busy");
        } else {
          button.setAttribute("aria-busy", state.ariaBusy);
        }
        if (!state.wasLoading) {
          button.classList.remove("v-button--loading");
        }
        button.removeAttribute("data-v-submit-loading");
        submitButtonStates.delete(button);
      }
    }

    const submitProgress = form.querySelector("[data-submit-progress]");
    if (submitProgress instanceof HTMLElement) {
      submitProgress.hidden = true;
    }

    form.dataset.vSubmitting = "false";
  };

  document.addEventListener("submit", (event) => {
    const form = event.target;
    if (!(form instanceof HTMLFormElement)) {
      return;
    }
    if (event.defaultPrevented || form.method === "dialog") return;
    if (form.dataset.vSubmitting === "true") {
      event.preventDefault();
      event.stopImmediatePropagation();
      return;
    }

    const submitter = event.submitter instanceof HTMLButtonElement
      ? event.submitter
      : form.querySelector('button[type="submit"], button:not([type])');
    if (!(submitter instanceof HTMLButtonElement)) {
      return;
    }

    const submitProgress = form.querySelector("[data-submit-progress]");
    if (submitProgress instanceof HTMLElement) {
      submitProgress.hidden = false;
    }

    const state = {
      disabled: submitter.disabled,
      width: submitter.style.width,
      ariaBusy: submitter.getAttribute("aria-busy"),
      wasLoading: submitter.classList.contains("v-button--loading")
    };
    submitButtonStates.set(submitter, state);
    submitter.style.width = `${submitter.getBoundingClientRect().width}px`;
    submitter.classList.add("v-button--loading");
    submitter.setAttribute("aria-busy", "true");
    submitter.disabled = true;
    submitter.dataset.vSubmitLoading = "";
    form.dataset.vSubmitting = "true";
    formRestoreTimers.set(form, window.setTimeout(() => {
      restoreSubmittingForm(form);
      finishPageProgress();
    }, 15000));
  });

  document.addEventListener("submit", (event) => {
    const form = event.target;
    if (!(form instanceof HTMLFormElement) || !form.hasAttribute("data-loading-demo-form")) {
      return;
    }

    event.preventDefault();
    window.setTimeout(() => {
      restoreSubmittingForm(form);
      finishPageProgress();
    }, 1200);
  });

  window.addEventListener("pageshow", () => {
    document.querySelectorAll('form[data-v-submitting="true"]').forEach((form) => {
      if (form instanceof HTMLFormElement) {
        restoreSubmittingForm(form);
      }
    });
  });

  document.addEventListener("invalid", (event) => {
    const control = event.target;
    if (!(control instanceof HTMLElement)) {
      return;
    }
    const field = control.closest(".v-field, .v-file-dropzone");
    if (!field) {
      return;
    }
    field.classList.remove("is-invalid-pulse");
    void field.offsetWidth;
    field.classList.add("is-invalid-pulse");
    window.setTimeout(() => field.classList.remove("is-invalid-pulse"), 240);
  }, true);

  document.querySelectorAll("[data-file-dropzone]").forEach((dropzone) => {
    const input = dropzone.querySelector('input[type="file"]');
    const filename = dropzone.querySelector("[data-file-name]");
    const error = dropzone.querySelector("[data-file-error]");
    const errorWrapper = dropzone.querySelector("[data-file-error-wrapper]");
    if (!(input instanceof HTMLInputElement) || input.type !== "file") {
      return;
    }

    const validateSelectedFile = () => {
      const file = input.files?.[0];
      if (!file) {
        if (filename) {
          filename.textContent = "";
        }
        return;
      }

      const isPdf = file.name.toLowerCase().endsWith(".pdf");
      if (!isPdf) {
        input.value = "";
        input.setAttribute("aria-invalid", "true");
        dropzone.classList.add("is-invalid");
        if (filename) {
          filename.textContent = "";
        }
        if (error) {
          error.textContent = "Select a PDF file to continue.";
        }
        errorWrapper?.classList.add("is-visible");
        return;
      }

      input.removeAttribute("aria-invalid");
      dropzone.classList.remove("is-invalid");
      if (error) {
        error.textContent = "";
      }
      errorWrapper?.classList.remove("is-visible");
      if (filename) {
        filename.textContent = file.name;
      }
    };

    input.addEventListener("change", validateSelectedFile);
    ["dragenter", "dragover"].forEach((eventName) => {
      dropzone.addEventListener(eventName, (event) => {
        event.preventDefault();
        dropzone.classList.add("is-dragging");
      });
    });
    ["dragleave", "drop"].forEach((eventName) => {
      dropzone.addEventListener(eventName, (event) => {
        event.preventDefault();
        if (!dropzone.contains(event.relatedTarget)) {
          dropzone.classList.remove("is-dragging");
        }
      });
    });
    dropzone.addEventListener("drop", (event) => {
      const transfer = event.dataTransfer;
      const file = transfer?.files?.[0];
      if (!file) {
        return;
      }
      if (typeof DataTransfer !== "undefined") {
        const files = new DataTransfer();
        files.items.add(file);
        input.files = files.files;
        input.dispatchEvent(new Event("change", { bubbles: true }));
      } else {
        input.value = "";
        input.setAttribute("aria-invalid", "true");
        dropzone.classList.add("is-invalid");
        if (error) {
          error.textContent = "Use the file picker to select a PDF.";
        }
        errorWrapper?.classList.add("is-visible");
      }
    });
  });

  const bookingFilterButtons = Array.from(document.querySelectorAll("[data-booking-filter]"));
  if (bookingFilterButtons.length > 0) {
    const bookingRows = Array.from(document.querySelectorAll("[data-booking-row]"));
    const bookingCount = document.querySelector("[data-booking-count]");
    const bookingTable = document.querySelector("[data-booking-table]");
    const bookingEmpty = document.querySelector("[data-booking-empty]");

    bookingFilterButtons.forEach((button) => {
      button.addEventListener("click", () => {
        const filter = button.getAttribute("data-booking-filter") ?? "all";
        bookingFilterButtons.forEach((item) => {
          item.setAttribute("aria-pressed", String(item === button));
        });

        let visibleCount = 0;
        bookingRows.forEach((row) => {
          const matches = filter === "all" || row.getAttribute("data-booking-status") === filter;
          row.hidden = !matches;
          if (matches) {
            visibleCount += 1;
          }
        });

        if (bookingCount) {
          bookingCount.textContent = String(visibleCount);
        }
        if (bookingTable instanceof HTMLElement) {
          bookingTable.hidden = visibleCount === 0;
        }
        if (bookingEmpty instanceof HTMLElement) {
          bookingEmpty.hidden = visibleCount > 0;
        }
      });
    });
  }

  document.querySelectorAll("[data-venue-filter]").forEach((section) => {
    const searchInput = section.querySelector("[data-venue-search]");
    const categorySelect = section.querySelector("[data-venue-category]");
    const applyButton = section.querySelector("[data-venue-apply]");
    const cards = Array.from(section.querySelectorAll("[data-venue-card]"));
    const countElement = section.querySelector("[data-venue-count]");
    const grid = section.querySelector("[data-venue-grid]");
    const emptyState = section.querySelector("[data-venue-empty]");

    const filterVenues = () => {
      const query = searchInput instanceof HTMLInputElement ? searchInput.value.trim().toLowerCase() : "";
      const category = categorySelect instanceof HTMLSelectElement ? categorySelect.value.trim() : "";
      let visibleCount = 0;

      cards.forEach((card) => {
        const name = (card.getAttribute("data-venue-name") ?? "").toLowerCase();
        const location = (card.getAttribute("data-venue-location") ?? "").toLowerCase();
        const cardCategory = card.getAttribute("data-venue-category-value") ?? "";
        const matchesQuery = !query || name.includes(query) || location.includes(query);
        const matchesCategory = !category || cardCategory === category;
        const matches = matchesQuery && matchesCategory;
        card.hidden = !matches;
        if (matches) {
          visibleCount += 1;
        }
      });

      if (countElement) {
        countElement.textContent = String(visibleCount);
      }
      if (grid instanceof HTMLElement) {
        grid.hidden = visibleCount === 0;
      }
      if (emptyState instanceof HTMLElement) {
        emptyState.hidden = visibleCount > 0;
      }
    };

    searchInput?.addEventListener("input", filterVenues);
    categorySelect?.addEventListener("change", filterVenues);
    applyButton?.addEventListener("click", filterVenues);
  });

  const statNumbers = Array.from(document.querySelectorAll("[data-count-up]"));
  const countUp = (element) => {
    if (element.dataset.countStarted === "true" || reduceMotion) {
      return;
    }
    const original = element.getAttribute("data-count-up") ?? "";
    const parts = original.match(/^([^0-9-]*)(-?[\d,]+(?:\.\d+)?)(.*)$/);
    if (!parts) {
      return;
    }
    element.dataset.countStarted = "true";
    const prefix = parts[1];
    const target = Number(parts[2].replace(/,/g, ""));
    if (!Number.isFinite(target)) {
      delete element.dataset.countStarted;
      return;
    }
    const suffix = parts[3];
    const decimalPlaces = parts[2].split(".")[1]?.length ?? 0;
    const integerWidth = parts[2].replace(/[-,]/g, "").split(".")[0].length;
    const useGrouping = parts[2].includes(",");
    const started = performance.now();
    const duration = 240;

    const frame = (now) => {
      const progress = Math.min(1, (now - started) / duration);
      const eased = 1 - Math.pow(1 - progress, 3);
      const value = target * eased;
      const display = useGrouping
        ? new Intl.NumberFormat(undefined, { useGrouping: true, minimumFractionDigits: decimalPlaces, maximumFractionDigits: decimalPlaces }).format(value)
        : (() => {
            const [integer, decimal] = value.toFixed(decimalPlaces).split(".");
            const padded = integer.replace("-", "").padStart(integerWidth, "0");
            return `${integer.startsWith("-") ? "-" : ""}${padded}${decimal === undefined ? "" : `.${decimal}`}`;
          })();
      element.textContent = `${prefix}${display}${suffix}`;
      if (progress < 1) {
        window.requestAnimationFrame(frame);
      }
    };

    element.textContent = `${prefix}${"0".padStart(integerWidth, "0")}${decimalPlaces ? `.${"0".repeat(decimalPlaces)}` : ""}${suffix}`;
    window.requestAnimationFrame(frame);
  };

  if ("IntersectionObserver" in window && !reduceMotion) {
    const countObserver = new IntersectionObserver((entries, currentObserver) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          countUp(entry.target);
          currentObserver.unobserve(entry.target);
        }
      });
    }, { threshold: 0.2 });
    statNumbers.forEach((element) => countObserver.observe(element));
  }

  const revealElements = Array.from(document.querySelectorAll("[data-reveal]"));
  revealElements.forEach((element) => {
    element.classList.add("vf-reveal");
    const delay = element.getAttribute("data-reveal-delay");
    if (delay && ["1", "2", "3"].includes(delay)) {
      element.classList.add(`vf-reveal--delay-${delay}`);
    }
  });

  if ("IntersectionObserver" in window && !reduceMotion) {
    document.documentElement.classList.add("v-reveal-ready");
    const observer = new IntersectionObserver((entries, currentObserver) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          entry.target.classList.add("is-visible");
          currentObserver.unobserve(entry.target);
        }
      });
    }, { rootMargin: "0px 0px -40px 0px", threshold: 0.05 });

    window.requestAnimationFrame(() => {
      revealElements.forEach((element) => {
        if (element.getBoundingClientRect().top < window.innerHeight) {
          element.classList.add("is-visible");
        } else {
          observer.observe(element);
        }
      });
    });
  } else {
    revealElements.forEach((element) => element.classList.add("is-visible"));
  }
})();
