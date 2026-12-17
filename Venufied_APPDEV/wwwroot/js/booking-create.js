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
})();
