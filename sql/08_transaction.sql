BEGIN;

INSERT INTO Raporlar (AracID, PaketID, GelisKM, ToplamTutar, GenelNot)
VALUES (4, 2, 85000, 3200.00, 'Transaction basarili test raporu');

INSERT INTO RaporDetay (RaporID, ParcaID, TeknisyenID, Durum, BoyaMikron, UstaNotu)
VALUES ((SELECT MAX(RaporID) FROM Raporlar), 1, 1, 'Orijinal', 105, 'Hatasi yok, orijinal.');

COMMIT;

SELECT * FROM Raporlar WHERE GenelNot = 'Transaction basarili test raporu';

BEGIN;

INSERT INTO Raporlar (AracID, PaketID, GelisKM, ToplamTutar, GenelNot)
VALUES (4, 1, 90000, 1500.00, 'Hata olunca geri alinacak rapor');

INSERT INTO RaporDetay (RaporID, ParcaID, TeknisyenID, Durum, BoyaMikron, UstaNotu)
VALUES ((SELECT MAX(RaporID) FROM Raporlar), 999, 1, 'Boyali', 200, 'Hata testi');

ROLLBACK;

SELECT * FROM Raporlar WHERE GenelNot = 'Hata olunca geri alinacak rapor';