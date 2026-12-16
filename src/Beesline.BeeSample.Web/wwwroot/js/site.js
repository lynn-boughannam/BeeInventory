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

  // <bee-field> checklist: the search box hides non-matching rows; the count follows the ticked boxes.
  document.querySelectorAll('[data-bee-filter]').forEach((search) => {
    const list = document.getElementById(search.dataset.beeFilter);
    search.addEventListener('input', () => {
      const query = search.value.trim().toLowerCase();
      list.querySelectorAll('li').forEach((row) => {
        row.hidden = query !== '' && !row.textContent.toLowerCase().includes(query);
      });
    });
    // Enter in the search box filters; it must not submit the form.
    search.addEventListener('keydown', (event) => {
      if (event.key === 'Enter') {
        event.preventDefault();
      }
    });
  });
  document.querySelectorAll('[data-bee-count]').forEach((count) => {
    const list = document.getElementById(count.dataset.beeCount);
    list.addEventListener('change', () => {
      count.textContent = `${list.querySelectorAll('input:checked').length} selected`;
    });
  });

  // Receive delivery: show how the pieces add up while the user types (the server checks it again on save).
  document.querySelectorAll('[data-bee-weight-sum]').forEach((output) => {
    const form = output.closest('form');
    const quantity = form.querySelector('[name="QuantityGrams"]');
    const pieces = form.querySelector('[name="PieceCount"]');
    const weights = form.querySelector('[name="PieceWeights"]');
    const grams = (value) => `${value.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} g`;
    const toCents = (text) => Math.round(parseFloat(text) * 100);

    const update = () => {
      const total = toCents(quantity.value);
      const count = parseInt(pieces.value, 10);
      const typed = weights.value.split(/[\s;]+/).filter((w) => w !== '');
      output.classList.remove('text-success', 'text-danger');

      if (typed.length === 0) {
        if (!(total > 0) || !(count >= 1)) {
          output.textContent = 'Enter the quantity and the number of pieces to see how they split.';
          return;
        }
        const each = Math.floor(total / count);
        const last = total - each * (count - 1);
        if (each < 1) {
          output.textContent = 'That is less than 0.01 g per piece. Use fewer pieces.';
          output.classList.add('text-danger');
          return;
        }
        output.textContent = count === 1
          ? `1 piece of ${grams(total / 100)}.`
          : `Split equally: ${count} pieces of ${grams(each / 100)}${last === each ? '' : `, the last one ${grams(last / 100)}`}. Total ${grams(total / 100)}.`;
        return;
      }

      const cents = typed.map(toCents);
      const sum = cents.reduce((a, b) => a + (Number.isNaN(b) ? 0 : b), 0);
      const parts = [`${typed.length} ${typed.length === 1 ? 'weight' : 'weights'}, total ${grams(sum / 100)}`];
      if (total > 0) {
        parts[0] += ` of ${grams(total / 100)}`;
      }
      const problems = [];
      if (count >= 1 && typed.length !== count) {
        problems.push(`enter ${count} weights, one per piece`);
      }
      if (total > 0 && sum !== total) {
        const diff = Math.abs(total - sum) / 100;
        problems.push(sum < total ? `${grams(diff)} short` : `${grams(diff)} over`);
      }
      output.textContent = problems.length === 0
        ? `${parts[0]}. The pieces add up.`
        : `${parts[0]}: ${problems.join(', ')}.`;
      output.classList.add(problems.length === 0 ? 'text-success' : 'text-danger');
    };

    [quantity, pieces, weights].forEach((field) => field.addEventListener('input', update));
    update();
  });

  // Log a return: what the piece will have left, and whether it goes back in stock or is depleted.
  document.querySelectorAll('[data-bee-after-return]').forEach((output) => {
    const used = output.closest('form').querySelector('[name="UsedGrams"]');
    const remaining = Math.round(parseFloat(output.dataset.remaining) * 100);
    const grams = (cents) => `${(cents / 100).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} g`;
    const update = () => {
      output.classList.remove('text-success', 'text-danger');
      const cents = Math.round(parseFloat(used.value) * 100);
      if (used.value.trim() === '' || Number.isNaN(cents)) {
        output.textContent = `The piece has ${grams(remaining)} left. Enter 0 if it came back untouched.`;
      } else if (cents < 0 || cents > remaining) {
        output.textContent = `Enter 0 up to ${grams(remaining)}, what the piece had left.`;
        output.classList.add('text-danger');
      } else if (cents === remaining) {
        output.textContent = 'Nothing will be left: the piece will be depleted.';
      } else {
        output.textContent = `${grams(remaining - cents)} will be left. The piece goes back in stock.`;
        output.classList.add('text-success');
      }
    };
    used.addEventListener('input', update);
    update();
  });

  // Toasts from TempData (after a redirect).
  document.querySelectorAll('.toast[data-autoshow]').forEach((toast) => {
    window.bootstrap.Toast.getOrCreateInstance(toast).show();
  });
})();
