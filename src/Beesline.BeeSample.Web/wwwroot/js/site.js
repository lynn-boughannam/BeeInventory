// BeeSample shell behaviour. Keep this file small: page behaviour belongs in htmx attributes and tag helpers.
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

  // Grid rows with data-href open their record. Links and buttons inside the row keep their own behaviour.
  document.addEventListener('click', (event) => {
    const row = event.target.closest('tr[data-href]');
    if (!row || event.target.closest('a, button, input, select, textarea, label')) {
      return;
    }
    window.location.assign(row.dataset.href);
  });

  // <form-actions>: warn before leaving a changed form; "Saving…" and no double submit (LOOK_AND_FEEL §5).
  let submitting = false;
  const trackChange = (event) => {
    const form = event.target.form;
    if (form && form.querySelector('[data-bee-save]')) {
      form.dataset.dirty = 'true';
    }
  };
  document.addEventListener('input', trackChange);
  document.addEventListener('change', trackChange);

  document.addEventListener('submit', (event) => {
    const form = event.target;
    if (event.defaultPrevented || form.method.toLowerCase() !== 'post') {
      return;
    }
    // Client-side validation failed: stay on the form, keep the button usable.
    if (window.jQuery && window.jQuery.data(form, 'validator') && !window.jQuery(form).valid()) {
      return;
    }
    submitting = true;
    form.querySelectorAll('[data-pending-label]').forEach((button) => {
      button.dataset.idleLabel = button.textContent;
      button.disabled = true;
      button.textContent = button.dataset.pendingLabel;
    });
  });

  window.addEventListener('beforeunload', (event) => {
    if (!submitting && document.querySelector('form[data-dirty="true"]')) {
      event.preventDefault();
      event.returnValue = '';
    }
  });

  // Back/forward cache: a page restored after submitting must be usable again.
  window.addEventListener('pageshow', (event) => {
    if (event.persisted) {
      submitting = false;
      document.querySelectorAll('[data-pending-label][data-idle-label]').forEach((button) => {
        button.disabled = false;
        button.textContent = button.dataset.idleLabel;
      });
    }
  });

  // <confirm-button>: fill the shared dialog from the button that opened it.
  const dialog = document.getElementById('bee-confirm');
  if (dialog) {
    dialog.addEventListener('show.bs.modal', (event) => {
      const data = event.relatedTarget ? event.relatedTarget.dataset : {};
      const form = dialog.querySelector('[data-confirm-form]');
      const message = dialog.querySelector('[data-confirm-message]');
      const reason = dialog.querySelector('[data-confirm-reason]');
      const reasonInput = reason.querySelector('textarea');
      const submit = dialog.querySelector('[data-confirm-submit]');

      form.action = data.confirmUrl;
      dialog.querySelector('.modal-title').textContent = data.confirmTitle || 'Are you sure?';
      message.textContent = data.confirmMessage || '';
      message.hidden = !data.confirmMessage;

      reason.hidden = !data.confirmReason;
      reasonInput.required = Boolean(data.confirmReason);
      reasonInput.value = '';
      reason.querySelector('label').textContent = data.confirmReason || '';
      reason.querySelector('[data-confirm-reason-help]').textContent = data.confirmReasonHelp || '';

      submit.disabled = false;
      submit.textContent = data.confirmText || 'Confirm';
      submit.className = data.confirmDanger === 'false' ? 'btn btn-primary' : 'btn btn-danger';
    });
    dialog.addEventListener('shown.bs.modal', () => {
      const reason = dialog.querySelector('[data-confirm-reason]');
      (reason.hidden ? dialog.querySelector('[data-confirm-submit]') : reason.querySelector('textarea')).focus();
    });
  }

  // Toasts from TempData (after a redirect).
  document.querySelectorAll('.toast[data-autoshow]').forEach((toast) => {
    window.bootstrap.Toast.getOrCreateInstance(toast).show();
  });
})();
