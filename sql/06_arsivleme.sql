-- ====================================================================
-- PROJE: İkinci El Araç Ekspertiz Veritabanı Sistemi (SQL Server / T-SQL)
-- DOSYA: 06_arsivleme.sql
-- AÇIKLAMA: Silinen Araçların Denetim ve Arşiv Logu (Audit Trigger)
-- ====================================================================

USE arac_ekspertiz_db;
GO

-- 1. Arşiv Tablosu
IF OBJECT_ID(N'dbo.SilinenAraclarArsivi', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SilinenAraclarArsivi (
        ArsivID INT IDENTITY(1,1) PRIMARY KEY,
        EskiAracID INT NOT NULL,
        Plaka NVARCHAR(15) NOT NULL,
        Marka NVARCHAR(50) NOT NULL,
        Model NVARCHAR(50) NOT NULL,
        SonKM INT NULL,
        SilinmeTarihi DATETIME2 NOT NULL DEFAULT GETDATE(),
        SilenKullanici NVARCHAR(128) NOT NULL DEFAULT SUSER_SNAME()
    );
END;
GO

-- 2. Arşivleme Trigger'ı (AFTER DELETE)
-- Raporu olan araçlar FK kısıtı nedeniyle silinemeyeceğinden yalnızca
-- gerçekten silinen araçlar Arşiv tablosuna yedeklenir.
CREATE OR ALTER TRIGGER dbo.trg_arac_silme_arsivle
ON dbo.Araclar
AFTER DELETE
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.SilinenAraclarArsivi (EskiAracID, Plaka, Marka, Model, SonKM)
    SELECT d.AracID, d.Plaka, d.Marka, d.Model, d.MevcutKM
    FROM deleted d;
END;
GO
