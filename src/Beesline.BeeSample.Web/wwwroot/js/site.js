// BeeSample shell behaviour. Keep this file small: page behaviour belongs in htmx attributes.
(() => {
  'use strict';

  // Sidebar collapse, remembered in a cookie so the server renders the right width (LOOK_AND_FEEL §1).
  const toggle = document.querySelector('[data-sidebar-toggle]');
  const sidebar = document.getElementById('sidebar');
  if (toggle && sidebar) {
    toggle.addEventListener('click', () => {
      const collapsed = sidebar.classList.toggle('is-collapsed');
      document.cookie = `bee-sidebar=${collapsed ? 'collapsed' : 'expanded'}; path=/; max-age=31536000; samesite=lax; secure`;
      toggle.setAttribute('aria-label', collapsed ? 'Expand sidebar' : 'Collapse sidebar');
    });
  }
})();
