-- ============================================================
-- MIGRATION: Add ImageKit cloud storage fields
-- Run ONCE in SSMS against JayMatajiGroupsCRM
-- Safe to run again (each ALTER checks IF NOT EXISTS)
-- ============================================================
USE JayMatajiGroupsCRM;
GO

-- ============================================================
-- PropertyPhotos: add ImageKit FileId, FileUrl, FileType
-- (FilePath stays so local-disk photos still work during migration)
-- ============================================================

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyPhotos') AND name = 'IkFileId')
BEGIN
    ALTER TABLE PropertyPhotos ADD IkFileId NVARCHAR(200) NULL;
    PRINT 'Added PropertyPhotos.IkFileId';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyPhotos') AND name = 'IkFileUrl')
BEGIN
    ALTER TABLE PropertyPhotos ADD IkFileUrl NVARCHAR(1000) NULL;
    PRINT 'Added PropertyPhotos.IkFileUrl';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyPhotos') AND name = 'FileType')
BEGIN
    ALTER TABLE PropertyPhotos ADD FileType NVARCHAR(10) NOT NULL
        CONSTRAINT DF_PropertyPhotos_FileType DEFAULT 'image';
    PRINT 'Added PropertyPhotos.FileType';
END
GO

-- ============================================================
-- PropertyEnquiryPhotos: add ImageKit fields
-- ============================================================

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiryPhotos') AND name = 'IkFileId')
BEGIN
    ALTER TABLE PropertyEnquiryPhotos ADD IkFileId NVARCHAR(200) NULL;
    PRINT 'Added PropertyEnquiryPhotos.IkFileId';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiryPhotos') AND name = 'IkFileUrl')
BEGIN
    ALTER TABLE PropertyEnquiryPhotos ADD IkFileUrl NVARCHAR(1000) NULL;
    PRINT 'Added PropertyEnquiryPhotos.IkFileUrl';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiryPhotos') AND name = 'FileType')
BEGIN
    ALTER TABLE PropertyEnquiryPhotos ADD FileType NVARCHAR(10) NOT NULL
        CONSTRAINT DF_PropertyEnquiryPhotos_FileType DEFAULT 'image';
    PRINT 'Added PropertyEnquiryPhotos.FileType';
END
GO

-- ============================================================
-- Verify
-- ============================================================
SELECT 'PropertyPhotos' AS Tbl,
       COLUMN_NAME, DATA_TYPE, IS_NULLABLE
FROM   INFORMATION_SCHEMA.COLUMNS
WHERE  TABLE_NAME = 'PropertyPhotos'
  AND  COLUMN_NAME IN ('IkFileId','IkFileUrl','FileType','FilePath')

UNION ALL

SELECT 'PropertyEnquiryPhotos',
       COLUMN_NAME, DATA_TYPE, IS_NULLABLE
FROM   INFORMATION_SCHEMA.COLUMNS
WHERE  TABLE_NAME = 'PropertyEnquiryPhotos'
  AND  COLUMN_NAME IN ('IkFileId','IkFileUrl','FileType','FilePath');
GO
