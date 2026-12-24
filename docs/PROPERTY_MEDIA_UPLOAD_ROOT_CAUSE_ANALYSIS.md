# Property Media Upload Root-Cause Analysis

## 1. Project architecture overview

ASP.NET Core MVC (.NET 9) with Dapper repositories over SQL Server. Property media is uploaded by `ImageKitService` to the configured ImageKit account; the application stores ImageKit IDs/URLs and ownership metadata in SQL tables. `PropertyEnquiryController` is public, while `PropertyController` and `EnquiryAdminController` require authentication.

## 2. Complete image upload flow

`Views/PropertyEnquiry/Index.cshtml` renders a `multipart/form-data` form with `<input name="photos" multiple>`. Its JavaScript previews selected images locally, permits removal, and reassigns the retained `File` objects to the input using `DataTransfer`; it does not upload files before submit. The POST action binds `List<IFormFile>? photos`, saves the enquiry, validates each file, uploads it through `ImageKitService.UploadFormFileAsync`, then inserts the returned ImageKit IDs/URLs in `PropertyEnquiryPhotos`. The detail action loads those records. Conversion copies the references into `PropertyPhotos`; property detail/edit/share/list/matching surfaces retrieve those records or their primary URL.

## 3. Complete video upload flow

Videos use the same `photos` multipart field and ImageKit service/media tables; `FileType` distinguishes `video` from `image`. Current form accept lists and ImageKit settings both include MP4, MOV and WEBM (the settings also allow AVI). Admin enquiry detail, property details and property share render uploaded videos using HTML5 video controls. ShareData includes uploaded video URLs. Actual provider playback has not been tested.

## 4. All modules where media uploads are used

| Module | Controller / action | View / model | Upload/storage | Database / retrieval / display | Status from source |
|---|---|---|---|---|---|
| Public property enquiry | `PropertyEnquiryController.Index` POST | `Views/PropertyEnquiry/Index.cshtml`, `PropertyEnquiry` + `PropertyEnquiryPhoto` | Multipart `photos`; ImageKit service | `PropertyEnquiryPhotos`; loaded by `GetPropertyEnquiryByIdAsync`; shown in admin detail | Binding path is wired; actual network/provider/DB result NOT VERIFIED |
| Admin enquiry list | `EnquiryAdminController.PropertyEnquiries` | `Views/EnquiryAdmin/PropertyEnquiries.cshtml`, `PropertyEnquiry` | None | `sp_GetAllPropertyEnquiries` counts `PropertyEnquiryPhotos.PhotoId` | Count depends on successful insert and deployed procedure schema; live count NOT VERIFIED |
| Admin enquiry detail | `EnquiryAdminController.PropertyEnquiryDetails` | `Views/EnquiryAdmin/PropertyEnquiryDetails.cshtml` | None | `PropertyEnquiryPhotos`; images and videos render with `<img>`/HTML5 `<video>` | Source path present; live DB/provider behavior NOT VERIFIED |
| Property add/edit | `PropertyController.Create/Edit`, `UploadPhoto` | `Views/Property/Create.cshtml`, `Edit.cshtml`, `Property` / `PropertyPhoto` | Multipart form and server/AJAX upload through ImageKit | `PropertyPhotos`; `GetByIdAsync`; edit/gallery and delete/set-primary actions | Error feedback and cleanup on DB insert failure present; live upload NOT VERIFIED |
| Property details/gallery | `PropertyController.Details` | `Views/Property/Details.cshtml` | None | `PropertyPhotos` from `GetByIdAsync`; image thumbnails and HTML5 video controls | Source path present; live DB/provider behavior NOT VERIFIED |
| Property share/public profile | `PropertyController.Share`, `ShareData`, `SharePdf` | `Views/Property/Share.cshtml`, `PropertyShareViewModel` | None | `PropertyPhotos` loaded with property; share profile displays uploaded videos and ShareData exposes their URLs | Uploaded video display is present; SharePdf does not embed uploaded media |
| Property list and smart matching | `PropertyRepository.GetAllAsync`, `GetForMatchingAsync` | Property list/matching views; `Property.PrimaryPhoto` | None | Primary image selected from `PropertyPhotos` | Image URL selection supports ImageKit URL; no video feature found |
| Customer enquiry/profile, broker, deals, reports, dashboard | Search of controllers, repositories, services and views | — | No media upload implementation found | No direct media table use found | No existing media upload/display usage found in searched application source |

## 5. Frontend investigation

- The public enquiry form has `enctype="multipart/form-data"`, a multiple file input named `photos`, image/video preview, remove and clear controls. The input is not disabled and no submit handler clears it. JavaScript sets `input.value = ''` after copying each file list into `selectedFiles`; `syncInputFiles()` then restores retained files with `DataTransfer`, so the files remain part of the eventual native form submission.
- Preview is local-only; transmission happens on normal POST. The preview does not prove a successful upload.
- Current enquiry/create/edit UI advertises and enforces a 10 MB per-file limit, matching `ImageKit.MaxFileSizeMB` in appsettings.
- Current UI accept lists and configuration support JPG/JPEG/PNG/WEBP images and MP4/MOV/WEBM video; configuration additionally permits AVI.
- The Kestrel and multipart aggregate request limits are 500 MB. No IIS-specific limit was found in the inspected project.

## 6. Backend investigation

- The enquiry POST saves the enquiry first, then validates and uploads each file and inserts one media row for each successful ImageKit result.
- Validation checks filename extension and byte size, but does not inspect content/MIME. File size and extension are otherwise checked before sending to ImageKit.
- The enquiry confirmation differentiates successful enquiry receipt from partial media upload failure and lists user-facing errors.
- ImageKit provider exceptions are logged server-side; the upload service returns a generic user-safe failure message rather than raw exception details.
- Property add/edit report media errors through TempData; the AJAX upload endpoint returns a failure response when upload or persistence fails.
- If media DB insertion fails after cloud upload, enquiry/property upload paths attempt to delete the remote object and log cleanup failures.
- Conversion uses a SQL transaction for property creation, ordered metadata/reference copy and enquiry status/link update; it locks/checks conversion state to reject repeats/concurrent conversion. Integration rollback behavior is not covered by the current tests.

## 7. Database investigation

- `Database/01_CreateDatabase.sql` defines `PropertyPhotos` with `PhotoId` primary key, `PropertyId` FK to `Properties` (`ON DELETE CASCADE`), file name/path, primary flag and sort order. It defines `PropertyEnquiryPhotos` with `PhotoId` primary key, `EnquiryId` FK to `PropertyEnquiries` (`ON DELETE CASCADE`), file name/path and upload date.
- `Database/05_ImageKitColumns.sql` / `RUN_ALL_MIGRATIONS.sql` add `IkFileId`, `IkFileUrl` and `FileType` to both media tables. Property media also has `IsPrimary`/`SortOrder`; no separate `PropertyVideos` table exists. Video is stored as a `FileType='video'` row in the corresponding photo table.
- `sp_GetAllPropertyEnquiries` counts joined media rows. The detail repository separately queries media by `EnquiryId`.
- The live SQL Server schema, migration status, records, duplicate/missing relationships and actual photo count were NOT VERIFIED; no database connection/session was available in this audit.

## 8. Physical storage investigation

The source uses ImageKit remote/cloud storage (`ImageKitService`, configured endpoint `https://ik.imagekit.io/jo8ywiftc`). It does not write uploaded content to local disk or `wwwroot`; `FilePath` is set to an empty string for new uploads and retained as a legacy fallback. Physical existence, returned URLs, provider account state, playback/range behavior and access policy are NOT VERIFIED because the local app is unavailable and no controlled provider-backed submission was performed. These are cloud URLs, not private local uploads.

## 9. File retrieval and display investigation

- Enquiry detail reads `PropertyEnquiryPhotos` and uses `IkFileUrl` first, then legacy `FilePath`.
- Property detail/edit loads `PropertyPhotos`; property list/matching selects `COALESCE(IkFileUrl, FilePath)` for the primary record.
- Property details/edit retrieve property media and display image thumbnails and HTML5 video controls; edit provides media management actions.
- Share profile displays image media and uploaded videos; ShareData returns the primary image URL and uploaded video URLs. Share PDF does not embed uploaded media.
- Public property share is an unauthenticated route and exposes property media URLs by design; the configured ImageKit URLs are public CDN links. No authorization model for private media is implemented.

## 10. Findings and current status

| Finding | Current evidence/status |
|---|---|
| UI/backend upload size mismatch | Resolved in current source: forms show/enforce 10 MB, matching ImageKit settings. |
| WEBM rejected despite being advertised | Resolved in current source: WEBM is allowed in ImageKit settings and form accept lists; validation test passes. |
| Upload failures were hidden or provider errors exposed | Resolved in current source: public/admin paths show safe errors; provider exceptions are logged internally. |
| Cloud object could be orphaned after media-row insertion failure | Compensating ImageKit deletion is attempted in enquiry and property upload paths; failure is logged. Not exercised against the real provider. |
| Uploaded videos absent in admin/property/share surfaces | Current admin details, property details and share page render uploaded videos; ShareData returns their URLs. SharePdf still does not embed media. |
| Conversion could be partial or repeated | Current repository source performs conversion in a transaction with a locked state check; no integration test currently verifies rollback/concurrency. |
| Live enquiry/property media count and FK state | NOT VERIFIED; no live database was available. Verify in a controlled test database. |
| Media object existence, URL reachability or playback | Source retrieval/display code is present, but cloud/browser behavior was not exercised; verify with test media in a controlled environment. |
| File content/MIME validation | Validation uses configured filename extensions and size but does not inspect content signatures; this is a limitation, not a confirmed cause of the reported issue. |

## 11. Failed upload stages

Current source validates non-empty files, configured extension and size; rejects provider failures with safe messages; persists ImageKit metadata; and attempts remote cleanup if media-row insertion fails. Automated validation tests cover allowed image/video extensions (including WEBM), unsupported extensions, empty files and files exceeding 10 MB. Not verified end-to-end: browser POST/model binding in a running session, actual ImageKit upload, SQL persistence/live relationships, cloud URL reachability or video playback.

## 12. Affected files and classes

`Controllers/EnquiryController.cs` (`PropertyEnquiryController`, `EnquiryAdminController`); `Controllers/PropertyController.cs`; `Services/ImageKitService.cs`; `Services/ImageKitSettings.cs`; `Models/AllModels.cs` (`PropertyEnquiry`, `PropertyEnquiryPhoto`, `PropertyPhoto`, `PropertyShareViewModel`); `Repositories/EnquiryRepository.cs`; `Repositories/PropertyRepository.cs`; views `PropertyEnquiry/Index.cshtml`, `PropertyEnquiry/Confirmation.cshtml`, `EnquiryAdmin/PropertyEnquiries.cshtml`, `EnquiryAdmin/PropertyEnquiryDetails.cshtml`, `Property/Create.cshtml`, `Property/Edit.cshtml`, `Property/Details.cshtml`, `Property/Share.cshtml`; `Program.cs`; database scripts `01_CreateDatabase.sql`, `05_ImageKitColumns.sql`, `RUN_ALL_MIGRATIONS.sql`.

## 13. Affected database tables and relationships

`PropertyEnquiryPhotos.EnquiryId -> PropertyEnquiries.EnquiryId` and `PropertyPhotos.PropertyId -> Properties.PropertyId` are the media ownership links. ImageKit file identifiers and URLs are stored on media rows after migration 05. No physical file path is created for newly uploaded media. The deployed schema and actual FK/data integrity remain NOT VERIFIED.

## 14. Existing functionality verified in current source

Multipart enquiry form with multi-file preview and model-binding field; configured server-side file validation; ImageKit upload wrapper; media metadata persistence/retrieval paths; enquiry/admin/property image and video display; property edit/media management; safe user-facing upload failures and best-effort cloud cleanup; primary image selection; conversion reference-copy and transaction; share-safe property view/data; and legacy `FilePath` fallback. These are source-level findings, not proof of a successful live upload.

## 15. Remaining work

No additional source-code defect from the listed findings was confirmed during this continuation, so application code/database schema were left unchanged. Remaining verification requires a controlled environment: real enquiry and property uploads, provider object/URL checks, database row/FK inspection, conversion rollback/concurrency checks, and route/auth regression checks. Current automated tests do not cover repository persistence, provider failures or conversion transactions.

## 16. Risks and backward compatibility

Keep existing `PropertyPhotos` and `PropertyEnquiryPhotos` tables, ImageKit IDs/URLs, legacy `FilePath` fallback and external URLs. No existing files or database rows should be deleted. Conversion transaction work must retain current IDs, order and metadata and must not move/delete enquiry rows. Do not run migrations against a live database as part of this source-only investigation.

## 17. Verification performed in this continuation

- Production project build: passed.
- Existing test project build: passed.
- `ImageKitServiceValidationTests`: 11 passed, 0 failed. Coverage includes allowed image/video extensions (including WEBM), unsupported extension, over-limit size and empty file.
- Source review confirmed flow wiring through enquiry submission, media persistence/retrieval, admin display, conversion, property details/edit and share. Source inspection is not an end-to-end upload test.
- No database records/schema, external ImageKit objects, network URLs, or authentication behavior were changed or tested. No controlled live submission/provider/database validation was available.

## 18. Remaining verification plan

Use a controlled test database and provider credentials to submit two images and one small video; verify the multipart payload, ImageKit objects, SQL media rows/ownership FKs, enquiry/admin rendering, conversion rollback/duplicate rejection, property details/edit/share playback and auth boundaries. Do not run these checks against production data.
