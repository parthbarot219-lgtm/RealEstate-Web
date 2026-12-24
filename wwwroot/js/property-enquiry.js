// @ts-check

(function () {
/** @param {string} language @returns {language is 'en'|'gu'|'hi'} */
function isFormLanguage(language) {
  return language === 'en' || language === 'gu' || language === 'hi';
}

/** @param {string} language */
function switchLang(language) {
  if (!isFormLanguage(language)) return;
  var translations = window.JMI18n[language];
  window.JMApplyLang(language);
  document.querySelectorAll('.lang-btn').forEach(function (button) {
    button.classList.toggle('active', button.getAttribute('data-language') === language);
  });
  document.querySelectorAll('option[data-i18n]').forEach(function (element) {
    var key = element.getAttribute('data-i18n');
    if (key && translations[key]) element.textContent = translations[key];
  });
}
window.switchLang = switchLang;

document.querySelectorAll('.lang-btn[data-language]').forEach(function (button) {
  button.addEventListener('click', function () {
    var language = button.getAttribute('data-language');
    if (language) switchLang(language);
  });
});

(function initializeEnquiryMedia() {
  const zoneElement = /** @type {HTMLDivElement|null} */ (document.getElementById('uploadZone'));
  const inputElement = /** @type {HTMLInputElement|null} */ (document.getElementById('mediaInput'));
  const gridElement = /** @type {HTMLDivElement|null} */ (document.getElementById('previewGrid'));
  const errorElementNode = /** @type {HTMLDivElement|null} */ (document.getElementById('uploadErrorMsg'));
  const clearElementNode = /** @type {HTMLDivElement|null} */ (document.getElementById('clearAllWrap'));
  if (zoneElement === null || inputElement === null || gridElement === null
      || errorElementNode === null || clearElementNode === null) return;
  /** @type {HTMLDivElement} */
  const zone = zoneElement;
  /** @type {HTMLInputElement} */
  const input = inputElement;
  /** @type {HTMLDivElement} */
  const grid = gridElement;
  /** @type {HTMLDivElement} */
  const errorElement = errorElementNode;
  /** @type {HTMLDivElement} */
  const clearElement = clearElementNode;

  /** @type {File[]} */
  var selectedFiles = [];
  var maxSize = 10 * 1024 * 1024;
  var allowedExtension = /\.(jpg|jpeg|png|webp|mp4|mov|webm)$/i;

  zone.addEventListener('dragover', function (event) {
    event.preventDefault();
    zone.classList.add('drag-over');
  });
  zone.addEventListener('dragleave', function () { zone.classList.remove('drag-over'); });
  zone.addEventListener('drop', function (event) {
    event.preventDefault();
    zone.classList.remove('drag-over');
    if (event.dataTransfer) handleFiles(event.dataTransfer.files);
  });
  input.addEventListener('change', function (event) {
    var target = event.currentTarget;
    if (!(target instanceof HTMLInputElement) || !target.files) return;
    handleFiles(target.files);
  });

  /** @param {FileList} files */
  function handleFiles(files) {
    var savedLanguage = localStorage.getItem('jm_lang') || 'en';
    var language = isFormLanguage(savedLanguage) ? savedLanguage : 'en';
    var translations = window.JMI18n[language];
    errorElement.style.display = 'none';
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
    grid.appendChild(item);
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
  var clearButton = clearElement.querySelector('[data-clear-media]');
  if (clearButton instanceof HTMLButtonElement) {
    clearButton.addEventListener('click', clearAllFiles);
  }
  window.clearAllFiles = clearAllFiles;

  function renderPreviews() {
    grid.querySelectorAll('img, video').forEach(function (element) {
      if ((element instanceof HTMLImageElement || element instanceof HTMLVideoElement)
          && element.src.indexOf('blob:') === 0) URL.revokeObjectURL(element.src);
    });
    grid.innerHTML = '';
    selectedFiles.forEach(function (file, index) { addPreview(file, index); });
    clearElement.style.display = selectedFiles.length ? 'block' : 'none';
  }

  function syncInputFiles() {
    if (typeof DataTransfer === 'undefined') {
      showError('Your browser cannot synchronize selected media. Select all files together using the file picker.');
      return;
    }
    try {
      var transfer = new DataTransfer();
      selectedFiles.forEach(function (file) { transfer.items.add(file); });
      input.files = transfer.files;
    } catch (error) {
      showError('Your browser could not prepare the selected media for upload. Please try the file picker or a supported browser.');
      console.error('Unable to synchronize property enquiry media files.', error);
    }
  }

  /** @param {string} message */
  function showError(message) {
    errorElement.textContent = message;
    errorElement.style.display = 'block';
    setTimeout(function () { errorElement.style.display = 'none'; }, 5000);
  }

  var savedLanguage = localStorage.getItem('jm_lang') || 'en';
  switchLang(isFormLanguage(savedLanguage) ? savedLanguage : 'en');
})();
})();
