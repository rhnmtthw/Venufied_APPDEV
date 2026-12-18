(() => {
  const directory = document.querySelector("[data-venue-directory]");
  if (!directory) return;

  const search = directory.querySelector("#venue-search");
  const category = directory.querySelector("#venue-category");
  const capacity = directory.querySelector("#venue-capacity");
  const media = directory.querySelector("#venue-media");
  const count = directory.querySelector("[data-directory-count]");
  const empty = directory.querySelector("[data-directory-empty]");
  const unavailableSection = directory.querySelector("[data-directory-unavailable]");
  const cards = Array.from(directory.querySelectorAll("[data-venue-entry]"), (card) => ({
    card,
    text: card.textContent.toLocaleLowerCase(),
    category: card.dataset.category,
    capacity: Number(card.dataset.capacity),
    hasPhotos: card.dataset.hasPhotos === "true",
    has360: card.dataset.hasTour === "true"
  }));

  const filter = () => {
    const query = search.value.trim().toLocaleLowerCase();
    const minimum = capacity.valueAsNumber || 0;
    let visible = 0;
    cards.forEach((entry) => {
      const mediaMatch = !media.value
        || (media.value === "photos" && entry.hasPhotos)
        || (media.value === "360" && entry.has360)
        || (media.value === "without" && !entry.hasPhotos && !entry.has360);
      const match = entry.text.includes(query) && (!category.value || entry.category === category.value) && entry.capacity >= minimum && mediaMatch;
      entry.card.hidden = !match;
      if (match) visible++;
    });
    if (unavailableSection) {
      unavailableSection.hidden = unavailableSection.querySelector("[data-venue-entry]:not([hidden])") === null;
    }
    count.textContent = visible + (visible === 1 ? " venue" : " venues");
    empty.hidden = visible !== 0;
  };

  directory.querySelector("[data-directory-controls]").hidden = false;
  directory.querySelector("[data-directory-clear]").addEventListener("click", () => { search.value = ""; category.value = ""; capacity.value = ""; media.value = ""; filter(); search.focus(); });
  search.addEventListener("input", filter);
  category.addEventListener("change", filter);
  capacity.addEventListener("input", filter);
  media.addEventListener("change", filter);
})();
