-- ====================================================================
-- PROJE: İkinci El Araç Ekspertiz Veritabanı Sistemi (SQL Server / T-SQL)
-- DOSYA: 08_transaction_senaryolari.sql
-- AÇIKLAMA: Transaction Yönetimi (Atomik İşlem - COMMIT ve ROLLBACK)
-- ====================================================================

USE arac_ekspertiz_db;
GO

-- --------------------------------------------------------------------
-- TEST 1: BAŞARILI TRANSACTION SENARYOSU (COMMIT)
-- --------------------------------------------------------------------
SELECT AracID, Plaka, MevcutKM FROM dbo.Araclar WHERE AracID = 4;
SELECT COUNT(*) AS IslemOncesiRaporSayisi FROM dbo.Raporlar WHERE AracID = 4;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Adım 1: Ana raporu ekle (KM trigger'ı aracın KM'sini 75000 yapar)
    INSERT INTO dbo.Raporlar (AracID, PaketID, GelisKM, ToplamTutar, GenelNot)
    VALUES (4, 2, 75000, 10000.00, N'Transaction başarılı senaryo testi (COMMIT)');

    DECLARE @YeniRaporID INT = SCOPE_IDENTITY();

    -- Adım 2: 1. parçayı (Kaput) ekle
    INSERT INTO dbo.RaporDetay (RaporID, ParcaID, TeknisyenID, Durum, BoyaMikron, UstaNotu)
    VALUES (@YeniRaporID, 4, 1, N'Orijinal', 110, N'Kaput kontrol edildi.');

    -- Adım 3: 2. parçayı (Tavan) ekle
    INSERT INTO dbo.RaporDetay (RaporID, ParcaID, TeknisyenID, Durum, BoyaMikron, UstaNotu)
    VALUES (@YeniRaporID, 5, 1, N'Orijinal', 105, N'Tavan kontrol edildi.');

    COMMIT TRANSACTION;
    PRINT N'COMMIT başarılı: Rapor, 2 parça kaydı ve KM güncellemesi kalıcı oldu.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    PRINT N'HATA OLUŞTU, ROLLBACK yapıldı: ' + ERROR_MESSAGE();
END CATCH;

-- Doğrulama
SELECT AracID, Plaka, MevcutKM FROM dbo.Araclar WHERE AracID = 4;
SELECT RaporID, AracID, GelisKM, GenelNot FROM dbo.Raporlar WHERE AracID = 4 ORDER BY RaporID DESC;
GO


-- --------------------------------------------------------------------
-- TEST 2: HATA SENARYOSU VE ROLLBACK TESTİ
-- --------------------------------------------------------------------
SELECT AracID, Plaka, MevcutKM FROM dbo.Araclar WHERE AracID = 4;
SELECT COUNT(*) AS HataOncesiRaporSayisi FROM dbo.Raporlar WHERE AracID = 4;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Adım 1: Ana raporu ekle (geçici olarak KM 80000 olur)
    INSERT INTO dbo.Raporlar (AracID, PaketID, GelisKM, ToplamTutar, GenelNot)
    VALUES (4, 2, 80000, 10000.00, N'Bu rapor ROLLBACK ile geri alınacak!');

    DECLARE @HataRaporID INT = SCOPE_IDENTITY();

    -- Adım 2: 1. parça (Kaput - ParcaID = 4) başarıyla eklenir
    INSERT INTO dbo.RaporDetay (RaporID, ParcaID, TeknisyenID, Durum, BoyaMikron, UstaNotu)
    VALUES (@HataRaporID, 4, 1, N'Boyali', 220, N'İlk kayıt başarılı.');

    -- Adım 3: KASITLI HATA! Aynı rapora AYNI parça (ParcaID = 4) tekrar ekleniyor
    -- uq_rapor_parca UNIQUE kısıtı ihlal edilir -> CATCH bloğu ROLLBACK yapar!
    INSERT INTO dbo.RaporDetay (RaporID, ParcaID, TeknisyenID, Durum, BoyaMikron, UstaNotu)
    VALUES (@HataRaporID, 4, 1, N'Degisen', 90, N'Mükerrer parça hatası!');

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    PRINT N'HATA YAKALANDI VE ROLLBACK YAPILDI: ' + ERROR_MESSAGE();
END CATCH;

-- Doğrulama: Rapor sayısı DEĞİŞMEMELİ ve MevcutKM 80000 OLMAMALI (75000 kalmalı)
SELECT AracID, Plaka, MevcutKM FROM dbo.Araclar WHERE AracID = 4;
SELECT COUNT(*) AS HataSonrasiRaporSayisi FROM dbo.Raporlar WHERE AracID = 4;
GO
