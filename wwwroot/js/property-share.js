// @ts-check

/** @param {string} url */
function switchMain(url) {
  var mainImage = document.getElementById('mainImg');
  if (mainImage instanceof HTMLImageElement) mainImage.src = url;
  var selectedUrl = new URL(url, document.baseURI).href;
  /** @type {NodeListOf<HTMLImageElement>} */ (document.querySelectorAll('.gallery-thumb')).forEach(function (thumb) {
    thumb.classList.toggle('active', thumb.src === selectedUrl);
  });
}

/** @param {string} url */
function openLightbox(url) {
  var image = document.getElementById('lbImg');
  var lightbox = document.getElementById('lightbox');
  if (image instanceof HTMLImageElement) image.src = url;
  if (lightbox instanceof HTMLDivElement) lightbox.classList.add('show');
  document.body.style.overflow = 'hidden';
}

function closeLightbox() {
  var lightbox = document.getElementById('lightbox');
  if (lightbox instanceof HTMLDivElement) lightbox.classList.remove('show');
  document.body.style.overflow = '';
}
document.addEventListener('keydown', function (event) {
  if (event.key === 'Escape') closeLightbox();
});
var lightboxImage = document.getElementById('lbImg');
if (lightboxImage) {
  lightboxImage.addEventListener('click', function (event) { event.stopPropagation(); });
}

(function initializeShareButton() {
  var config = document.getElementById('propertyShareConfig');
  if (!(config instanceof HTMLDivElement)) return;
  var message = config.dataset.message || '';
  var phone = config.dataset.phone || '';
  document.querySelectorAll('[data-share-whatsapp]').forEach(function (button) {
    button.addEventListener('click', function () { shareWhatsApp(message, phone); });
  });
})();

/** @param {string} message @param {string} rawPhone */
function shareWhatsApp(message, rawPhone) {
  var digits = rawPhone.replace(/\D/g, '');
  if (digits.length === 10) digits = '91' + digits;
  else if (digits.startsWith('0') && digits.length === 11) digits = '91' + digits.slice(1);
  var url = digits.length >= 10
    ? 'https://wa.me/' + digits + '?text=' + encodeURIComponent(message)
    : 'https://wa.me/?text=' + encodeURIComponent(message);
  window.open(url, '_blank');
}
