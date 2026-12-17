(() => {
  const menu = document.querySelector("[data-notifications]");
  if (!menu) return;
  const summary = menu.querySelector("summary");
  const badge = menu.querySelector("[data-unread-count]");
  const label = menu.querySelector("[data-notification-label]");
  const status = menu.querySelector("[data-notifications-status]");
  const list = menu.querySelector("[data-notifications-list]");
  const token = menu.querySelector('input[name="__RequestVerificationToken"]').value;
  const markAll = menu.querySelector("[data-read-all]");

  const mark = async (url, id) => {
    const target = new URL(url, location.href);
    if (id) target.searchParams.set("id", id);
    const response = await fetch(target, { method: "POST", headers: { RequestVerificationToken: token } });
    if (!response.ok) throw new Error("Unable to update notifications");
    await refresh();
  };
  const refresh = async () => {
    try {
      const response = await fetch(menu.dataset.latestUrl, { headers: { Accept: "application/json" } });
      if (!response.ok) throw new Error("Unable to load notifications");
      const data = await response.json();
      const count = data.unreadCount;
      badge.hidden = count === 0;
      badge.textContent = count > 99 ? "99+" : String(count);
      label.textContent = count + (count === 1 ? " unread notification" : " unread notifications");
      summary.setAttribute("aria-label", label.textContent);
      list.replaceChildren();
      markAll.hidden = count === 0;
      status.hidden = data.items.length > 0;
      status.textContent = "You’re all caught up.";
      data.items.forEach(item => {
        const row = document.createElement("li");
        row.className = "v-notifications__item" + (item.isRead ? "" : " is-unread");
        const title = document.createElement("strong");
        title.textContent = (item.isRead ? "" : "Unread · ") + item.title;
        const message = document.createElement("p");
        message.textContent = item.message;
        const time = document.createElement("time");
        const timestamp = new Date(item.createdAtUtc.endsWith("Z") ? item.createdAtUtc : item.createdAtUtc + "Z");
        if (!Number.isNaN(timestamp.valueOf())) {
          time.dateTime = timestamp.toISOString();
          const minutes = Math.round((timestamp.valueOf() - Date.now()) / 60000);
          const relative = new Intl.RelativeTimeFormat("en", { numeric: "auto" });
          time.textContent = Math.abs(minutes) < 60 ? relative.format(minutes, "minute")
            : Math.abs(minutes) < 1440 ? relative.format(Math.round(minutes / 60), "hour")
            : relative.format(Math.round(minutes / 1440), "day");
          time.title = new Intl.DateTimeFormat("en-PH", { dateStyle: "medium", timeStyle: "short" }).format(timestamp);
        }
        row.append(title, message, time);
        if (item.linkUrl) {
          const url = new URL(item.linkUrl, location.origin);
          if (url.origin === location.origin && ["http:", "https:"].includes(url.protocol)) {
            const link = document.createElement("a");
            link.href = url.href;
            link.textContent = "View details";
            row.append(link);
          }
        }
        if (!item.isRead) {
          const button = document.createElement("button");
          button.type = "button";
          button.textContent = "Mark as read";
          button.addEventListener("click", () => mark(menu.dataset.readUrl, item.id).catch(showError));
          row.append(button);
        }
        list.append(row);
      });
    } catch {
      showError();
    }
  };
  const showError = () => { status.hidden = false; status.textContent = "Could not update notifications. Try again."; };
  markAll.addEventListener("click", () => mark(menu.dataset.readAllUrl).catch(showError));
  menu.addEventListener("toggle", () => { if (menu.open) refresh(); });
  refresh();
})();
