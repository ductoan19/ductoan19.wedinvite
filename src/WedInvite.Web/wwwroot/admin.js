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
