(() => {
  const page = document.querySelector("[data-campus-calendar]");
  if (!page) return;
  const grid = page.querySelector("[data-calendar-grid]");
  const status = page.querySelector("[data-calendar-status]");
  const retry = page.querySelector("[data-calendar-retry]");
  const filter = page.querySelector("#calendar-venue");
  const filterStatus = page.querySelector("#calendar-filter-status");
  const dialog = page.querySelector("[data-calendar-dialog]");
  const list = page.querySelector("[data-calendar-list]");

  if (!window.FullCalendar?.Calendar) {
    status.hidden = false;
    status.textContent = "The interactive calendar could not load. You can still browse university events below.";
    return;
  }
  const compact = window.matchMedia("(max-width: 680px)");
  const styles = getComputedStyle(page);
  const categories = {
    ApprovedBooking: { label: "Approved booking", color: styles.getPropertyValue("--v-success").trim() },
    Holiday: { label: "Holiday", color: styles.getPropertyValue("--v-error").trim() },
    UniversityEvent: { label: "University event", color: styles.getPropertyValue("--v-info").trim() }
  };
  const dateTime = new Intl.DateTimeFormat("en-PH", { dateStyle: "medium", timeStyle: "short" });
  let eventOpener;

  const showEvent = (event, opener) => {
    eventOpener = opener;
    const set = (name, text) => { dialog.querySelector("[data-event-" + name + "]").textContent = text ?? ""; };
    set("category", categories[event.extendedProps.category]?.label);
    set("title", event.title);
    set("venue", event.extendedProps.venueName);
    set("start", event.start ? dateTime.format(event.start) : "");
    set("end", event.end ? dateTime.format(event.end) : "");
    set("description", event.extendedProps.description);
    if (!dialog.open) dialog.showModal();
  };
  dialog.addEventListener("close", () => eventOpener?.focus());

  const calendar = new FullCalendar.Calendar(grid, {
    initialView: compact.matches ? "listWeek" : "dayGridMonth",
    headerToolbar: { start: "prev,next today", center: "title", end: "dayGridMonth,timeGridWeek,listWeek" },
    buttonText: { today: "Today", month: "Month", week: "Week", list: "List" },
    height: "auto",
    dayMaxEvents: true,
    displayEventEnd: true,
    noEventsText: "No events in this date range.",
    events: async (range) => {
      const url = new URL(page.dataset.eventsUrl, location.href);
      url.searchParams.set("start", range.startStr.slice(0, 10));
      url.searchParams.set("end", range.endStr.slice(0, 10));
      if (filter.value) url.searchParams.set("venueId", filter.value);
      const response = await fetch(url, { headers: { Accept: "application/json" } });
      if (!response.ok) throw new Error("Unable to load events");
      const events = await response.json();
      return events.map((event) => ({ ...event, color: categories[event.category]?.color ?? event.color }));
    },
    loading: (loading) => {
      grid.setAttribute("aria-busy", String(loading));
      if (loading) {
        status.hidden = false;
        status.textContent = "Loading events…";
        retry.hidden = true;
      } else if (retry.hidden) {
        status.hidden = true;
      }
    },
    eventSourceFailure: () => {
      status.hidden = false;
      status.textContent = "Events could not load. Try again.";
      retry.hidden = false;
    },
    dayCellDidMount: ({ el, isToday }) => {
      if (isToday) {
        const day = el.querySelector(".fc-daygrid-day-number");
        if (day) day.setAttribute("aria-label", "Today, " + day.textContent);
      }
    },
    eventContent: ({ event, timeText }) => {
      const content = document.createElement("span");
      content.className = "v-calendar-event-label";
      if (timeText) {
        const time = document.createElement("span");
        time.className = "v-calendar-event-label__time";
        time.textContent = timeText;
        content.append(time);
      }
      const title = document.createElement("span");
      title.className = "v-calendar-event-label__title";
      title.textContent = event.title;
      content.append(title);
      return { domNodes: [content] };
    },
    eventClick: ({ event, el }) => showEvent(event, el),
    eventDidMount: ({ event, el }) => {
      el.tabIndex = 0;
      el.setAttribute("role", "button");
      el.addEventListener("keydown", (key) => {
        if (key.key === "Enter" || key.key === " ") {
          key.preventDefault();
          showEvent(event, el);
        }
      });
    }
  });

  calendar.render();
  list.open = false;
  filter.addEventListener("change", () => calendar.refetchEvents());
  retry.addEventListener("click", () => calendar.refetchEvents());

  fetch(page.dataset.venuesUrl)
    .then((response) => {
      if (!response.ok) throw new Error("Unable to load venues");
      return response.text();
    })
    .then((html) => {
      const directory = new DOMParser().parseFromString(html, "text/html");
      directory.querySelectorAll("[data-calendar-venue-id]").forEach((venue) => {
        filter.add(new Option(venue.dataset.calendarVenueName, venue.dataset.calendarVenueId));
      });
      filter.disabled = false;
    })
    .catch(() => { filterStatus.textContent = "The venue filter is unavailable. Showing all venues."; });
})();
