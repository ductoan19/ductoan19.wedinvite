// ===== Config — edit me =====
const BANK_INFO = {
  groom: {
    title: "Chú rể — Nguyễn Đức Toàn",
    bank: "Vietcombank",
    account: "0123456789",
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

// ===== Dynamic script loader (used for non-critical libs) =====
const _scriptCache = new Map();
function loadScript(src) {
  if (_scriptCache.has(src)) return _scriptCache.get(src);
  const p = new Promise((resolve, reject) => {
    const s = document.createElement("script");
    s.src = src;
    s.async = true;
    s.onload = () => resolve();
    s.onerror = () => reject(new Error("Failed to load " + src));
    document.head.appendChild(s);
  });
  _scriptCache.set(src, p);
  return p;
}
// Older Safari fallback for requestIdleCallback
if (typeof window.requestIdleCallback !== "function") {
  window.requestIdleCallback = (cb) => setTimeout(cb, 200);
}

// ===== Boot =====
document.addEventListener("DOMContentLoaded", () => {
  AOS.init({ duration: 800, once: true, offset: 60 });
  bindGate();
  bindMusic();
  bindQR();
  bindRSVP();
  bindWishes();
  loadWishes();
  bindQuiz();
  bindShake();
  bindCursorTrail();
  initCountdown();
  bindRunawayNo();
  bindWishToastClose();
  // Swiper, Rellax, tsParticles, wish toast boot after gate opens
});

// ===== Gate (also unlocks audio + boots heavy libs) =====
function bindGate() {
  const gate = document.getElementById("gate");
  const btn = document.getElementById("open-btn");
  const content = document.getElementById("content");
  const bgm = document.getElementById("bgm");
  const musicBtn = document.getElementById("music-toggle");

  btn.addEventListener("click", () => {
    gate.classList.add("gate--hidden");
    content.hidden = false;
    musicBtn.classList.add("music-toggle--show");

    bgm.volume = 0.5;
    bgm.play().then(() => {
      musicBtn.classList.add("music-toggle--playing");
    }).catch(() => {});

    rainPetals(20);

    // Boot the heavy stuff now that content is visible — lazy-load libs
    requestAnimationFrame(() => AOS.refresh());

    loadScript("https://cdn.jsdelivr.net/npm/swiper@11/swiper-bundle.min.js").then(initSwiper);
    // Rellax + particles are eye candy — load with low priority, don't block anything
    requestIdleCallback(() => {
      loadScript("https://cdn.jsdelivr.net/npm/rellax@1.12.1/rellax.min.js").then(initRellax);
      loadScript("https://cdn.jsdelivr.net/npm/tsparticles@2.12.0/tsparticles.bundle.min.js").then(initParticles);
    });

    // Start the floating wish toast cycle after a short delay
    wishToast.gateOpen = true;
    setTimeout(() => wishToast.start(), 4000);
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
  const last = { days: null, hours: null, minutes: null, seconds: null };

  function set(node, value) {
    const v = String(value).padStart(2, "0");
    if (node.textContent !== v) {
      node.textContent = v;
      node.classList.remove("tick");
      void node.offsetWidth; // restart anim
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

// ===== Swiper gallery =====
function initSwiper() {
  if (typeof Swiper === "undefined") return;
  new Swiper(".gallery", {
    slidesPerView: 1,
    spaceBetween: 0,
    loop: true,
    autoplay: { delay: 4000, disableOnInteraction: false },
    effect: "fade",
    fadeEffect: { crossFade: true },
    pagination: { el: ".swiper-pagination", clickable: true },
    navigation: { nextEl: ".swiper-button-next", prevEl: ".swiper-button-prev" },
  });
}

// ===== Rellax parallax =====
function initRellax() {
  if (typeof Rellax === "undefined") return;
  // Disable on mobile — janky on iOS
  if (window.innerWidth < 768) return;
  new Rellax(".hero__bg", { speed: -4, center: true });
}

// ===== tsParticles — soft drifting hearts in the hero =====
function initParticles() {
  if (typeof tsParticles === "undefined") return;
  tsParticles.load("tsparticles", {
    fullScreen: { enable: false },
    background: { color: "transparent" },
    fpsLimit: 60,
    particles: {
      number: { value: 25, density: { enable: true, area: 800 } },
      shape: { type: "char", character: { value: ["❀", "✦", "❦"], font: "Arial", style: "", weight: "400" } },
      color: { value: ["#ffffff", "#f3d6cf"] },
      opacity: { value: 0.5, random: true },
      size: { value: 12, random: { enable: true, minimumValue: 6 } },
      move: {
        enable: true,
        direction: "top",
        speed: 0.6,
        random: true,
        straight: false,
        outModes: { default: "out" },
      },
    },
    interactivity: {
      events: { onHover: { enable: false }, onClick: { enable: false } },
    },
    detectRetina: true,
  });
}

// ===== Cursor heart trail (desktop only) =====
function bindCursorTrail() {
  const trail = document.getElementById("cursor-trail");
  if (!trail) return;
  if (window.matchMedia("(hover: none)").matches) return;

  const symbols = ["💕", "✨", "🌸", "❀"];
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
      msg.textContent = "Cảm ơn bạn đã xác nhận! 💖";
      if (payload.attending === "yes") {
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
      list.innerHTML = `<p style="text-align:center;color:var(--ink-soft)">Hãy là người đầu tiên gửi lời chúc nhé 💕</p>`;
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
      if (choice === QUIZ_ANSWER) {
        confetti({ particleCount: 80, spread: 60, origin: { y: 0.7 } });
      }
    });
  });
}

// ===== Floating wish toast — cycles through all wishes one by one =====
const wishToast = {
  el: null,
  card: null,
  nameEl: null,
  msgEl: null,
  wishes: [],
  order: [],
  index: 0,
  timer: null,
  hideTimer: null,
  paused: false,
  closed: false,
  started: false,
  gateOpen: false,

  setWishes(arr) {
    this.wishes = (arr || []).slice();
    // Shuffle so visitors see different orders across sessions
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
    this.card = this.el.querySelector(".wish-toast__card");
    this.nameEl = this.el.querySelector(".wish-toast__name");
    this.msgEl = this.el.querySelector(".wish-toast__msg");
    this.el.hidden = false;
    this.started = true;
    this.el.addEventListener("mouseenter", () => (this.paused = true));
    this.el.addEventListener("mouseleave", () => (this.paused = false));
    this.next();
  },

  next() {
    if (this.closed || !this.wishes.length) return;
    if (this.paused) {
      this.timer = setTimeout(() => this.next(), 800);
      return;
    }
    const w = this.wishes[this.order[this.index]];
    this.index = (this.index + 1) % this.order.length;
    this.nameEl.textContent = w.name;
    this.msgEl.textContent = w.message;
    // Force reflow before adding the show class so transition plays
    void this.card.offsetWidth;
    this.card.classList.add("wish-toast__card--show");
    // Hold visible ~5.5s, then hide, then schedule next
    this.hideTimer = setTimeout(() => {
      this.card.classList.remove("wish-toast__card--show");
      this.timer = setTimeout(() => this.next(), 1200);
    }, 5500);
  },

  close() {
    this.closed = true;
    clearTimeout(this.timer);
    clearTimeout(this.hideTimer);
    if (this.el) this.el.hidden = true;
  },
};

function bindWishToastClose() {
  document.querySelector("#wish-toast .wish-toast__close")
    ?.addEventListener("click", () => wishToast.close());
}

// ===== Runaway "No" option =====
// Phase 1: dodges cursor (or tap) up to 5 times
// Phase 2: guilt-trip cascade — 3 progressively sadder messages, final one allows selection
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

  function dodge(e) {
    // Get the label's current center, then pick a target that's far from
    // the cursor in every direction, clamped inside the viewport.
    const rect = noLabel.getBoundingClientRect();
    const cx = rect.left + rect.width / 2;
    const cy = rect.top + rect.height / 2;
    const mx = e && e.clientX != null ? e.clientX : cx;
    const my = e && e.clientY != null ? e.clientY : cy;

    const MIN_JUMP = 180;      // always move at least this far from cursor
    const MAX_TRIES = 12;
    let dx = 0, dy = 0;
    for (let i = 0; i < MAX_TRIES; i++) {
      // Random direction, magnitude 180–360 px
      const angle = Math.random() * Math.PI * 2;
      const mag = MIN_JUMP + Math.random() * 180;
      const tryDx = Math.cos(angle) * mag;
      const tryDy = Math.sin(angle) * mag;

      // Where the label center would land if we apply this translate
      // (subtract any existing transform — we reset to identity each dodge)
      const newCx = cx + tryDx;
      const newCy = cy + tryDy;

      // Distance from cursor at the new spot
      const distFromCursor = Math.hypot(newCx - mx, newCy - my);

      // Clamp inside viewport (keep at least 40px from edges)
      const padding = 40;
      if (
        newCx > rect.width / 2 + padding &&
        newCx < window.innerWidth - rect.width / 2 - padding &&
        newCy > rect.height / 2 + padding &&
        newCy < window.innerHeight - rect.height / 2 - padding &&
        distFromCursor > MIN_JUMP
      ) {
        dx = tryDx;
        dy = tryDy;
        break;
      }
      // Fall back to the last attempt even if not ideal
      dx = tryDx;
      dy = tryDy;
    }

    const rot = (Math.random() - 0.5) * 20;
    noLabel.style.transform = `translate(${dx}px, ${dy}px) rotate(${rot}deg)`;
  }

  function settle() {
    noLabel.style.transform = "";
  }

  // Desktop: dodge on hover with a small cooldown so cursor-on-edge doesn't double-count
  if (!isTouch) {
    noLabel.addEventListener("mouseenter", (e) => {
      if (dodgeCount >= MAX_DODGES) return;
      const now = performance.now();
      if (now - lastDodgeTime < 200) return;
      lastDodgeTime = now;
      dodgeCount++;
      dodge(e);
      if (dodgeCount >= MAX_DODGES) {
        // Give up — settle home, ready for guilt phase
        setTimeout(settle, 700);
      }
    });
  }

  // Clicks: handles touch dodge + post-dodge guilt cascade.
  // Button stays at its dodged position between taps so visitor has to chase it,
  // just like the hover behavior on desktop. Only settles home after MAX_DODGES.
  noLabel.addEventListener("click", (e) => {
    if (dodgeCount < MAX_DODGES) {
      e.preventDefault();
      dodgeCount++;
      dodge(e);
      if (dodgeCount >= MAX_DODGES) {
        setTimeout(settle, 700); // give up, return home for guilt phase
      }
      return;
    }

    // Last guilt message — let the click through so radio gets checked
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

// ===== Petal rain =====
function rainPetals(count = 15) {
  const petals = ["🌸", "🌺", "💕", "✨", "❀"];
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

// ===== Shake easter egg (mobile) =====
function bindShake() {
  let lastX = 0, lastY = 0, lastZ = 0, lastTime = 0;
  const threshold = 15;

  function handler(e) {
    const acc = e.accelerationIncludingGravity;
    if (!acc) return;
    const now = Date.now();
    if (now - lastTime < 200) return;
    const dx = Math.abs(acc.x - lastX);
    const dy = Math.abs(acc.y - lastY);
    const dz = Math.abs(acc.z - lastZ);
    if (dx + dy + dz > threshold && lastTime !== 0) {
      rainPetals(40);
      confetti({ particleCount: 60, spread: 100, origin: { y: 0.6 } });
    }
    lastX = acc.x; lastY = acc.y; lastZ = acc.z; lastTime = now;
  }

  if (typeof DeviceMotionEvent !== "undefined" &&
      typeof DeviceMotionEvent.requestPermission === "function") {
    document.body.addEventListener("click", async () => {
      try {
        const r = await DeviceMotionEvent.requestPermission();
        if (r === "granted") window.addEventListener("devicemotion", handler);
      } catch {}
    }, { once: true });
  } else if (typeof window.DeviceMotionEvent !== "undefined") {
    window.addEventListener("devicemotion", handler);
  }
}
