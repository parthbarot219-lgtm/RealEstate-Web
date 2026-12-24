// @ts-check

(function initializePropertyForm() {
  var radioElements = document.querySelectorAll('.purpose-radio');
  if (!radioElements.length) return;
  /** @type {NodeListOf<HTMLInputElement>} */ (radioElements).forEach(function (radio) {
    radio.addEventListener('change', function (event) {
      var target = event.currentTarget;
      if (target instanceof HTMLInputElement) applyPurpose(target.value);
    });
  });
  /** @type {NodeListOf<HTMLLabelElement>} */ (document.querySelectorAll('.purpose-option')).forEach(function (label) {
    label.addEventListener('click', function (event) {
      var target = event.currentTarget;
      if (!(target instanceof HTMLLabelElement)) return;
      var radio = target.querySelector('input.purpose-radio');
      if (radio instanceof HTMLInputElement) {
        radio.checked = true;
        applyPurpose(radio.value);
      }
    });
  });
  ['expectedPriceInput', 'expectedRentInput'].forEach(function (id) {
    var input = document.getElementById(id);
    if (input instanceof HTMLInputElement) input.addEventListener('input', function () {
      var selected = document.querySelector('input.purpose-radio:checked');
      if (selected instanceof HTMLInputElement) updatePricingSummary(selected.value);
    });
  });
  var selected = document.querySelector('input.purpose-radio:checked');
  if (selected instanceof HTMLInputElement) applyPurpose(selected.value);
})();

/** @param {string} value */
function applyPurpose(value) {
  var showSale = value === 'For Sale' || value === 'For Sale & Rent';
  var showRental = value === 'For Rent' || value === 'For Sale & Rent';
  /** @type {NodeListOf<HTMLLabelElement>} */ (document.querySelectorAll('.purpose-option')).forEach(function (option) {
    var radio = option.querySelector('input.purpose-radio');
    var active = radio instanceof HTMLInputElement && radio.value === value;
    option.style.borderColor = active ? 'var(--primary)' : '#dee2e6';
    option.style.background = active ? '#f0f4ff' : '';
    option.style.fontWeight = active ? '600' : '';
  });
  document.querySelectorAll('.purpose-sale').forEach(function (element) {
    if (element instanceof HTMLElement) element.style.display = showSale ? 'block' : 'none';
  });
  document.querySelectorAll('.purpose-rental').forEach(function (element) {
    if (element instanceof HTMLElement) element.style.display = showRental ? 'block' : 'none';
  });
  var price = document.getElementById('expectedPriceInput');
  var rent = document.getElementById('expectedRentInput');
  if (price instanceof HTMLInputElement) price.required = showSale;
  if (rent instanceof HTMLInputElement) rent.required = showRental;
  updatePricingSummary(value);
}

/** @param {string} value */
function updatePricingSummary(value) {
  var priceInput = document.getElementById('expectedPriceInput');
  var rentInput = document.getElementById('expectedRentInput');
  var price = priceInput instanceof HTMLInputElement ? parseFloat(priceInput.value) || 0 : 0;
  var rent = rentInput instanceof HTMLInputElement ? parseFloat(rentInput.value) || 0 : 0;
  var html = '';
  if (value === 'For Sale') {
    html = price > 0
      ? '<span class="fw-bold text-primary fs-5">₹' + (price / 100000).toFixed(2) + ' L</span><br/><small class="text-muted">Selling price</small>'
      : '<small class="text-muted">Enter selling price above.</small>';
  } else if (value === 'For Rent') {
    html = rent > 0
      ? '<span class="fw-bold text-success fs-5">₹' + rent.toLocaleString('en-IN') + '/mo</span><br/><small class="text-muted">Monthly rent</small>'
      : '<small class="text-muted">Enter monthly rent above.</small>';
  } else if (value === 'For Sale & Rent') {
    html = (price > 0 ? '<div><span class="fw-bold text-primary">₹' + (price / 100000).toFixed(2) + ' L</span> <small class="text-muted">sale</small></div>' : '')
      + (rent > 0 ? '<div><span class="fw-bold text-success">₹' + rent.toLocaleString('en-IN') + '/mo</span> <small class="text-muted">rent</small></div>' : '')
      + (!price && !rent ? '<small class="text-muted">Enter prices above.</small>' : '');
  }
  var summary = document.getElementById('pricingSummary');
  if (summary) summary.innerHTML = html || '<div class="text-muted small">Select a purpose first.</div>';
}
