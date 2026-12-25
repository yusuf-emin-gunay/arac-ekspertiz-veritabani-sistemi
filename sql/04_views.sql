-- ====================================================================
-- PROJE: İkinci El Araç Ekspertiz Veritabanı Sistemi (SQL Server / T-SQL)
-- DOSYA: 04_views.sql
-- AÇIKLAMA: Raporlama, Özet ve 3'lü İlişki Detay Görünümleri (Views)
-- ====================================================================

USE arac_ekspertiz_db;
GO

-- 1. Görünüm: Genel Ekspertiz Rapor Özeti
CREATE OR ALTER VIEW dbo.vw_ekspertiz_rapor_ozeti AS
SELECT
    r.RaporID,
    r.Tarih,
    m.Ad + N' ' + m.Soyad AS MusteriAdSoyad,
    m.Telefon,
    a.Plaka,
    a.Marka + N' ' + a.Model AS AracBilgisi,
    r.GelisKM,
    p.PaketAdi,
    r.ToplamTutar,
    r.GenelNot
FROM dbo.Raporlar r
INNER JOIN dbo.Araclar a ON r.AracID = a.AracID
INNER JOIN dbo.Musteriler m ON a.MusteriID = m.MusteriID
INNER JOIN dbo.Paketler p ON r.PaketID = p.PaketID;
GO

-- 2. Görünüm: Parça Bazlı Ayrıntılı Ekspertiz Karnesi (3'lü İlişki)
CREATE OR ALTER VIEW dbo.vw_arac_ekspertiz_detayli_karne AS
SELECT
    r.RaporID,
    a.Plaka,
    par.ParcaAdi,
    par.Kategori,
    rd.Durum AS ParcaDurumu,
    rd.BoyaMikron,
    t.Ad + N' ' + t.Soyad AS InceleyenUsta,
    t.UzmanlikAlani,
    rd.UstaNotu
FROM dbo.RaporDetay rd
INNER JOIN dbo.Raporlar r ON rd.RaporID = r.RaporID
INNER JOIN dbo.Araclar a ON r.AracID = a.AracID
INNER JOIN dbo.Parcalar par ON rd.ParcaID = par.ParcaID
INNER JOIN dbo.Teknisyenler t ON rd.TeknisyenID = t.TeknisyenID;
GO
