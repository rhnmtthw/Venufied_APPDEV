(() => {
 const directory = document.querySelector("[data-booking-directory]");
 if (!directory) return;
 const search = directory.querySelector("#booking-search"), status = directory.querySelector("#booking-status"), empty = directory.querySelector("[data-booking-empty]");
 const rows = [...directory.querySelectorAll("[data-booking-entry]")];
 function filter() {
   let count = 0;
   rows.forEach(row => { const matches = row.textContent.toLowerCase().includes(search.value.trim().toLowerCase()) && (!status.value || row.dataset.status === status.value); row.hidden = !matches; if (matches) count++; });
   empty.hidden = count > 0;
 }
 search.addEventListener("input", filter); status.addEventListener("change", filter);
})();
