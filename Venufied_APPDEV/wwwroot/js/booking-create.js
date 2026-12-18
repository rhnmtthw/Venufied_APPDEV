(() => {
 const form = document.querySelector("[data-booking-create]"); if (!form) return;
 const file = form.querySelector("#endorsementPdf"), zone = form.querySelector("[data-pdf-zone]"), feedback = form.querySelector("#pdf-feedback");
 if (file) {
 function checkFile() { const selected = file.files[0]; file.setCustomValidity(selected && !selected.name.toLowerCase().endsWith(".pdf") ? "Choose a PDF file." : ""); feedback.textContent = selected ? selected.name + " · " + (selected.size / 1024).toFixed(1) + " KB" : ""; }
 file.addEventListener("change", checkFile);
 ["dragenter","dragover"].forEach(type => zone.addEventListener(type, event => event.preventDefault()));
 zone.addEventListener("drop", event => { event.preventDefault(); if (event.dataTransfer.files.length) { file.files = event.dataTransfer.files; checkFile(); } });
 }
 const equipment = form.querySelector("[data-equipment-list]"), row = form.querySelector("[data-equipment-row]");
 form.querySelector("[data-add-equipment]")?.addEventListener("click", () => equipment.append(row.content.cloneNode(true)));
 equipment?.addEventListener("click", event => { if (event.target.closest("[data-remove-equipment]")) event.target.closest("[data-equipment-item]").remove(); });
 const venue = form.querySelector("#VenueId"), start = form.querySelector("#StartDateTime"), end = form.querySelector("#EndDateTime"), estimate = form.querySelector("[data-estimate]");
 let rates = new Map();
 function update() {
   const rate = rates.get(venue.value), from = new Date(start.value), to = new Date(end.value), hours = (to - from) / 3600000;
   if (!rate || !start.value || !end.value || hours <= 0 || hours > 7) { estimate.textContent = "Choose a venue and a valid schedule of up to seven hours."; return; }
   const night = from.getHours() >= 20, initial = night ? rate.night : rate.day, extension = night ? rate.nightExtension : rate.dayExtension;
   if (initial === null || extension === null) { estimate.textContent = "Night rates are unavailable for this venue."; return; }
   estimate.textContent = "₱" + (initial + Math.max(0, Math.ceil(hours - 4)) * extension).toLocaleString("en-PH", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
 }
 [venue,start,end].forEach(input => input.addEventListener("change", update));
 const url = form.dataset.venueUrl;
 if (url) fetch(url).then(r => { if (!r.ok) throw new Error(); return r.text(); }).then(html => {
   const doc = new DOMParser().parseFromString(html, "text/html");
   doc.querySelectorAll("[data-booking-rate]").forEach(card => rates.set(card.dataset.calendarVenueId, { day:Number(card.dataset.day), dayExtension:Number(card.dataset.dayExtension), night:card.dataset.night === "" ? null : Number(card.dataset.night), nightExtension:card.dataset.nightExtension === "" ? null : Number(card.dataset.nightExtension) }));
   update();
 }).catch(() => { estimate.textContent = "Estimate unavailable. FAMO will assess the fee."; });
 // SMART RECOMMENDATIONS (Create page only): asks the server whether the slot is taken and what else is free
 const conflictUrl = form.dataset.conflictUrl, box = form.querySelector("[data-recommendations]"), attendees = form.querySelector("#ExpectedAttendees");
 if (conflictUrl && box) {
   const message = box.querySelector("[data-conflict-message]"), slotsWrap = box.querySelector("[data-free-slots]"), slotList = box.querySelector("[data-free-slot-list]"),
     venuesWrap = box.querySelector("[data-alt-venues]"), venueList = box.querySelector("[data-alt-venue-list]"), none = box.querySelector("[data-no-alternatives]");
   const peso = n => "₱" + Number(n).toLocaleString("en-PH", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
   const pad = n => String(n).padStart(2, "0");
   const toLocalInput = d => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
   const fire = el => el.dispatchEvent(new Event("change", { bubbles: true }));
   let timer, lastRequest = 0;
   function check() {
     clearTimeout(timer);
     timer = setTimeout(async () => {
       if (!venue.value || !start.value || !end.value || new Date(end.value) <= new Date(start.value)) { box.hidden = true; return; }
       const query = new URLSearchParams({ venueId: venue.value, start: start.value, end: end.value, expectedAttendees: attendees?.value || "1" });
       const requestId = ++lastRequest;
       try {
         const response = await fetch(`${conflictUrl}?${query}`, { headers: { "Accept": "application/json" } });
         if (!response.ok) throw new Error();
         const data = await response.json();
         if (requestId !== lastRequest) return; // a newer check already started
         render(data);
       } catch { box.hidden = false; message.textContent = "Could not check availability right now. FAMO will still review your request."; slotsWrap.hidden = venuesWrap.hidden = none.hidden = true; }
     }, 400);
   }
   function render(data) {
     box.hidden = false;
     slotList.replaceChildren(); venueList.replaceChildren();
     if (!data.hasAnyConflict) { message.textContent = "This venue looks free at that time."; slotsWrap.hidden = venuesWrap.hidden = none.hidden = true; return; }
     message.textContent = data.conflictMessage || "This time has a conflict.";
     const durationMs = new Date(end.value) - new Date(start.value);
     (data.sameVenueFreeSlots || []).forEach(slot => {
       const button = document.createElement("button");
       button.type = "button"; button.className = "v-button v-button--secondary"; button.textContent = slot.displayRange;
       button.addEventListener("click", () => {
         // Keep the requested length, but never past the end of the free slot
         const from = new Date(slot.start), slotEnd = new Date(slot.end);
         const to = new Date(Math.min(from.getTime() + durationMs, slotEnd.getTime()));
         start.value = toLocalInput(from); end.value = toLocalInput(to);
         fire(start); fire(end);
       });
       slotList.append(button);
     });
     (data.alternativeVenues || []).slice(0, 5).forEach(alt => {
       const row = document.createElement("div"); row.className = "v-actions";
       const text = document.createElement("span");
       text.textContent = `${alt.venueName} · ${alt.location} · fits ${alt.capacity} · est. ${peso(alt.estimatedFee)}`;
       const button = document.createElement("button");
       button.type = "button"; button.className = "v-button v-button--ghost"; button.textContent = "Use this venue";
       button.addEventListener("click", () => { venue.value = String(alt.venueId); fire(venue); });
       row.append(text, button); venueList.append(row);
     });
     slotsWrap.hidden = slotList.children.length === 0;
     venuesWrap.hidden = venueList.children.length === 0;
     none.hidden = !(slotsWrap.hidden && venuesWrap.hidden);
   }
   [venue, start, end, attendees].forEach(input => input?.addEventListener("change", check));
   check();
 }
})();
