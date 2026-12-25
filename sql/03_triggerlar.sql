-- ====================================================================
-- PROJE: İkinci El Araç Ekspertiz Veritabanı Sistemi (SQL Server / T-SQL)
-- DOSYA: 03_triggerlar.sql
-- AÇIKLAMA: Kilometre (KM) Doğrulama ve Sahtekarlık Önleme Trigger'ı
-- ====================================================================

USE arac_ekspertiz_db;
GO

-- SQL Server'da BEFORE INSERT olmadığı için AFTER INSERT kullanılır.
-- Yeni rapor eklenirken Girilen KM < Mevcut KM ise ROLLBACK yapılıp hata fırlatılır.
-- Geçerliyse Araclar tablosundaki MevcutKM otomatik güncellenir.
CREATE OR ALTER TRIGGER dbo.trg_km_guvenlik_kontrolu
ON dbo.Raporlar
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- 1. KM manipülasyonu kontrolü (birden fazla satır eklenmesine de uygundur)
    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.Araclar a ON a.AracID = i.AracID
        WHERE i.GelisKM < a.MevcutKM
    )
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50001, N'HATA: Kilometre Manipülasyonu Tespit Edildi! Girilen KM, aracın kayıtlı son kilometresinden düşük olamaz.', 1;
        RETURN;
    END;

    -- 2. Girilen KM geçerliyse aracın güncel KM bilgisini güncelle
    UPDATE a
    SET a.MevcutKM = m.EnYuksekKM
    FROM dbo.Araclar a
    INNER JOIN (
        SELECT AracID, MAX(GelisKM) AS EnYuksekKM
        FROM inserted
        GROUP BY AracID
    ) m ON a.AracID = m.AracID;
END;
GO
