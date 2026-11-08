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

// "Đã mời" checkbox: saved in place, so the search filter and scroll survive.
// Checking saves straight away; unchecking asks first.
document.addEventListener("change", async (event) => {
  const box = event.target.closest("input[data-invited]");
  if (!box) return;

  if (!box.checked && !window.confirm(box.dataset.invited)) {
    box.checked = true;
    return;
  }

  // An unchecked box is left out of FormData, so send the value explicitly.
  const body = new FormData(box.form);
  body.set("invited", box.checked ? "true" : "false");

  box.disabled = true;
  try {
    const response = await fetch(box.form.action, { method: "POST", body });
    if (!response.ok) throw new Error(response.statusText);
  } catch {
    box.checked = !box.checked;
    window.alert("Không lưu được, bạn thử lại nhé.");
  } finally {
    box.disabled = false;
  }
});

// Client-side guest filter: no paging, so the whole list is already in the DOM.
(function () {
  const box = document.getElementById("guest-search");
  if (!box) return;

  const venue = document.getElementById("guest-venue");
  const invited = document.getElementById("guest-invited");
  const counter = document.getElementById("guest-search-count");
  const rows = Array.from(document.querySelectorAll("tr[data-search]"));

  // Filters survive a reload (after save, delete or import). Storage can throw
  // in a private window; the page then just starts unfiltered.
  const STORE = "wedding_guest_filters";
  try {
    const saved = JSON.parse(localStorage.getItem(STORE) || "{}");
    box.value = saved.search || "";
    venue.value = saved.venue || "";
    invited.value = saved.invited || "";
  } catch {}

  function save() {
    try {
      localStorage.setItem(
        STORE,
        JSON.stringify({ search: box.value, venue: venue.value, invited: invited.value }),
      );
    } catch {}
  }

  function apply() {
    save();
    const needle = box.value.trim().toLowerCase();
    const side = venue.value;
    const state = invited.value;
    let shown = 0;

    for (const row of rows) {
      // Read the checkbox itself, since it is toggled in place without a reload.
      const isInvited = row.querySelector("input[data-invited]").checked;
      const match =
        (needle === "" || row.dataset.search.includes(needle)) &&
        (side === "" || row.dataset.venue === side) &&
        (state === "" || String(isInvited) === state);
      row.hidden = !match;
      if (match) shown++;
    }

    counter.textContent =
      needle === "" && side === "" && state === "" ? "" : `${shown}/${rows.length} khách`;
  }

  box.addEventListener("input", apply);
  venue.addEventListener("change", apply);
  invited.addEventListener("change", apply);
  apply();
})();
