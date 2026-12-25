-- ====================================================================
-- PROJE: İkinci El Araç Ekspertiz Veritabanı Sistemi (SQL Server / T-SQL)
-- DOSYA: 07_test_senaryolari.sql
-- AÇIKLAMA: Saklı Yordam ve Tetikleyici Test Senaryoları (MS SQL Server)
-- ====================================================================

USE arac_ekspertiz_db;
GO

-- TEST 1: Başarılı Ekspertiz Kaydı ve Kilometre Güncelleme
EXEC dbo.sp_yeni_ekspertiz_kaydi
    @p_arac_id = 4,
    @p_paket_id = 2,
    @p_gelis_km = 72000,
    @p_toplam_tutar = 10000.00,
    @p_genel_not = N'Periyodik alım öncesi full ekspertiz.';

SELECT AracID, Plaka, MevcutKM FROM dbo.Araclar WHERE AracID = 4;
GO

-- TEST 2: Kilometre Düşürme (Manipülasyon) Güvenlik Engeli
-- Beklenen: Hata fırlatılır ve kayıt reddedilir (MevcutKM 72000 kalır).
INSERT INTO dbo.Raporlar (AracID, PaketID, GelisKM, ToplamTutar, GenelNot)
VALUES (4, 1, 60000, 7000.00, N'Hileli KM giriş denemesi');
GO

-- TEST 3: 3'lü İlişki Parça İnceleme Girişi
DECLARE @SonRaporID INT = (SELECT MAX(RaporID) FROM dbo.Raporlar WHERE AracID = 4);
EXEC dbo.sp_parca_ekspertiz_isle
    @p_rapor_id = @SonRaporID,
    @p_parca_id = 4,
    @p_teknisyen_id = 1,
    @p_durum = N'Boyali',
    @p_boya_mikron = 240,
    @p_usta_notu = N'Macunlu lokal boya tespit edildi.';

SELECT * FROM dbo.vw_arac_ekspertiz_detayli_karne WHERE Plaka = N'34 CC 404';
GO

-- TEST 4: Araç Silme ve Arşiv Denetim Logu (Audit Trigger)
INSERT INTO dbo.Araclar (MusteriID, Plaka, Marka, Model, ModelYili, YakitTuru, VitesTuru, MevcutKM)
VALUES (1, N'99 TEST 99', N'TestMarka', N'TestModel', 2018, N'Benzin', N'Manuel', 50000);

DELETE FROM dbo.Araclar WHERE Plaka = N'99 TEST 99';

SELECT * FROM dbo.SilinenAraclarArsivi;
GO
