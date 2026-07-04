// ===== Config — edit me =====
const BANK_INFO = {
  groom: {
    title: "Chú rể — Nguyễn Đức Toàn",
    bank: "TP bank",
    account: "06105968801",
    qr: "/assets/qr-groom.png",
  },
  bride: {
    title: "Cô dâu — Công Thị Ngân",
    bank: "Techcombank",
    account: "9876543210",
    qr: "/assets/qr-bride.png",
  },
};

const QUIZ_ANSWER = "groom";
const QUIZ_REPLY = {
  groom: "Đúng rồi! Chú rể đã quỳ gối cầu hôn 💍",
  bride: "Sai mất rồi 😆 thử lại nhé!",
  both: "Gần đúng rồi đó 😄",
};

// ===== Boot =====
document.addEventListener("DOMContentLoaded", () => {
  bindEnvelope();
  bindMusic();
  bindQR();
  bindRSVP();
  bindWishes();
  loadWishes();
  bindQuiz();
  bindCursorTrail();
  initCountdown();
  bindRunawayNo();
  bindWishToastClose();
  buildCalendar();
});

// ===== Envelope gate (taps to break the seal and open) =====
function bindEnvelope() {
  const envelope = document.getElementById("envelope");
  const gate = document.getElementById("gate");
  const content = document.getElementById("content");
  const bgm = document.getElementById("bgm");
  const musicBtn = document.getElementById("music-toggle");
  if (!envelope) return;

  let opened = false;
  envelope.addEventListener("click", () => {
    if (opened) return;
    opened = true;
    envelope.classList.add("envelope--open");
    rainPetals(14);

    // After the envelope animation completes, fade the gate and reveal the content
    setTimeout(() => {
      gate.classList.add("gate--hidden");
      content.hidden = false;
      musicBtn.classList.add("music-toggle--show");
      bgm.volume = 0.5;
      bgm.play().then(() => {
        musicBtn.classList.add("music-toggle--playing");
      }).catch(() => {});

      // Scroll to the reveal section so the visitor sees the portrait first
      requestAnimationFrame(() => {
        const reveal = document.querySelector(".section--reveal");
        if (reveal) reveal.scrollIntoView({ behavior: "smooth", block: "start" });
      });

      // Boot the wish toast cycle after a delay
      wishToast.gateOpen = true;
      setTimeout(() => wishToast.start(), 4000);
    }, 1100);
  });
}

// ===== Music toggle =====
function bindMusic() {
  const bgm = document.getElementById("bgm");
  const btn = document.getElementById("music-toggle");
  btn.addEventListener("click", () => {
    if (bgm.paused) {
      bgm.play();
      btn.classList.add("music-toggle--playing");
    } else {
      bgm.pause();
      btn.classList.remove("music-toggle--playing");
    }
  });
}

// ===== Countdown =====
function initCountdown() {
  const el = document.getElementById("countdown");
  if (!el) return;
  const target = new Date(el.dataset.target).getTime();
  const units = {
    days: el.querySelector('[data-unit="days"]'),
    hours: el.querySelector('[data-unit="hours"]'),
    minutes: el.querySelector('[data-unit="minutes"]'),
    seconds: el.querySelector('[data-unit="seconds"]'),
  };

  function set(node, value) {
    const v = String(value).padStart(2, "0");
    if (node.textContent !== v) {
      node.textContent = v;
      node.classList.remove("tick");
      void node.offsetWidth;
      node.classList.add("tick");
    }
  }

  function tick() {
    const diff = target - Date.now();
    if (diff <= 0) {
      set(units.days, 0); set(units.hours, 0);
      set(units.minutes, 0); set(units.seconds, 0);
      return;
    }
    const days = Math.floor(diff / 86400000);
    const hours = Math.floor((diff / 3600000) % 24);
    const minutes = Math.floor((diff / 60000) % 60);
    const seconds = Math.floor((diff / 1000) % 60);
    set(units.days, days);
    set(units.hours, hours);
    set(units.minutes, minutes);
    set(units.seconds, seconds);
  }

  tick();
  setInterval(tick, 1000);
}

// ===== Mini calendar grid (highlights the wedding day) =====
function buildCalendar() {
  const cal = document.getElementById("calendar");
  if (!cal) return;
  const year = parseInt(cal.dataset.year, 10);
  const month = parseInt(cal.dataset.month, 10); // 1-12
  const target = parseInt(cal.dataset.targetDay, 10);
  const grid = cal.querySelector(".calendar__grid");
  if (!grid) return;

  // First day of month (0=Sun..6=Sat) — we want week starting Monday
  const first = new Date(year, month - 1, 1);
  const dow = (first.getDay() + 6) % 7; // 0=Mon
  const daysInMonth = new Date(year, month, 0).getDate();

  // Add empty slots before the 1st
  for (let i = 0; i < dow; i++) {
    const empty = document.createElement("span");
    empty.className = "calendar__day calendar__day--empty";
    empty.textContent = "·";
    grid.appendChild(empty);
  }

  for (let d = 1; d <= daysInMonth; d++) {
    const cell = document.createElement("span");
    cell.className = "calendar__day" + (d === target ? " calendar__day--target" : "");
    cell.textContent = d;
    grid.appendChild(cell);
  }
}

// ===== Cursor heart trail (desktop only) =====
function bindCursorTrail() {
  const trail = document.getElementById("cursor-trail");
  if (!trail) return;
  if (window.matchMedia("(hover: none)").matches) return;

  const symbols = ["✿", "❋", "❀", "✦"];
  let last = 0;
  document.addEventListener("mousemove", (e) => {
    const now = performance.now();
    if (now - last < 80) return;
    last = now;
    const h = document.createElement("span");
    h.className = "cursor-trail__heart";
    h.textContent = symbols[Math.floor(Math.random() * symbols.length)];
    h.style.left = e.clientX + "px";
    h.style.top = e.clientY + "px";
    trail.appendChild(h);
    setTimeout(() => h.remove(), 1000);
  });
}

// ===== QR modal =====
function bindQR() {
  const modal = document.getElementById("qr-modal");
  const title = document.getElementById("qr-title");
  const img = document.getElementById("qr-img");
  const info = document.getElementById("qr-info");
  const copyBtn = document.getElementById("copy-acc");
  let currentAccount = "";

  document.querySelectorAll("[data-qr]").forEach((b) => {
    b.addEventListener("click", () => {
      const key = b.dataset.qr;
      const data = BANK_INFO[key];
      if (!data) return;
      title.textContent = data.title;
      img.src = data.qr;
      info.textContent = `${data.bank}\n${data.account}`;
      currentAccount = data.account;
      modal.hidden = false;
    });
  });

  modal.querySelectorAll("[data-close]").forEach((el) =>
    el.addEventListener("click", () => (modal.hidden = true)),
  );

  copyBtn.addEventListener("click", async () => {
    try {
      await navigator.clipboard.writeText(currentAccount);
      copyBtn.textContent = "Đã sao chép ✓";
      setTimeout(() => (copyBtn.textContent = "Sao chép số tài khoản"), 1500);
    } catch {
      copyBtn.textContent = "Không sao chép được — vui lòng copy thủ công";
    }
  });
}

// ===== RSVP =====
function bindRSVP() {
  const form = document.getElementById("rsvp-form");
  const msg = document.getElementById("rsvp-msg");

  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    msg.className = "form__msg";
    msg.textContent = "Đang gửi...";

    const fd = new FormData(form);
    const payload = {
      name: fd.get("name"),
      attending: fd.get("attending"),
      guests: parseInt(fd.get("guests") || "1", 10),
      note: fd.get("note") || "",
      website: fd.get("website") || "",
    };

    try {
      const res = await fetch("/api/rsvp", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload),
      });
      if (!res.ok) throw new Error("Server từ chối");
      msg.classList.add("form__msg--ok");
      msg.textContent = "Cảm ơn bạn đã xác nhận! 🌿";
      if (payload.attending === "yes" && typeof confetti === "function") {
        confetti({ particleCount: 120, spread: 80, origin: { y: 0.7 } });
      }
      form.reset();
    } catch {
      msg.classList.add("form__msg--err");
      msg.textContent = "Có lỗi xảy ra, bạn thử lại nhé.";
    }
  });
}

// ===== Wishes =====
function bindWishes() {
  const form = document.getElementById("wish-form");
  const msg = document.getElementById("wish-msg");

  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    msg.className = "form__msg";
    msg.textContent = "Đang gửi...";

    const fd = new FormData(form);
    const payload = {
      name: fd.get("name"),
      message: fd.get("message"),
      website: fd.get("website") || "",
    };

    try {
      const res = await fetch("/api/wish", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload),
      });
      if (!res.ok) throw new Error();
      msg.classList.add("form__msg--ok");
      msg.textContent = "Cảm ơn lời chúc của bạn! 💌";
      form.reset();
      await loadWishes();
      rainPetals(10);
    } catch {
      msg.classList.add("form__msg--err");
      msg.textContent = "Không gửi được, bạn thử lại nhé.";
    }
  });
}

async function loadWishes() {
  const list = document.getElementById("wishes-list");
  const counter = document.getElementById("wishes-count");
  try {
    const res = await fetch("/api/wishes?limit=200");
    const data = await res.json();
    wishToast.setWishes(data);
    if (counter) animateCount(counter, data.length);
    list.innerHTML = "";
    if (!data.length) {
      list.innerHTML = `<p style="text-align:center;color:var(--ink-faint)">Hãy là người đầu tiên gửi lời chúc nhé 💕</p>`;
      return;
    }
    for (const w of data) {
      const card = document.createElement("div");
      card.className = "wish";
      card.innerHTML = `
        <p class="wish__name"></p>
        <p class="wish__msg"></p>
        <p class="wish__time"></p>
      `;
      card.querySelector(".wish__name").textContent = w.name;
      card.querySelector(".wish__msg").textContent = w.message;
      card.querySelector(".wish__time").textContent = formatTime(w.created_at);
      list.appendChild(card);
    }
  } catch {}
}

function animateCount(node, target) {
  const start = parseInt(node.textContent || "0", 10);
  if (start === target) return;
  const dur = 600;
  const t0 = performance.now();
  function step(now) {
    const p = Math.min(1, (now - t0) / dur);
    const val = Math.round(start + (target - start) * p);
    node.textContent = val;
    if (p < 1) requestAnimationFrame(step);
  }
  requestAnimationFrame(step);
}

function formatTime(iso) {
  try {
    const d = new Date(iso);
    return d.toLocaleString("vi-VN", {
      day: "2-digit", month: "2-digit", year: "numeric",
      hour: "2-digit", minute: "2-digit",
    });
  } catch { return iso; }
}

// ===== Quiz =====
function bindQuiz() {
  const msg = document.getElementById("quiz-msg");
  document.querySelectorAll("[data-quiz]").forEach((b) => {
    b.addEventListener("click", () => {
      const choice = b.dataset.quiz;
      msg.textContent = QUIZ_REPLY[choice] || "";
      if (choice === QUIZ_ANSWER && typeof confetti === "function") {
        confetti({ particleCount: 80, spread: 60, origin: { y: 0.7 } });
      }
    });
  });
}

// ===== Floating wish toast — stack of up to MAX, pushed one at a time =====
const wishToast = {
  el: null,
  wishes: [], order: [], index: 0,
  timer: null,
  paused: false, closed: false, started: false, gateOpen: false,
  MAX: 3,          // desktop / tablet
  MAX_MOBILE: 1,   // phones (<= 480px) show one at a time
  PUSH_EVERY: 3500,

  maxVisible() {
    const mobile = window.matchMedia("(max-width: 480px)").matches;
    return mobile ? this.MAX_MOBILE : this.MAX;
  },

  setWishes(arr) {
    this.wishes = (arr || []).slice();
    this.order = this.wishes.map((_, i) => i);
    for (let i = this.order.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [this.order[i], this.order[j]] = [this.order[j], this.order[i]];
    }
    this.index = 0;
    if (this.gateOpen && !this.started) this.start();
  },

  start() {
    if (this.started || this.closed) return;
    if (!this.wishes.length) return;
    this.el = document.getElementById("wish-toast");
    if (!this.el) return;
    this.el.hidden = false;
    this.started = true;
    this.el.addEventListener("mouseenter", () => (this.paused = true));
    this.el.addEventListener("mouseleave", () => (this.paused = false));
    this.push();
  },

  push() {
    if (this.closed || !this.wishes.length) return;
    if (this.paused) {
      this.timer = setTimeout(() => this.push(), 800);
      return;
    }
    const w = this.wishes[this.order[this.index]];
    this.index = (this.index + 1) % this.order.length;

    // Cap visible cards; evict oldest ones until under cap before adding a new one.
    const cap = Math.min(this.maxVisible(), this.wishes.length);
    let live = this.el.querySelectorAll(".wish-toast__card:not(.wish-toast__card--leaving)");
    for (let i = 0; live.length - i >= cap; i++) this.remove(live[i]);

    const card = this.makeCard(w);
    this.el.appendChild(card);
    void card.offsetWidth; // force reflow so the transition plays
    card.classList.add("wish-toast__card--show");

    this.timer = setTimeout(() => this.push(), this.PUSH_EVERY);
  },

  makeCard(w) {
    const card = document.createElement("div");
    card.className = "wish-toast__card";

    const close = document.createElement("button");
    close.className = "wish-toast__close";
    close.setAttribute("aria-label", "Đóng");
    close.textContent = "✕";
    close.addEventListener("click", () => this.remove(card));

    const head = document.createElement("p");
    head.className = "wish-toast__head";
    const nameEl = document.createElement("span");
    nameEl.className = "wish-toast__name";
    nameEl.textContent = w.name;
    head.append("💌 ", nameEl);

    const msg = document.createElement("p");
    msg.className = "wish-toast__msg";
    msg.textContent = w.message;

    card.append(close, head, msg);
    return card;
  },

  remove(card) {
    if (!card || card.classList.contains("wish-toast__card--leaving")) return;
    card.classList.remove("wish-toast__card--show");
    card.classList.add("wish-toast__card--leaving");
    setTimeout(() => card.remove(), 500);
  },
};

function bindWishToastClose() { /* per-card close is wired in makeCard() */ }

// ===== Runaway "No" RSVP option =====
function bindRunawayNo() {
  const form = document.getElementById("rsvp-form");
  if (!form) return;
  const noRadio = form.querySelector('input[name="attending"][value="no"]');
  if (!noRadio) return;
  const noLabel = noRadio.closest(".radio");
  const noSpan = noLabel.querySelector("span");
  const isTouch = window.matchMedia("(hover: none)").matches;

  const MAX_DODGES = 5;
  const guiltMessages = [
    "🥺 Bạn chắc chứ?",
    "😢 Thật sự không đến được sao?",
    "😔 Mình hiểu rồi... cảm ơn bạn đã ghé.",
  ];

  let dodgeCount = 0;
  let guiltStep = 0;
  let lastDodgeTime = 0;

  noLabel.style.transition = "transform 0.35s cubic-bezier(.34,1.56,.64,1)";
  noLabel.style.willChange = "transform";

  let isPinned = false;
  function pinFixed() {
    if (isPinned) return;
    const r = noLabel.getBoundingClientRect();
    noLabel.style.position = "fixed";
    noLabel.style.left = r.left + "px";
    noLabel.style.top = r.top + "px";
    noLabel.style.width = r.width + "px";
    noLabel.style.margin = "0";
    noLabel.style.zIndex = "9999";
    isPinned = true;
  }

  function dodge(e) {
    pinFixed();
    const rect = noLabel.getBoundingClientRect();
    const cx = rect.left + rect.width / 2;
    const cy = rect.top + rect.height / 2;
    const mx = e && e.clientX != null ? e.clientX : cx;
    const my = e && e.clientY != null ? e.clientY : cy;

    const MIN_JUMP = 180;
    const MAX_TRIES = 12;
    let dx = 0, dy = 0;
    for (let i = 0; i < MAX_TRIES; i++) {
      const angle = Math.random() * Math.PI * 2;
      const mag = MIN_JUMP + Math.random() * 180;
      const tryDx = Math.cos(angle) * mag;
      const tryDy = Math.sin(angle) * mag;
      const newCx = cx + tryDx;
      const newCy = cy + tryDy;
      const distFromCursor = Math.hypot(newCx - mx, newCy - my);
      const padding = 40;
      if (
        newCx > rect.width / 2 + padding &&
        newCx < window.innerWidth - rect.width / 2 - padding &&
        newCy > rect.height / 2 + padding &&
        newCy < window.innerHeight - rect.height / 2 - padding &&
        distFromCursor > MIN_JUMP
      ) {
        dx = tryDx; dy = tryDy; break;
      }
      dx = tryDx; dy = tryDy;
    }
    const rot = (Math.random() - 0.5) * 20;
    noLabel.style.transform = `translate(${dx}px, ${dy}px) rotate(${rot}deg)`;
  }
  function settle() {
    noLabel.style.transform = "";
    noLabel.style.position = "";
    noLabel.style.left = "";
    noLabel.style.top = "";
    noLabel.style.width = "";
    noLabel.style.margin = "";
    noLabel.style.zIndex = "";
    isPinned = false;
  }

  if (!isTouch) {
    noLabel.addEventListener("mouseenter", (e) => {
      if (dodgeCount >= MAX_DODGES) return;
      const now = performance.now();
      if (now - lastDodgeTime < 200) return;
      lastDodgeTime = now;
      dodgeCount++;
      dodge(e);
      if (dodgeCount >= MAX_DODGES) setTimeout(settle, 700);
    });
  }

  noLabel.addEventListener("click", (e) => {
    if (dodgeCount < MAX_DODGES) {
      e.preventDefault();
      dodgeCount++;
      dodge(e);
      if (dodgeCount >= MAX_DODGES) setTimeout(settle, 700);
      return;
    }
    if (guiltStep >= guiltMessages.length - 1) {
      noSpan.textContent = guiltMessages[guiltMessages.length - 1];
      return;
    }
    e.preventDefault();
    noSpan.textContent = guiltMessages[guiltStep];
    noLabel.classList.remove("radio--shake");
    void noLabel.offsetWidth;
    noLabel.classList.add("radio--shake");
    guiltStep++;
  });
}

// ===== Petal rain (sage leaves now, themed) =====
function rainPetals(count = 15) {
  const petals = ["✿", "❋", "❀", "🌿"];
  for (let i = 0; i < count; i++) {
    const el = document.createElement("div");
    el.className = "petal";
    el.textContent = petals[Math.floor(Math.random() * petals.length)];
    el.style.left = Math.random() * 100 + "vw";
    el.style.animationDuration = (4 + Math.random() * 4) + "s";
    el.style.animationDelay = Math.random() * 1.5 + "s";
    document.body.appendChild(el);
    setTimeout(() => el.remove(), 9000);
  }
}
