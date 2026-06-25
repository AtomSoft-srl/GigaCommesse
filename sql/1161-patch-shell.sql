/* ==========================================================================
   1161 — Shell invariante: patch DB (menu + sessione + preferenze voce)
   Eseguire su GigaCommesse (.73) con un account che abbia ALTER PROCEDURE.
   Idempotente: UPDATE/IF NOT EXISTS protetti.
   ========================================================================== */
USE GigaCommesse;
GO

/* ── 1. Fix icona Lead (mancava prefisso bi-) ─────────────────────────── */
UPDATE dbo.VoceMenu
SET    Icona = 'bi-bullseye'
WHERE  Codice = 'lead'
  AND  Icona  = 'target';            -- idempotente: si aggiorna solo se ancora sbagliata
GO

/* ── 2. Attiva tutte le voci di menu ─────────────────────────────────── */
UPDATE dbo.VoceMenu
SET    Attivo = 1
WHERE  Attivo = 0;
GO

/* ── 3. Voce Preferenze sotto Impostazioni ────────────────────────────── */
IF NOT EXISTS (SELECT 1 FROM dbo.VoceMenu WHERE Codice = 'preferenze')
    INSERT INTO dbo.VoceMenu (VoceMenuId, Codice, Etichetta, Icona, Rotta, AreaId, ParentId, Ordine, Attivo)
    VALUES (14, 'preferenze', 'Preferenze', 'bi-sliders', '/preferenze', 7, 12, 10, 1);
GO

/* ── 4. sp_Auth_Sessione: aggiungi AnagraficaId al result set operatore ─ */
CREATE OR ALTER PROCEDURE dbo.sp_Auth_Sessione
    @Token  CHAR(64),
    @MsgOut NVARCHAR(500) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Status INT = 0;
    DECLARE @ErrMsg NVARCHAR(4000), @LogMsg NVARCHAR(500);
    DECLARE @Src NVARCHAR(400) = N'dbo.sp_Auth_Sessione';
    DECLARE @OpId INT;

    BEGIN TRY
        IF @Token IS NULL BEGIN SET @Status=50001; SET @MsgOut=N'Token obbligatorio'; END

        IF @Status=0
        BEGIN
            SELECT @OpId = OperatoreId
            FROM dbo.Sessione
            WHERE Token=@Token AND Revocata=0 AND Scadenza > SYSDATETIME();
            IF @OpId IS NULL BEGIN SET @Status=50035; SET @MsgOut=N'Sessione non valida o scaduta'; END
        END

        IF @Status=0
        BEGIN
            -- result set 1: operatore (+AnagraficaId aggiunto in 1161)
            SELECT o.OperatoreId, o.Email, o.Nome, r.Codice AS Ruolo, r.Livello,
                   s.Scadenza AS ScadenzaSessione,
                   o.AnagraficaId                          -- NUOVO: per link a scheda personale
            FROM dbo.Sessione s
            JOIN dbo.Operatore o ON o.OperatoreId = s.OperatoreId
            JOIN dbo.Ruolo     r ON r.RuoloId     = o.RuoloId
            WHERE s.Token=@Token;

            -- result set 2: permessi per i claims  area:permesso (R/W)
            SELECT Area, Permesso, Scheda, AreaDescrizione
            FROM dbo.vPermessoOperatore
            WHERE OperatoreId=@OpId
            ORDER BY Area;

            SET @MsgOut = N'OK';
        END
    END TRY
    BEGIN CATCH
        SET @ErrMsg=ERROR_MESSAGE(); SET @MsgOut=@ErrMsg; SET @Status=ERROR_NUMBER();
        EXEC dbo.sp_LogErrore @Sorgente=@Src, @Messaggio=@ErrMsg, @Livello=N'ERROR', @MsgOut=@LogMsg OUTPUT;
    END CATCH

    SELECT @Status AS Status, @MsgOut AS Messaggio;
    RETURN @Status;
END
GO

/* ── 5. GRANT per sp aggiornata ───────────────────────────────────────── */
GRANT EXECUTE ON dbo.sp_Auth_Sessione TO AppUser;
GO

PRINT '1161: patch shell completata.';
