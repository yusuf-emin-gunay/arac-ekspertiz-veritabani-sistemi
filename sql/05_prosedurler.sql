-- ====================================================================
-- PROJE: İkinci El Araç Ekspertiz Veritabanı Sistemi (SQL Server / T-SQL)
-- DOSYA: 05_prosedurler.sql
-- AÇIKLAMA: İş Mantığı ve Rapor Giriş Prosedürleri (Stored Procedures)
-- ====================================================================

USE arac_ekspertiz_db;
GO

-- 1. Prosedür: Yeni Ekspertiz Raporu Başlatma
CREATE OR ALTER PROCEDURE dbo.sp_yeni_ekspertiz_kaydi
    @p_arac_id INT,
    @p_paket_id INT,
    @p_gelis_km INT,
    @p_toplam_tutar DECIMAL(10,2),
    @p_genel_not NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    -- INSERT sırasında trg_km_guvenlik_kontrolu trigger'ı otomatik çalışır.
    INSERT INTO dbo.Raporlar (AracID, PaketID, GelisKM, ToplamTutar, GenelNot)
    VALUES (@p_arac_id, @p_paket_id, @p_gelis_km, @p_toplam_tutar, @p_genel_not);

    PRINT N'Yeni ekspertiz kaydı başarıyla oluşturuldu.';
END;
GO

-- 2. Prosedür: 3'lü İlişki Parça Ekspertiz Detayı Ekleme
CREATE OR ALTER PROCEDURE dbo.sp_parca_ekspertiz_isle
    @p_rapor_id INT,
    @p_parca_id INT,
    @p_teknisyen_id INT,
    @p_durum NVARCHAR(30),
    @p_boya_mikron INT,
    @p_usta_notu NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.RaporDetay (RaporID, ParcaID, TeknisyenID, Durum, BoyaMikron, UstaNotu)
    VALUES (@p_rapor_id, @p_parca_id, @p_teknisyen_id, @p_durum, @p_boya_mikron, @p_usta_notu);

    PRINT N'Parça ekspertiz detayı başarıyla kaydedildi.';
END;
GO
