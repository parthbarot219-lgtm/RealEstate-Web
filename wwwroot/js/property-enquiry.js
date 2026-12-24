// @ts-check

(function () {
/** @param {string} language @returns {language is ('en'|'gu'|'hi')} */
function isFormLanguage(language) {
  return language === 'en' || language === 'gu' || language === 'hi';
}

/** @param {string} language */
function switchLang(language) {
  var selectedLanguage = isFormLanguage(language) ? language : 'en';
  var translations = window.JMI18n[selectedLanguage];
  window.JMApplyLang(selectedLanguage);
  document.querySelectorAll('.lang-btn').forEach(function (button) {
    button.classList.toggle('active', button.getAttribute('data-language') === selectedLanguage);
  });
  document.querySelectorAll('option[data-i18n]').forEach(function (element) {
    var key = element.getAttribute('data-i18n');
    if (key && translations[key]) element.textContent = translations[key];
  });
}
window.switchLang = switchLang;

(function initializePriceFields() {
  const purpose = document.getElementById('propertyPurposeSelect');
  if (!(purpose instanceof HTMLSelectElement)) return;
  const purposeSelect = purpose;

  function applyPurpose() {
    var sale = purposeSelect.value === 'For Sale' || purposeSelect.value === 'For Sale & Rent';
    var rent = purposeSelect.value === 'For Rent' || purposeSelect.value === 'For Sale & Rent';
    /** @type {Array<[string, boolean]>} */
    var visibility = [
      ['.enquiry-sale-price', sale],
      ['.enquiry-rent-price', rent],
      ['.enquiry-rent-maintenance', rent]
    ];
    visibility.forEach(function (entry) {
      var container = document.querySelector(entry[0]);
      if (!(container instanceof HTMLElement)) return;
      container.style.display = entry[1] ? '' : 'none';
      container.querySelectorAll('input').forEach(function (input) {
        input.disabled = !entry[1];
      });
    });
  }

  purposeSelect.addEventListener('change', applyPurpose);
  applyPurpose();
})();

document.querySelectorAll('.lang-btn[data-language]').forEach(function (button) {
  button.addEventListener('click', function () {
    var language = button.getAttribute('data-language');
    if (language) switchLang(language);
  });
});

(function initializeEnquiryMedia() {
  const zone = document.getElementById('uploadZone');
  const input = document.getElementById('mediaInput');
  const grid = document.getElementById('previewGrid');
  const errorElement = document.getElementById('uploadErrorMsg');
  const clearElement = document.getElementById('clearAllWrap');
  if (!(zone instanceof HTMLDivElement) || !(input instanceof HTMLInputElement)
      || !(grid instanceof HTMLDivElement) || !(errorElement instanceof HTMLDivElement)
      || !(clearElement instanceof HTMLDivElement)) return;
  const mediaZone = zone;
  const mediaInput = input;
  const previewGrid = grid;
  const uploadError = errorElement;
  const clearAllElement = clearElement;

  /** @type {File[]} */
  var selectedFiles = [];
  var maxSize = 10 * 1024 * 1024;
  var allowedExtension = /\.(jpg|jpeg|png|webp|mp4|mov|webm)$/i;

  mediaZone.addEventListener('dragover', function (event) {
    event.preventDefault();
    mediaZone.classList.add('drag-over');
  });
  mediaZone.addEventListener('dragleave', function () { mediaZone.classList.remove('drag-over'); });
  mediaZone.addEventListener('drop', function (event) {
    event.preventDefault();
    mediaZone.classList.remove('drag-over');
    if (event.dataTransfer) handleFiles(event.dataTransfer.files);
  });
  mediaInput.addEventListener('change', function (event) {
    var target = event.currentTarget;
    if (!(target instanceof HTMLInputElement) || !target.files) return;
    handleFiles(target.files);
  });

  /** @param {FileList} files */
  function handleFiles(files) {
    var savedLanguage = localStorage.getItem('jm_lang') || 'en';
    var language = isFormLanguage(savedLanguage) ? savedLanguage : 'en';
    var translations = window.JMI18n[language];
    uploadError.style.display = 'none';
    Array.from(files).forEach(function (file) {
      if (!(file instanceof File)) return;
      if (!allowedExtension.test(file.name)) {
        showError(translations.uploadError);
        return;
      }
      if (file.size > maxSize) {
        showError(file.name + ': ' + translations.uploadSizeError);
        return;
      }
      var duplicate = selectedFiles.some(function (selected) {
        return selected.name === file.name && selected.size === file.size;
      });
      if (!duplicate) selectedFiles.push(file);
    });
    syncInputFiles();
    renderPreviews();
  }

  /** @param {File} file @param {number} index */
  function addPreview(file, index) {
    var item = document.createElement('div');
    item.className = 'preview-item';
    item.id = 'preview-' + index;
    if (/\.(mp4|mov|webm)$/i.test(file.name)) {
      var video = document.createElement('video');
      video.className = 'vid-thumb';
      video.src = URL.createObjectURL(file);
      video.controls = true;
      video.muted = true;
      item.appendChild(video);
    } else {
      var image = document.createElement('img');
      image.src = URL.createObjectURL(file);
      item.appendChild(image);
    }

    var name = document.createElement('div');
    name.className = 'file-name';
    name.title = file.name;
    name.textContent = file.name;
    item.appendChild(name);

    var removeButton = document.createElement('button');
    removeButton.type = 'button';
    removeButton.className = 'remove-btn';
    removeButton.innerHTML = '&times;';
    removeButton.dataset.idx = String(index);
    removeButton.addEventListener('click', function (event) {
      var target = event.currentTarget;
      if (target instanceof HTMLButtonElement) removeFile(Number(target.dataset.idx));
    });
    item.appendChild(removeButton);
    previewGrid.appendChild(item);
  }

  /** @param {number} index */
  function removeFile(index) {
    if (!Number.isInteger(index) || index < 0 || index >= selectedFiles.length) return;
    var item = document.getElementById('preview-' + index);
    if (item) {
      var preview = item.querySelector('img, video');
      if ((preview instanceof HTMLImageElement || preview instanceof HTMLVideoElement)
          && preview.src.indexOf('blob:') === 0) URL.revokeObjectURL(preview.src);
    }
    selectedFiles.splice(index, 1);
    syncInputFiles();
    renderPreviews();
  }

  function clearAllFiles() {
    selectedFiles = [];
    syncInputFiles();
    renderPreviews();
  }
  var clearButton = clearAllElement.querySelector('[data-clear-media]');
  if (clearButton instanceof HTMLButtonElement) {
    clearButton.addEventListener('click', clearAllFiles);
  }
  window.clearAllFiles = clearAllFiles;

  function renderPreviews() {
    previewGrid.querySelectorAll('img, video').forEach(function (element) {
      if ((element instanceof HTMLImageElement || element instanceof HTMLVideoElement)
          && element.src.indexOf('blob:') === 0) URL.revokeObjectURL(element.src);
    });
    previewGrid.innerHTML = '';
    selectedFiles.forEach(function (file, index) { addPreview(file, index); });
    clearAllElement.style.display = selectedFiles.length ? 'block' : 'none';
  }

  function syncInputFiles() {
    if (typeof DataTransfer === 'undefined') {
      showError('Your browser cannot synchronize selected media. Select all files together using the file picker.');
      return;
    }
    try {
      var transfer = new DataTransfer();
      selectedFiles.forEach(function (file) { transfer.items.add(file); });
      mediaInput.files = transfer.files;
    } catch (error) {
      showError('Your browser could not prepare the selected media for upload. Please try the file picker or a supported browser.');
      console.error('Unable to synchronize property enquiry media files.', error);
    }
  }

  /** @param {string} message */
  function showError(message) {
    uploadError.textContent = message;
    uploadError.style.display = 'block';
    setTimeout(function () { uploadError.style.display = 'none'; }, 5000);
  }

  var savedLanguage = localStorage.getItem('jm_lang') || 'en';
  switchLang(isFormLanguage(savedLanguage) ? savedLanguage : 'en');
})();
})();
