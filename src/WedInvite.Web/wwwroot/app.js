// ===== Boot =====
document.addEventListener("DOMContentLoaded", () => {
  bindEnvelope();
  bindMusic();
  bindQR();
  bindRSVP();
  bindWishes();
  wishToast.setWishes(readWishesFromDom());
  bindQuiz();
  bindTabs();
  bindCursorTrail();
  initCountdown();
  bindRunawayNo();
  bindWishToastClose();
  buildCalendar();
  aurora.init();
  aurora.watchScroll();
  deck.init();
});


// ===== Aurora — the fixed colour field behind the page =====
// The background is one fixed layer. The blobs are thrown somewhere else as the
// page scrolls, so travelling down it shifts the colour of the whole page
// rather than sitting on one still picture. CSS gives each blob a long
// transform transition and centres it on the layer's origin, so all this has to
// do is name a point per blob in viewport pixels.
const aurora = {
  blobs: [],
  reduceMotion: false,

  init() {
    const el = document.getElementById("aurora");
    if (!el) return;
    this.blobs = Array.from(el.querySelectorAll(".aurora__blob"));
    this.reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    this.scatter();
  },

  /// Held back under reduced motion: the field is placed once at load and then
  /// left alone.
  drift() {
    if (this.reduceMotion) return;
    this.scatter();
  },

  /// Sampled once a frame at most. A scroll listener fires far more often than
  /// five blobs need to be moved, and each move starts a 2.4s transition
  /// anyway.
  /// On the plain page. In deck mode the page never scrolls — deck.apply()
  /// calls drift() on every slide change instead — so this listener stays
  /// silent there by construction.
  watchScroll() {
    let queued = false;
    window.addEventListener("scroll", () => {
      if (queued) return;
      queued = true;
      requestAnimationFrame(() => {
        queued = false;
        this.drift();
      });
    }, { passive: true });
  },

  /// Re-place every blob, keeping each one as far from the ones already placed
  /// as a handful of tries can manage — left purely to chance they clump into
  /// a single patch and the wash stops covering the screen.
  scatter() {
    const w = window.innerWidth;
    const h = window.innerHeight;
    const roomy = Math.min(w, h) * 0.55;
    const placed = [];

    this.blobs.forEach((blob) => {
      let best = null;
      for (let i = 0; i < 8; i++) {
        // Past the edges as well: a blob half off screen reads as a wash
        // coming in from outside rather than a circle sitting in the corner.
        const spot = {
          x: (Math.random() * 1.3 - 0.15) * w,
          y: (Math.random() * 1.3 - 0.15) * h,
        };
        spot.gap = placed.length
          ? Math.min(...placed.map((p) => Math.hypot(spot.x - p.x, spot.y - p.y)))
          : Infinity;
        if (!best || spot.gap > best.gap) best = spot;
        if (best.gap > roomy) break;
      }
      placed.push(best);
      blob.style.transform = `translate(${Math.round(best.x)}px, ${Math.round(best.y)}px)`;
    });
  },
};


// ===== Deck — a slide deck, for pointing devices only =====
// The document is a plain scrolling page. On a machine with a mouse this turns
// it into a stack of full-screen slides: one wheel notch, one swipe or one
// arrow key moves exactly one slide, and a slide taller than the viewport
// scrolls its own content first, only advancing at the edge — without that the
// RSVP form and the wish wall would be unreachable.
//
// It builds its own wrappers and HUD at runtime rather than having them in the
// view, so the markup stays a plain document: a phone, a tablet and a browser
// with no JS all get the scrolling page and never load any of this.
// `enabled()` is the whole test — a pointer that is fine and can hover. That is
// a mouse or a trackpad, which is what the gesture handling is written for; an
// iPad with a trackpad answers yes, and gets the deck, which is intended.
const deck = {
  el: null, track: null, hud: null, hint: null,
  slides: [], index: 0, locked: false,
  wheelAcc: 0, touchY: null, touchAt: 0,
  armed: true, rearmTimer: null, pending: 0,
  introLock: false, introPlayed: null, introTimer: null, reduceMotion: false,
  TRANSITION: 520,
  WHEEL_THRESHOLD: 28,
  // 8 was tried and let the tail take a second slide; 12 is the tested floor.
  PUSH_FLOOR: 12,       // a real push opens well above this; a fading tail is below it
  MOVE_COOLDOWN: 700,   // by which point a tail is far under PUSH_FLOOR
  SWIPE_THRESHOLD: 45,
  EDGE_SLACK: 2,
  INTRO_MAX: 6000,
  FLOWER_GAP: 700,

  // Slides that play an entrance the first time they are shown, keyed by
  // data-slide — not by position, because slide 4 only exists for a
  // personalised invitation and every later slide keeps its own number.
  // The deck holds still and the "cuộn để xem tiếp" hint stays hidden until
  // the intro is done, so nobody scrolls past a beat before it has landed.
  // An entry with no `last` plays its animation without holding the deck. Only
  // the three slides that were actually asked to gate scrolling do: holding on
  // every one of them stacked 1.2-3.6s walls back to back over the first six
  // slides, which reads as the deck being broken rather than as a flourish.
  //
  // `last` is the element whose closing animation ends the CSS part (the
  // timings live in "SLIDE INTROS" in style.css); `after` is extra
  // choreography that runs once that animation ends. If it returns a number of
  // milliseconds the deck is held that much longer — otherwise the deck is
  // freed the moment the choreography starts, which is what slide 2 wants: the
  // flowers keep falling while the guest scrolls on.
  INTROS: {
    1: { last: ".lethanhhon__bao" },
    2: { last: ".names__photo", after: () => deck.throwFlowers(3) },
    4: {},
    5: { last: ".venues__item" },
    6: {},
    7: {},
  },

  enabled() {
    return window.matchMedia("(hover: hover) and (pointer: fine)").matches;
  },

  /// Wraps the sections into a deck and hangs the HUD off the page. Nothing
  /// here exists in the view, so a touch device is left with the document as
  /// written.
  build() {
    const content = document.getElementById("content");
    const sections = Array.from(content.querySelectorAll(".section-block"));
    if (!content || !sections.length) return false;

    const deckEl = document.createElement("div");
    deckEl.className = "deck";
    deckEl.id = "deck";
    const track = document.createElement("div");
    track.className = "deck__track";
    track.id = "deck-track";
    deckEl.appendChild(track);
    content.insertBefore(deckEl, sections[0]);
    sections.forEach((s) => track.appendChild(s));

    content.insertAdjacentHTML("beforeend", `
      <div class="deck__progress"><span class="deck__progress-bar" id="deck-progress"></span></div>
      <div class="deck__hud" id="deck-hud">
        <button type="button" class="deck__hint" id="deck-hint" aria-label="Trang tiếp">
          <span class="deck__hint-text">Cuộn để xem tiếp</span>
          <span class="deck__hint-arrow" aria-hidden="true"></span>
        </button>
        <p class="deck__counter" aria-live="polite">
          <span id="deck-current">1</span><span class="deck__slash">/</span><span id="deck-total">1</span>
        </p>
      </div>`);

    document.documentElement.classList.add("deck-mode");
    return true;
  },

  init() {
    if (!this.enabled() || !this.build()) return;

    this.el = document.getElementById("deck");
    this.track = document.getElementById("deck-track");
    this.hud = document.getElementById("deck-hud");
    this.hint = document.getElementById("deck-hint");
    this.slides = Array.from(this.track.querySelectorAll(".section-block"));
    if (!this.slides.length) return;

    const total = document.getElementById("deck-total");
    if (total) total.textContent = String(this.slides.length);

    this.slides.forEach((slide) => this.markOverflow(slide));
    window.addEventListener("resize", () => {
      this.slides.forEach((slide) => this.markOverflow(slide));
      this.apply(false);
    });

    // On window, not on .deck. The progress bar and the HUD are siblings of
    // .deck, not children, so a wheel event over either of them never bubbled
    // to a listener on .deck — parking the pointer on the 2px bar at the top or
    // on the hint button at the bottom left the deck dead until the pointer
    // moved off. Whether scrolling worked depended on where the pointer sat.
    window.addEventListener("wheel", (e) => this.onWheel(e), { passive: false });
    this.el.addEventListener("touchstart", (e) => this.onTouchStart(e), { passive: true });
    this.el.addEventListener("touchend", (e) => this.onTouchEnd(e), { passive: true });
    document.addEventListener("keydown", (e) => this.onKey(e));
    if (this.hint) this.hint.addEventListener("click", () => this.go(this.index + 1));

    this.pending = 0;
    this.introPlayed = new Set();
    this.reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    this.apply(false);
  },

  /// The deck is `position: fixed`, and offsetParent is null for every fixed
  /// element — rendered or not. Whether it has a box at all is the test that
  /// actually answers the question; until the gate opens <main> is hidden and
  /// there is none.
  isVisible() {
    return this.el.getClientRects().length > 0;
  },

  /// Plays the current slide's entrance, once per page load. A hidden element
  /// runs no animations, so while the envelope is still closed this does
  /// nothing and the gate calls back in once it has revealed the deck — a hold
  /// started at init would expire before the guest ever saw the slide.
  startIntro() {
    if (!this.isVisible()) return;

    const slide = this.slides[this.index];
    const spec = this.INTROS[slide.dataset.slide];
    if (!spec || this.introPlayed.has(this.index)) return;
    this.introPlayed.add(this.index);

    slide.classList.add("slide--intro");   // never removed: one play per load
    if (this.reduceMotion || !spec.last) return;

    const last = slide.querySelector(spec.last);
    if (!last) return;

    this.introLock = true;
    clearTimeout(this.introTimer);

    const release = () => {
      if (!this.introLock) return;
      clearTimeout(this.introTimer);
      this.introLock = false;
      this.updateHint();

      // Honour a scroll made while the deck was held.
      if (this.pending) {
        const direction = this.pending;
        this.pending = 0;
        this.go(this.index + direction);
      }
    };

    const onEnd = (e) => {
      if (e.target !== last) return;
      last.removeEventListener("animationend", onEnd);
      const tail = spec.after ? spec.after() : 0;
      clearTimeout(this.introTimer);
      if (tail > 0) this.introTimer = setTimeout(release, tail);
      else release();
    };
    last.addEventListener("animationend", onEnd);

    // animationend never arrives if the animation is dropped or throttled away
    // (a backgrounded tab), so every hold has a ceiling.
    this.introTimer = setTimeout(release, this.INTRO_MAX);
  },

  /// The same burst the quiz throws for a right answer, a few times over.
  /// Returns nothing on purpose: the deck is not held for it, so the later
  /// bursts land while the guest is already moving on. Silently does nothing
  /// if the CDN script never loaded.
  throwFlowers(times) {
    if (typeof confetti !== "function") return;
    for (let i = 0; i < times; i++) {
      setTimeout(
        () => confetti({ particleCount: 80, spread: 60, origin: { y: 0.7 } }),
        i * this.FLOWER_GAP,
      );
    }
  },

  /// A centred flex column clips its own overflow, so anything taller than the
  /// slide is switched to top-aligned and allowed to scroll.
  markOverflow(slide) {
    const inner = slide.querySelector(".section-block__inner");
    if (!inner) return;
    inner.classList.remove("slide__inner--top");
    if (inner.scrollHeight > inner.clientHeight + 1) {
      inner.classList.add("slide__inner--top");
    }
  },

  remeasure() {
    this.slides.forEach((slide) => this.markOverflow(slide));
  },

  inner(index = this.index) {
    return this.slides[index]?.querySelector(".section-block__inner") ?? null;
  },

  /// True when the active slide can still scroll itself in this direction.
  canScrollInner(direction) {
    const inner = this.inner();
    if (!inner) return false;
    const room = inner.scrollHeight - inner.clientHeight;
    if (room <= this.EDGE_SLACK) return false;
    return direction > 0
      ? inner.scrollTop < room - this.EDGE_SLACK
      : inner.scrollTop > this.EDGE_SLACK;
  },

  /// Returns true only if the deck actually moved, so a caller can tell a move
  /// from a refusal instead of assuming one happened.
  go(index) {
    const next = Math.max(0, Math.min(this.slides.length - 1, index));
    if (next === this.index || this.locked) return false;

    // Held by an intro: remember which way they asked to go and do it the
    // moment the hold ends. Dropping it meant every input made during those
    // seconds was wasted and had to be repeated.
    if (this.introLock) {
      this.pending = next > this.index ? 1 : -1;
      return false;
    }

    this.index = next;
    this.locked = true;
    this.apply(true);

    setTimeout(() => {
      this.locked = false;
      this.wheelAcc = 0;
    }, this.TRANSITION);
    return true;
  },

  apply(animate) {
    if (!animate) this.track.style.transition = "none";
    this.track.style.transform = `translate3d(0, ${-this.index * 100}%, 0)`;
    if (!animate) {
      void this.track.offsetWidth;
      this.track.style.transition = "";
    }

    const inner = this.inner();
    if (inner) inner.scrollTop = 0;

    const current = document.getElementById("deck-current");
    if (current) current.textContent = String(this.index + 1);

    const bar = document.getElementById("deck-progress");
    if (bar) bar.style.width = `${((this.index + 1) / this.slides.length) * 100}%`;

    this.slides.forEach((slide, i) => {
      slide.classList.toggle("slide--active", i === this.index);
      slide.setAttribute("aria-hidden", i === this.index ? "false" : "true");
    });

    this.startIntro();
    this.updateHint();
    aurora.drift();
  },

  updateHint() {
    if (!this.hint) return;
    const more = this.index < this.slides.length - 1;
    this.hint.classList.toggle("deck__hint--show", more && !this.introLock);
    this.hint.classList.toggle("deck__hint--first", this.index === 0);
  },

  /// One gesture moves one slide, decided on delta size and a clock — never on
  /// the shape of the event stream.
  ///
  /// A touchpad flick fires decaying momentum events for a second or more,
  /// far longer than TRANSITION, so the tail used to outlive the lock, tip the
  /// threshold again and walk two or three slides. Three readings of the stream
  /// were tried and each broke differently:
  ///  - a gap in it means a new push: a frame hitch mid-tail opens the same
  ///    gap, and the deck jumps two slides.
  ///  - the delta climbing back up means a new push: Chrome coalesces touchpad
  ///    events per frame, so a tail's magnitudes fluctuate and every dip reads
  ///    as a push.
  ///  - silence means the gesture ended: on a Windows precision touchpad the
  ///    tail can arrive as an unbroken run of 1px events with no gap anywhere,
  ///    so it never went quiet, `armed` never came back, and the deck moved one
  ///    slide per page load. Ignoring the small ones instead only moved the
  ///    problem: the tail sits above any low floor for about a second, so every
  ///    slide then sat dead that long before accepting anything.
  ///
  /// Neither the size nor the timing of what arrives can say whether a gesture
  /// is over, so nothing here asks. Only a delta big enough to be a deliberate
  /// push counts at all, and the rearm is a plain timer off the last move: by
  /// the time it fires, a tail is far below PUSH_FLOOR and cannot take a second
  /// slide, while a fresh flick opens well above it and lands at once.
  /// A mouse is unaffected — a notch is many times PUSH_FLOOR.
  onWheel(e) {
    if (!this.isVisible()) return;
    // A dialog does its own scrolling.
    if (e.target instanceof Element && e.target.closest(".modal:not([hidden])")) return;

    const direction = e.deltaY > 0 ? 1 : -1;
    if (this.canScrollInner(direction)) return;   // let the slide scroll itself

    e.preventDefault();

    if (Math.abs(e.deltaY) < this.PUSH_FLOOR) return;   // a fading tail, not a push
    if (this.locked || !this.armed) return;

    this.wheelAcc += e.deltaY;
    if (Math.abs(this.wheelAcc) < this.WHEEL_THRESHOLD) return;

    // The intent is spent either way — go() has taken it as a move or buffered
    // it — but the gesture is only used up if the deck really moved. Spending
    // `armed` on a refusal threw the whole flick away and made it take two.
    this.wheelAcc = 0;
    if (!this.go(this.index + direction)) return;

    this.armed = false;
    clearTimeout(this.rearmTimer);
    this.rearmTimer = setTimeout(() => this.rearm(), this.MOVE_COOLDOWN);
  },

  rearm() {
    this.armed = true;
    this.wheelAcc = 0;
  },

  onTouchStart(e) {
    this.touchY = e.touches[0].clientY;
    this.touchAt = performance.now();
  },

  onTouchEnd(e) {
    if (this.touchY === null) return;
    const delta = this.touchY - e.changedTouches[0].clientY;
    this.touchY = null;

    if (Math.abs(delta) < this.SWIPE_THRESHOLD) return;
    if (performance.now() - this.touchAt > 900) return;

    const direction = delta > 0 ? 1 : -1;
    if (this.canScrollInner(direction)) return;
    this.go(this.index + direction);
  },

  onKey(e) {
    if (!this.isVisible()) return;   // same fixed-position trap as startIntro()

    const tag = e.target?.tagName;
    if (tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT") return;

    const map = {
      ArrowDown: 1, PageDown: 1, ArrowUp: -1, PageUp: -1,
      " ": 1, Home: "first", End: "last",
    };
    const action = map[e.key];
    if (action === undefined) return;

    if (action === "first") { e.preventDefault(); this.go(0); return; }
    if (action === "last") { e.preventDefault(); this.go(this.slides.length - 1); return; }
    if (this.canScrollInner(action)) return;

    e.preventDefault();
    this.go(this.index + action);
  },
};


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

      // Only meaningful in deck mode: a hidden element has no boxes, so the
      // deck could not measure or animate anything until now.
      if (document.documentElement.classList.contains("deck-mode")) {
        requestAnimationFrame(() => {
          deck.remeasure();
          deck.apply(false);   // the slide-1 entrance starts now that it is visible
        });
      }
      musicBtn.classList.add("music-toggle--show");
      bgm.volume = 0.5;
      bgm.play().then(() => {
        musicBtn.classList.add("music-toggle--playing");
      }).catch(() => {});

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
      const d = b.dataset;
      title.textContent = d.qrTitle;
      img.src = d.qrImage;
      info.textContent = `${d.qrBank}\n${d.qrAccount}`;
      currentAccount = d.qrAccount;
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

// ===== Forms =====
// Posted with fetch, not as plain form posts: a full page reload would re-show
// the envelope gate and stop the music mid-page.
async function postForm(form, target, onSuccess) {
  target.innerHTML = `<p class="form__msg">Đang gửi...</p>`;
  try {
    const res = await fetch(form.action, {
      method: "POST",
      body: new FormData(form),
      headers: { "X-Requested-With": "fetch" },
    });
    if (res.status === 429) {
      target.innerHTML = `<p class="form__msg form__msg--err">Bạn gửi hơi nhanh, chờ một chút rồi thử lại nhé.</p>`;
      return;
    }
    if (!res.ok) throw new Error(res.status);
    target.innerHTML = await res.text();
    const msg = target.querySelector("[data-ok]");
    if (msg && msg.dataset.ok === "true") onSuccess(form, target);
  } catch {
    target.innerHTML = `<p class="form__msg form__msg--err">Có lỗi xảy ra, bạn thử lại nhé.</p>`;
  }
}

function bindRSVP() {
  const form = document.getElementById("rsvp-form");
  const msg = document.getElementById("rsvp-msg");
  if (!form) return;

  form.addEventListener("submit", (e) => {
    e.preventDefault();
    postForm(form, msg, (_f, target) => {
      const cell = target.querySelector("[data-celebrate]");
      if (cell && cell.dataset.celebrate === "true" && typeof confetti === "function") {
        confetti({ particleCount: 120, spread: 80, origin: { y: 0.7 } });
      }
    });
  });
}

function bindWishes() {
  const form = document.getElementById("wish-form");
  const msg = document.getElementById("wish-msg");
  if (!form) return;

  form.addEventListener("submit", (e) => {
    e.preventDefault();
    postForm(form, msg, (f, target) => {
      const refreshed = target.querySelector("#wishes-wall-refresh");
      const wall = document.getElementById("wishes-wall");
      if (refreshed && wall) {
        wall.replaceChildren(refreshed.content.cloneNode(true));
        wishToast.setWishes(readWishesFromDom());
      }
      f.reset();
      rainPetals(10);
    });
  });
}

function readWishesFromDom() {
  return Array.from(document.querySelectorAll("#wishes-list .wish")).map((el) => ({
    name: el.querySelector(".wish__name")?.textContent ?? "",
    message: el.querySelector(".wish__msg")?.textContent ?? "",
  }));
}

// ===== Tabs =====
function bindTabs() {
  document.querySelectorAll("[data-tabs]").forEach((group) => {
    const tabs = Array.from(group.querySelectorAll("[data-tab]"));
    const panels = Array.from(group.querySelectorAll("[data-panel]"));

    function select(key) {
      for (const tab of tabs) {
        const on = tab.dataset.tab === key;
        tab.classList.toggle("tabs__tab--active", on);
        tab.setAttribute("aria-selected", on ? "true" : "false");
      }
      for (const panel of panels) {
        panel.hidden = panel.dataset.panel !== key;
      }
      if (deck.slides?.length) deck.remeasure();
    }

    for (const tab of tabs) {
      tab.addEventListener("click", () => select(tab.dataset.tab));
    }
  });
}

// ===== Quiz =====
// Each .quiz block carries its own answer and replies, so questions can be
// added in the view without touching this file.
function bindQuiz() {
  document.querySelectorAll(".quiz").forEach((quiz) => {
    const msg = quiz.parentElement?.querySelector(".quiz__msg");
    const answer = quiz.dataset.quizAnswer;

    quiz.querySelectorAll("[data-quiz]").forEach((button) => {
      button.addEventListener("click", () => {
        const right = button.dataset.quiz === answer;
        if (msg) {
          msg.textContent = right ? quiz.dataset.quizCorrect : quiz.dataset.quizWrong;
          msg.classList.toggle("quiz__msg--ok", right);
        }
        if (right && typeof confetti === "function") {
          confetti({ particleCount: 80, spread: 60, origin: { y: 0.7 } });
        }
      });
    });
  });
}



// ===== Floating wish toast — stack of up to MAX, pushed one at a time =====
const wishToast = {
  el: null,
  wishes: [], order: [], index: 0,
  timer: null,
  paused: false, closed: false, started: false, gateOpen: false,
  MAX: 2,          // desktop / tablet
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
// The label dodges a few times, then pleads, and only then lets the guest pick
// it. Two things the port broke and this has to respect:
//  - the radio is `name="Attending" value="No"` now that it binds to the
//    AttendanceStatus enum. Selector attribute values are case-sensitive, so
//    the old lowercase selector matched nothing and the whole trick silently
//    stopped being wired up. Hence the `i` flags.
//  - it stays in flow and roams inside its own section with `transform` only.
//    It used to pin itself to the viewport with `position: fixed`, which broke
//    the moment an ancestor carried a transform: a transform makes that
//    ancestor the containing block for fixed descendants, and the label landed
//    a screenful away. Staying in flow is immune to that either way.
function bindRunawayNo() {
  const form = document.getElementById("rsvp-form");
  if (!form) return;
  const noRadio = form.querySelector('input[name="attending" i][value="no" i]');
  if (!noRadio) return;
  const noLabel = noRadio.closest(".radio");
  const noSpan = noLabel?.querySelector("span");
  if (!noSpan) return;

  // It may only roam where it stays visible: the slide clips its own overflow.
  const pen = noLabel.closest(".section-block__inner") ?? document.documentElement;
  const isTouch = window.matchMedia("(hover: none)").matches;

  const EASE = "transform 0.35s cubic-bezier(.34,1.56,.64,1)";
  const MAX_DODGES = 5;
  const PAD = 10;
  const HUD_PAD = 76;   // the slide counter is fixed over the bottom of the slide
  const TRIES = 14;
  const guiltMessages = [
    "🥺 Bạn chắc chứ?",
    "😢 Thật sự không đến được sao?",
    "😔 Mình hiểu rồi... cảm ơn bạn đã ghé.",
  ];

  let dodgeCount = 0;
  let guiltStep = 0;
  let lastDodgeTime = 0;
  let dx = 0, dy = 0;
  let home = null;

  noLabel.style.transition = EASE;
  noLabel.style.willChange = "transform";

  // Measured once, on the first dodge, while the label is still untransformed —
  // deriving it back out of a rotated box each time would drift a few pixels a
  // jump. A resize invalidates it instead.
  window.addEventListener("resize", () => { home = null; });

  function dodge(e) {
    if (!home) home = noLabel.getBoundingClientRect();
    noLabel.style.position = "relative";
    noLabel.style.zIndex = "5";

    const box = pen.getBoundingClientRect();
    const span = (lo, hi) => (hi < lo ? [0, 0] : [lo, hi]);
    const [loX, hiX] = span(box.left + PAD - home.left, box.right - PAD - home.right);
    const [loY, hiY] = span(box.top + PAD - home.top, box.bottom - HUD_PAD - home.bottom);

    const cx = home.left + home.width / 2;
    const cy = home.top + home.height / 2;
    const px = e?.clientX ?? cx;
    const py = e?.clientY ?? cy;
    const enough = Math.max(80, Math.min(180, box.width * 0.4));

    // Pick the spot that is furthest from both the pointer and the corner it
    // just left, so it never appears to hop in place.
    let best = { x: 0, y: 0, score: -1 };
    for (let i = 0; i < TRIES; i++) {
      const x = loX + Math.random() * (hiX - loX);
      const y = loY + Math.random() * (hiY - loY);
      const score = Math.min(
        Math.hypot(cx + x - px, cy + y - py),
        Math.hypot(x - dx, y - dy),
      );
      if (score > best.score) best = { x, y, score };
      if (score > enough) break;
    }

    dx = best.x;
    dy = best.y;
    const rot = (Math.random() - 0.5) * 18;
    noLabel.style.transform = `translate(${dx}px, ${dy}px) rotate(${rot}deg)`;
  }

  function settle() {
    dx = 0;
    dy = 0;
    noLabel.style.transform = "";
    noLabel.style.position = "";
    noLabel.style.zIndex = "";
  }

  function flee(e) {
    dodgeCount++;
    dodge(e);
    if (dodgeCount >= MAX_DODGES) setTimeout(settle, 700);
  }

  if (!isTouch) {
    noLabel.addEventListener("mouseenter", (e) => {
      if (dodgeCount >= MAX_DODGES) return;
      const now = performance.now();
      if (now - lastDodgeTime < 200) return;
      lastDodgeTime = now;
      flee(e);
    });
  }

  noLabel.addEventListener("click", (e) => {
    if (dodgeCount < MAX_DODGES) {
      e.preventDefault();
      flee(e);
      return;
    }
    // Out of dodges: plead once per click, then let the answer through.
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
