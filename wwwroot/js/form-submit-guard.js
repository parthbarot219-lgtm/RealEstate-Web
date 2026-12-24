// @ts-check

(function initializeFormSubmitGuard() {
  /** @type {WeakSet<HTMLFormElement>} */
  let submittedForms = new WeakSet();

  document.addEventListener('submit', function (event) {
    var form = event.target;
    if (!(form instanceof HTMLFormElement) || event.defaultPrevented || !form.checkValidity()) return;

    if (submittedForms.has(form)) {
      event.preventDefault();
      return;
    }

    submittedForms.add(form);
    form.querySelectorAll('button[type="submit"], input[type="submit"]').forEach(function (element) {
      if (element instanceof HTMLButtonElement || element instanceof HTMLInputElement) {
        if (!element.disabled) {
          element.disabled = true;
          element.dataset.submitGuardDisabled = 'true';
        }
      }
    });
  });

  window.addEventListener('pageshow', function () {
    submittedForms = new WeakSet();
    document.querySelectorAll('button[data-submit-guard-disabled], input[data-submit-guard-disabled]')
      .forEach(function (element) {
        if (element instanceof HTMLButtonElement || element instanceof HTMLInputElement) {
          element.disabled = false;
          delete element.dataset.submitGuardDisabled;
        }
      });
  });
})();
