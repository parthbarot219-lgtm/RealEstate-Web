// @ts-check

/** @param {number} photoId @param {number} propertyId */
function deletePhoto(photoId, propertyId) {
  if (!confirm('Delete this photo?')) return;
  window.jQuery.post('/Property/DeletePhoto', { photoId: photoId, propertyId: propertyId }, function (result) {
    if (result.success) {
      window.jQuery('#photo-' + photoId).fadeOut(300, function () {
        var photo = document.getElementById('photo-' + photoId);
        if (photo) photo.remove();
      });
    }
  });
}

/** @param {number} photoId @param {number} propertyId */
function setPrimary(photoId, propertyId) {
  window.jQuery.post('/Property/SetPrimaryPhoto', { photoId: photoId, propertyId: propertyId }, function (result) {
    if (result.success) location.reload();
  });
}
