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
window.closeLightbox = closeLightbox;
document.addEventListener('keydown', function (event) {
  if (event.key === 'Escape') closeLightbox();
});
var lightboxImage = document.getElementById('lbImg');
if (lightboxImage) {
  lightboxImage.addEventListener('click', function (event) { event.stopPropagation(); });
}

