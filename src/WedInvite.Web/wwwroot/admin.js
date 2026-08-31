document.addEventListener("click", (event) => {
  const copy = event.target.closest("[data-copy]");
  if (!copy) return;

  navigator.clipboard.writeText(copy.dataset.copy).then(
    () => {
      const original = copy.textContent;
      copy.textContent = "Đã sao chép ✓";
      setTimeout(() => (copy.textContent = original), 1500);
    },
    () => (copy.textContent = "Không sao chép được"),
  );
});

document.addEventListener("submit", (event) => {
  const form = event.target.closest("form[data-confirm]");
  if (form && !window.confirm(form.dataset.confirm)) {
    event.preventDefault();
  }
});

// Client-side guest filter: no paging, so the whole list is already in the DOM.
(function () {
  const box = document.getElementById("guest-search");
  if (!box) return;

  const counter = document.getElementById("guest-search-count");
  const rows = Array.from(document.querySelectorAll("tr[data-search]"));

  function apply() {
    const needle = box.value.trim().toLowerCase();
    let shown = 0;

    for (const row of rows) {
      const match = needle === "" || row.dataset.search.includes(needle);
      row.hidden = !match;
      if (match) shown++;
    }

    counter.textContent = needle === "" ? "" : `${shown}/${rows.length} khách`;
  }

  box.addEventListener("input", apply);
  apply();
})();
