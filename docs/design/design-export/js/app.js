/* ==========================================================================
   SLT / BeeSample: design export, light behaviour only.
   Nothing here talks to a server. Every action that saves data in the real
   app is a no-op here (see DESIGN_NOTES.md, "Not reproduced statically").
   Hooks are data-* attributes so the markup stays readable in Razor.
   ========================================================================== */
(function () {
  "use strict";

  var $ = function (sel, root) { return (root || document).querySelector(sel); };
  var $$ = function (sel, root) { return Array.prototype.slice.call((root || document).querySelectorAll(sel)); };

  /* Sidebar collapse (the app keeps this in a cookie; here localStorage) */
  var sidebar = $(".sidebar");
  if (sidebar) {
    if (localStorage.getItem("slt-sidebar") === "collapsed") sidebar.classList.add("is-collapsed");
    $$("[data-sidebar-toggle]").forEach(function (btn) {
      btn.addEventListener("click", function () {
        var collapsed = sidebar.classList.toggle("is-collapsed");
        btn.setAttribute("aria-label", collapsed ? "Expand sidebar" : "Collapse sidebar");
        localStorage.setItem("slt-sidebar", collapsed ? "collapsed" : "expanded");
      });
    });
  }

  /* Nav groups (Inventory, Orders, System Settings) */
  $$("[data-nav-group]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      var group = btn.closest(".nav-group");
      var open = group.classList.toggle("is-open");
      btn.setAttribute("aria-expanded", String(open));
    });
  });

  /* Mobile drawer */
  var drawer = $("#mobile-drawer");
  $$("[data-drawer-open]").forEach(function (b) { b.addEventListener("click", function () { drawer && drawer.classList.add("is-open"); }); });
  $$("[data-drawer-close]").forEach(function (b) { b.addEventListener("click", function () { drawer && drawer.classList.remove("is-open"); }); });

  /* Notification bell */
  $$("[data-bell-toggle]").forEach(function (btn) {
    btn.addEventListener("click", function (e) {
      e.stopPropagation();
      var bell = btn.closest(".bell");
      var open = bell.classList.toggle("is-open");
      btn.setAttribute("aria-expanded", String(open));
    });
  });
  document.addEventListener("click", function (e) {
    $$(".bell.is-open").forEach(function (bell) {
      if (!bell.contains(e.target)) {
        bell.classList.remove("is-open");
        $("[data-bell-toggle]", bell).setAttribute("aria-expanded", "false");
      }
    });
    $$(".col-picker.is-open").forEach(function (p) { if (!p.contains(e.target)) p.classList.remove("is-open"); });
  });

  /* Modals: [data-modal-open="id"], [data-modal-close], click on scrim, Escape */
  function closeModal(m) { m.classList.remove("is-open"); }
  $$("[data-modal-open]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      var m = document.getElementById(btn.getAttribute("data-modal-open"));
      if (!m) return;
      var title = btn.getAttribute("data-modal-body");
      if (title) { var t = $("[data-modal-body-slot]", m); if (t) t.textContent = title; }
      m.classList.add("is-open");
      var focus = $("textarea, input, button", m);
      if (focus) focus.focus();
    });
  });
  $$(".modal").forEach(function (m) {
    m.addEventListener("click", function (e) { if (e.target === m) closeModal(m); });
    $$("[data-modal-close]", m).forEach(function (b) { b.addEventListener("click", function () { closeModal(m); }); });
  });
  document.addEventListener("keydown", function (e) {
    if (e.key !== "Escape") return;
    $$(".modal.is-open").forEach(closeModal);
    $$(".bell.is-open").forEach(function (b) { b.classList.remove("is-open"); });
    $$(".col-picker.is-open").forEach(function (p) { p.classList.remove("is-open"); });
    if (drawer) drawer.classList.remove("is-open");
  });

  /* Inline show/hide: [data-toggle-target="id"] (checkout form, log usage, log return, restock...) */
  $$("[data-toggle-target]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      var el = document.getElementById(btn.getAttribute("data-toggle-target"));
      if (!el) return;
      el.hidden = !el.hidden;
      btn.setAttribute("aria-expanded", String(!el.hidden));
      var group = btn.getAttribute("data-toggle-hide");
      if (group) $$(group).forEach(function (x) { if (x !== el) x.hidden = true; });
    });
  });

  /* Discard-pieces mode on the sample detail page */
  $$("[data-discard-mode]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      var list = document.getElementById(btn.getAttribute("data-discard-mode"));
      var on = !list.classList.contains("is-discard-mode");
      list.classList.toggle("is-discard-mode", on);
      $$(".discard-check", list).forEach(function (c) { c.hidden = !on; });
      $$(".piece-actions", list).forEach(function (c) { c.hidden = on; });
      var form = document.getElementById(btn.getAttribute("data-discard-form"));
      if (form) form.hidden = !on;
      btn.textContent = on ? "Cancel" : "Discard pieces";
    });
  });

  /* Column picker: toggles [data-col] cells in the table named by data-table */
  $$(".col-picker").forEach(function (picker) {
    var table = document.getElementById(picker.getAttribute("data-table"));
    var boxes = $$("input[type=checkbox]", picker);
    var count = $(".count", picker);
    var save = $(".save-btn", picker);
    function apply() {
      var shown = 0;
      boxes.forEach(function (b) {
        if (b.checked) shown++;
        $$('[data-col="' + b.value + '"]', table).forEach(function (cell) { cell.hidden = !b.checked; });
      });
      if (count) count.textContent = shown + "/" + boxes.length;
      if (save) { save.classList.remove("is-saved"); save.disabled = false; save.textContent = "Save as my default"; }
      var reset = document.querySelector("[data-reset-view]");
      if (reset) reset.hidden = boxes.every(function (b) { return b.checked === b.hasAttribute("data-default"); });
    }
    $("[data-colpicker-toggle]", picker).addEventListener("click", function (e) {
      e.stopPropagation();
      picker.classList.toggle("is-open");
    });
    boxes.forEach(function (b) {
      b.addEventListener("change", function () {
        if (!boxes.some(function (x) { return x.checked; })) { b.checked = true; return; } // at least one column stays
        apply();
      });
    });
    var resetBtn = $("[data-cols-reset]", picker);
    if (resetBtn) resetBtn.addEventListener("click", function () { boxes.forEach(function (b) { b.checked = b.hasAttribute("data-default"); }); apply(); });
    var allBtn = $("[data-cols-all]", picker);
    if (allBtn) allBtn.addEventListener("click", function () { boxes.forEach(function (b) { b.checked = true; }); apply(); });
    if (save) save.addEventListener("click", function () { save.classList.add("is-saved"); save.disabled = true; save.textContent = "Saved as your default"; });
    $$("[data-reset-view]").forEach(function (r) { r.addEventListener("click", function (e) { e.preventDefault(); boxes.forEach(function (b) { b.checked = b.hasAttribute("data-default"); }); apply(); }); });
    apply();
  });

  /* Sorting on fake data: <a class="sort-link" data-sort="col" data-type="text|num|date"> */
  $$("table[data-sortable]").forEach(function (table) {
    var tbody = table.tBodies[0];
    $$(".sort-link", table).forEach(function (link) {
      link.addEventListener("click", function (e) {
        e.preventDefault();
        var key = link.getAttribute("data-sort");
        var type = link.getAttribute("data-type") || "text";
        var dir = link.classList.contains("is-active") && link.getAttribute("data-dir") === "asc" ? "desc" : "asc";
        $$(".sort-link", table).forEach(function (l) {
          l.classList.remove("is-active"); l.removeAttribute("data-dir");
          var a = $(".sort-arrow", l); if (a) a.textContent = "▲";
        });
        link.classList.add("is-active"); link.setAttribute("data-dir", dir);
        $(".sort-arrow", link).textContent = dir === "asc" ? "▲" : "▼";
        var rows = $$("tr", tbody).filter(function (r) { return !r.classList.contains("table-empty"); });
        rows.sort(function (a, b) {
          var ca = $('[data-col="' + key + '"]', a), cb = $('[data-col="' + key + '"]', b);
          var va = ca ? (ca.getAttribute("data-value") || ca.textContent.trim()) : "";
          var vb = cb ? (cb.getAttribute("data-value") || cb.textContent.trim()) : "";
          var r;
          if (type === "num") r = (parseFloat(va) || 0) - (parseFloat(vb) || 0);
          else r = va.localeCompare(vb, undefined, { numeric: true, sensitivity: "base" });
          return dir === "asc" ? r : -r;
        });
        rows.forEach(function (r) { tbody.appendChild(r); });
        var foot = document.querySelector("[data-sort-label]");
        if (foot) foot.textContent = link.getAttribute("data-label") + (dir === "asc" ? " (A→Z)" : " (Z→A)");
      });
    });
  });

  /* Client-side search on the fake rows: <form data-table-search="tableId"> */
  $$("form[data-table-search]").forEach(function (form) {
    var table = document.getElementById(form.getAttribute("data-table-search"));
    var input = $("input[type=search], input[type=text]", form);
    function run() {
      var q = input.value.trim().toLowerCase();
      var shown = 0;
      $$("tbody tr", table).forEach(function (r) {
        if (r.classList.contains("table-empty")) return;
        var hit = !q || r.textContent.toLowerCase().indexOf(q) !== -1 || (r.getAttribute("data-search") || "").toLowerCase().indexOf(q) !== -1;
        r.hidden = !hit; if (hit) shown++;
      });
      var empty = $(".table-empty", table);
      if (empty) empty.hidden = shown !== 0;
      var c = document.querySelector("[data-row-count]"); if (c) c.textContent = shown;
    }
    form.addEventListener("submit", function (e) { e.preventDefault(); run(); });
    var clear = $("[data-search-clear]", form);
    if (clear) clear.addEventListener("click", function (e) { e.preventDefault(); input.value = ""; run(); });
  });

  /* Clickable table rows */
  $$("tr[data-href]").forEach(function (r) {
    r.addEventListener("click", function (e) { if (!e.target.closest("a, button, input")) location.href = r.getAttribute("data-href"); });
  });

  /* Rack drill-down: drawers link to #shelf=H4, which swaps the rack for that cell's list */
  var rackView = $(".rack-view");
  if (rackView) {
    var route = function () {
      var m = /shelf=([A-J][1-5])/.exec(location.hash);
      var cell = m ? m[1] : null;
      var detail = cell ? $('[data-shelf-detail="' + cell + '"]') : null;
      $$("[data-shelf-detail]").forEach(function (d) { d.hidden = d !== detail; });
      rackView.hidden = !!detail;
      window.scrollTo(0, 0);
    };
    window.addEventListener("hashchange", route);
    route();
  }

  /* Piece weights: Auto / Manual segmented control, and the manual sum check */
  $$("input[name=pieceMode]").forEach(function (r) {
    r.addEventListener("change", function () {
      $$("[data-mode-panel]").forEach(function (p) { p.hidden = p.getAttribute("data-mode-panel") !== r.value; });
    });
  });
  var weights = $$(".piece-weight-input");
  if (weights.length) {
    var sumBadge = $("[data-weight-sum]");
    var target = parseFloat(sumBadge.getAttribute("data-target"));
    var check = function () {
      var s = weights.reduce(function (t, i) { return t + (parseFloat(i.value) || 0); }, 0);
      var ok = Math.abs(s - target) < 0.005;
      sumBadge.textContent = "Sum " + s.toFixed(2) + " g of " + target.toFixed(2) + " g";
      sumBadge.className = "badge " + (ok ? "badge-success" : "badge-danger");
    };
    weights.forEach(function (i) { i.addEventListener("input", check); });
    check();
  }

  /* Shelf row select updates its swatch */
  $$("select[data-swatch]").forEach(function (sel) {
    var sw = document.getElementById(sel.getAttribute("data-swatch"));
    var paint = function () { var o = sel.options[sel.selectedIndex]; sw.style.background = o.getAttribute("data-color") || "transparent"; };
    sel.addEventListener("change", paint); paint();
  });

  /* INCI checklist: filter + selected count */
  $$("[data-filter-list]").forEach(function (input) {
    var list = document.getElementById(input.getAttribute("data-filter-list"));
    input.addEventListener("input", function () {
      var q = input.value.trim().toLowerCase();
      $$("li", list).forEach(function (li) { li.hidden = q && li.textContent.toLowerCase().indexOf(q) === -1; });
    });
  });
  $$("[data-selected-count]").forEach(function (out) {
    var list = document.getElementById(out.getAttribute("data-selected-count"));
    var upd = function () { out.textContent = $$("input:checked", list).length + " selected"; };
    list.addEventListener("change", upd); upd();
  });

  /* CAS numbers: add / remove lilac chips */
  $$("[data-cas]").forEach(function (box) {
    var input = $("input", box), chips = $(".chip-row", box), empty = $(".cas-empty", box);
    var sync = function () { empty.hidden = chips.children.length > 0; };
    var add = function () {
      var v = input.value.trim(); if (!v) return;
      var chip = document.createElement("span");
      chip.className = "soft-chip";
      chip.innerHTML = '<span></span><button type="button" aria-label="Remove">×</button>';
      chip.firstChild.textContent = v;
      chips.appendChild(chip); input.value = ""; sync();
    };
    $("[data-cas-add]", box).addEventListener("click", add);
    input.addEventListener("keydown", function (e) { if (e.key === "Enter") { e.preventDefault(); add(); } });
    chips.addEventListener("click", function (e) { if (e.target.tagName === "BUTTON") { e.target.parentNode.remove(); sync(); } });
    sync();
  });

  /* Reference lists: inline rename */
  $$("[data-rename]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      var li = btn.closest("li");
      $(".ref-row", li).hidden = true; $(".ref-row-edit", li).hidden = false;
      $(".ref-row-edit input", li).focus();
    });
  });
  $$("[data-rename-cancel]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      var li = btn.closest("li");
      $(".ref-row", li).hidden = false; $(".ref-row-edit", li).hidden = true;
    });
  });

  /* Forms without an action are static: stop them reloading the page */
  $$("form:not([action])").forEach(function (f) {
    if (f.hasAttribute("data-table-search")) return;
    f.addEventListener("submit", function (e) { e.preventDefault(); });
  });
})();
