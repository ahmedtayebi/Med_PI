// Officina browser glue: keyboard shortcuts, barcode scanner detection, preferences, dialogs.
// Kept tiny and dependency-free on purpose.
(function () {
  "use strict";

  const PREFS = "officina.prefs";
  // A scanner "types" a whole code in a burst: keys arrive far faster than a human types.
  const SCAN_MAX_GAP_MS = 45;
  const SCAN_MIN_LENGTH = 8;

  let bridge = null;
  const scan = { buffer: "", last: 0, target: null, before: null };

  function readPrefsObject() {
    try { return JSON.parse(localStorage.getItem(PREFS) || "{}") || {}; } catch { return {}; }
  }

  function resetScan() {
    scan.buffer = ""; scan.target = null; scan.before = null;
  }

  function isEditable(el) {
    if (!el) return false;
    const tag = el.tagName;
    return tag === "INPUT" || tag === "TEXTAREA" || el.isContentEditable;
  }

  function onKeyDown(e) {
    if (!bridge) return;

    // Ctrl+K / Cmd+K: command bar, from anywhere.
    if ((e.ctrlKey || e.metaKey) && !e.altKey && (e.key === "k" || e.key === "K")) {
      e.preventDefault();
      bridge.invokeMethodAsync("OnCommandBar");
      return;
    }

    // Ctrl+Z outside text fields: undo the last action.
    if ((e.ctrlKey || e.metaKey) && !e.shiftKey && (e.key === "z" || e.key === "Z") && !isEditable(document.activeElement)) {
      e.preventDefault();
      bridge.invokeMethodAsync("OnUndo");
      return;
    }

    // "/" opens search when not typing.
    if (e.key === "/" && !isEditable(document.activeElement) && !e.ctrlKey && !e.metaKey) {
      e.preventDefault();
      bridge.invokeMethodAsync("OnCommandBar");
      return;
    }

    if (e.ctrlKey || e.metaKey || e.altKey) return;

    const now = performance.now();
    if (/^[0-9]$/.test(e.key)) {
      if (now - scan.last > SCAN_MAX_GAP_MS) {
        resetScan();
        const el = document.activeElement;
        if (isEditable(el) && "value" in el) {
          scan.target = el;
          scan.before = el.value;
        }
      }
      scan.buffer += e.key;
      scan.last = now;
      return;
    }

    if (e.key === "Enter" && scan.buffer.length >= SCAN_MIN_LENGTH && now - scan.last <= SCAN_MAX_GAP_MS * 2) {
      const code = scan.buffer;
      // Remove the digits the scanner typed into a field (the command bar keeps them: it searches codes).
      if (scan.target && scan.before !== null && !scan.target.hasAttribute("data-accepts-scan")) {
        scan.target.value = scan.before;
        scan.target.dispatchEvent(new Event("input", { bubbles: true }));
      }
      e.preventDefault();
      e.stopPropagation();
      resetScan();
      bridge.invokeMethodAsync("OnScan", code);
      return;
    }

    if (e.key !== "Shift") resetScan();
  }

  window.officina = {
    init(dotnet) {
      bridge = dotnet;
      document.addEventListener("keydown", onKeyDown, true);
    },

    applyDocument(lang, dir, theme) {
      const root = document.documentElement;
      root.lang = lang;
      root.dir = dir;
      root.dataset.theme = theme;
      const meta = document.querySelector('meta[name="theme-color"]');
      if (meta) meta.content = theme === "garde" ? "#07100D" : "#0D3A2D";
    },

    readPrefs() {
      const p = readPrefsObject();
      return [p.lang || "fr", p.theme || "jour"];
    },

    savePref(key, value) {
      try {
        const p = readPrefsObject();
        p[key] = value;
        localStorage.setItem(PREFS, JSON.stringify(p));
      } catch { /* private mode: preferences simply do not persist */ }
    },

    showDialog(dialog) {
      if (dialog && !dialog.open) {
        dialog.__opener = document.activeElement;
        dialog.showModal();
      }
    },

    closeDialog(dialog) {
      if (dialog && dialog.open) {
        dialog.close();
        const opener = dialog.__opener;
        if (opener && document.contains(opener)) opener.focus({ preventScroll: true });
      }
    },

    focus(el) { if (el && el.focus) el.focus({ preventScroll: false }); },

    focusSelector(selector) {
      const el = document.querySelector(selector);
      if (el) el.focus();
    },

    scrollIntoView(selector) {
      const el = document.querySelector(selector);
      if (el) el.scrollIntoView({ block: "nearest", behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth" });
    },
  };
})();
