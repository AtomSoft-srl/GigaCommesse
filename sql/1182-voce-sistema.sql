-- 1182: Aggiunge la voce "Sistema" come figlia di "Impostazioni" nel menu.
-- Rotta: /impostazioni/sistema  |  Pronta=1 (pagina esiste)  |  Admin-only (area impostazioni).
-- VoceMenuId manuale (tinyint, non IDENTITY) — verificare che 15 sia libero.
USE GigaCommesse;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.VoceMenu WHERE VoceMenuId = 15)
BEGIN
    INSERT INTO dbo.VoceMenu (VoceMenuId, Codice, Etichetta, Icona, Rotta, AreaId, ParentId, Ordine, Attivo, Pronta)
    VALUES (15, 'sistema', 'Sistema', 'bi-gear', '/impostazioni/sistema', 7, 12, 20, 1, 1);
    PRINT 'Voce "Sistema" inserita (VoceMenuId=15).';
END
ELSE
BEGIN
    PRINT 'VoceMenuId=15 già presente — nessuna azione.';
END
GO
