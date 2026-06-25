/* =============================================================================
   1082 — Aggiunta ComuneId a sp_Anagrafica_Get / Crea / Aggiorna
   Eseguire in SSMS su GigaCommesse PRIMA di deploiare il codice 1082.
   ============================================================================= */

USE GigaCommesse;
GO

/* ---------- 1) sp_Anagrafica_Get : aggiungi ComuneId al SELECT ---------- */
ALTER PROCEDURE dbo.sp_Anagrafica_Get
    @Id     INT,
    @MsgOut NVARCHAR(500) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Status INT = 0;
    DECLARE @ErrMsg NVARCHAR(4000);
    DECLARE @LogMsg NVARCHAR(500);
    DECLARE @Src    NVARCHAR(400) = N'dbo.sp_Anagrafica_Get';

    BEGIN TRY
        IF @Id IS NULL
            BEGIN SET @Status = 50001; SET @MsgOut = N'Id obbligatorio'; END

        IF @Status = 0 AND NOT EXISTS (SELECT 1 FROM dbo.Anagrafica WHERE AnagraficaId = @Id)
            BEGIN SET @Status = 50301; SET @MsgOut = N'Anagrafica non trovata'; END

        IF @Status = 0
        BEGIN
            -- result set 1: testata (aggiunto ComuneId)
            SELECT AnagraficaId, Denominazione, PersonaGiuridica, CF, PIVA,
                   NatoA, NatoIl, Indirizzo, Cap, Comune, Prov, ComuneId,
                   Telefono, Email, PEC, IBAN, Titolo, Ordine, NumAlbo, Note,
                   Attivo, Creato
            FROM   dbo.Anagrafica
            WHERE  AnagraficaId = @Id;

            -- result set 2: tipi associati
            SELECT ta.TipoAnagId, t.Codice, t.Descrizione
            FROM   dbo.AnagraficaTipo ta
            JOIN   dbo.TipoAnagrafica t ON t.TipoAnagId = ta.TipoAnagId
            WHERE  ta.AnagraficaId = @Id
            ORDER BY ta.TipoAnagId;

            SET @MsgOut = N'OK';
        END
    END TRY
    BEGIN CATCH
        SET @ErrMsg = ERROR_MESSAGE();
        SET @MsgOut = @ErrMsg;
        SET @Status = ERROR_NUMBER();
        EXEC dbo.sp_LogErrore
            @Sorgente = @Src, @Messaggio = @ErrMsg, @Livello = N'ERROR',
            @MsgOut = @LogMsg OUTPUT;
    END CATCH

    SELECT @Status AS Status, @MsgOut AS Messaggio;
    RETURN @Status;
END
GO

/* ---------- 2) sp_Anagrafica_Crea : aggiungi @ComuneId ---------- */
ALTER PROCEDURE dbo.sp_Anagrafica_Crea
    @Denominazione    NVARCHAR(120),
    @OperatoreId      INT,
    @PersonaGiuridica BIT           = 0,
    @CF               VARCHAR(16)   = NULL,
    @PIVA             VARCHAR(20)   = NULL,
    @NatoA            NVARCHAR(60)  = NULL,
    @NatoIl           DATE          = NULL,
    @Indirizzo        NVARCHAR(160) = NULL,
    @Cap              VARCHAR(5)    = NULL,
    @Comune           NVARCHAR(80)  = NULL,
    @Prov             CHAR(2)       = NULL,
    @ComuneId         INT           = NULL,   -- FK GEO.Comuni (1082)
    @Telefono         NVARCHAR(30)  = NULL,
    @Email            NVARCHAR(120) = NULL,
    @PEC              NVARCHAR(120) = NULL,
    @IBAN             VARCHAR(34)   = NULL,
    @Titolo           NVARCHAR(20)  = NULL,
    @Ordine           NVARCHAR(80)  = NULL,
    @NumAlbo          VARCHAR(20)   = NULL,
    @Note             NVARCHAR(MAX) = NULL,
    @TipiCsv          NVARCHAR(100) = NULL,
    @IP               NVARCHAR(90)  = NULL,
    @MsgOut           NVARCHAR(500) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Status    INT = 0;
    DECLARE @ErrMsg    NVARCHAR(4000);
    DECLARE @LogMsg    NVARCHAR(500);
    DECLARE @Src       NVARCHAR(400) = N'dbo.sp_Anagrafica_Crea';
    DECLARE @NewId     INT;
    DECLARE @NewIdStr  NVARCHAR(100);
    DECLARE @JsonNuovi NVARCHAR(MAX);

    BEGIN TRY
        IF @Denominazione IS NULL OR LTRIM(RTRIM(@Denominazione)) = N''
            BEGIN SET @Status = 50001; SET @MsgOut = N'Denominazione obbligatoria'; END

        IF @Status = 0
        BEGIN
            BEGIN TRANSACTION;

            INSERT INTO dbo.Anagrafica
                (Denominazione, PersonaGiuridica, CF, PIVA, NatoA, NatoIl,
                 Indirizzo, Cap, Comune, Prov, ComuneId,
                 Telefono, Email, PEC, IBAN, Titolo, Ordine, NumAlbo, Note)
            VALUES
                (@Denominazione, @PersonaGiuridica, @CF, @PIVA, @NatoA, @NatoIl,
                 @Indirizzo, @Cap, @Comune, @Prov, @ComuneId,
                 @Telefono, @Email, @PEC, @IBAN, @Titolo, @Ordine, @NumAlbo, @Note);

            SET @NewId = SCOPE_IDENTITY();

            IF @TipiCsv IS NOT NULL AND LTRIM(RTRIM(@TipiCsv)) <> N''
                INSERT INTO dbo.AnagraficaTipo (AnagraficaId, TipoAnagId)
                SELECT DISTINCT @NewId, ta.TipoAnagId
                FROM   STRING_SPLIT(@TipiCsv, ',') s
                JOIN   dbo.TipoAnagrafica ta
                    ON ta.TipoAnagId = TRY_CAST(LTRIM(RTRIM(s.value)) AS TINYINT);

            COMMIT TRANSACTION;

            SET @NewIdStr  = CAST(@NewId AS NVARCHAR(100));
            SET @JsonNuovi = (SELECT Denominazione    = @Denominazione,
                                     PersonaGiuridica = @PersonaGiuridica,
                                     CF = @CF, PIVA = @PIVA, ComuneId = @ComuneId,
                                     Tipi = @TipiCsv
                              FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            EXEC dbo.sp_LogAudit
                @UtenteId  = @OperatoreId,  @Azione    = N'CREATE',
                @Schema    = N'dbo',        @Tabella   = N'Anagrafica',
                @RecordId  = @NewIdStr,     @DatiNuovi = @JsonNuovi,
                @IP        = @IP,           @MsgOut    = @LogMsg OUTPUT;

            SET @MsgOut = N'Anagrafica creata (Id ' + @NewIdStr + N')';
        END
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @ErrMsg = ERROR_MESSAGE();
        SET @MsgOut = @ErrMsg;
        SET @Status = ERROR_NUMBER();
        EXEC dbo.sp_LogErrore
            @Sorgente = @Src, @Messaggio = @ErrMsg, @UtenteId = @OperatoreId,
            @IP = @IP, @Livello = N'ERROR', @MsgOut = @LogMsg OUTPUT;
    END CATCH

    SELECT @Status AS Status, @MsgOut AS Messaggio, @NewId AS Id;
    RETURN @Status;
END
GO

/* ---------- 3) sp_Anagrafica_Aggiorna : aggiungi @ComuneId ---------- */
ALTER PROCEDURE dbo.sp_Anagrafica_Aggiorna
    @Id               INT,
    @Denominazione    NVARCHAR(120),
    @OperatoreId      INT,
    @PersonaGiuridica BIT           = 0,
    @CF               VARCHAR(16)   = NULL,
    @PIVA             VARCHAR(20)   = NULL,
    @NatoA            NVARCHAR(60)  = NULL,
    @NatoIl           DATE          = NULL,
    @Indirizzo        NVARCHAR(160) = NULL,
    @Cap              VARCHAR(5)    = NULL,
    @Comune           NVARCHAR(80)  = NULL,
    @Prov             CHAR(2)       = NULL,
    @ComuneId         INT           = NULL,   -- FK GEO.Comuni (1082)
    @Telefono         NVARCHAR(30)  = NULL,
    @Email            NVARCHAR(120) = NULL,
    @PEC              NVARCHAR(120) = NULL,
    @IBAN             VARCHAR(34)   = NULL,
    @Titolo           NVARCHAR(20)  = NULL,
    @Ordine           NVARCHAR(80)  = NULL,
    @NumAlbo          VARCHAR(20)   = NULL,
    @Note             NVARCHAR(MAX) = NULL,
    @TipiCsv          NVARCHAR(100) = NULL,
    @IP               NVARCHAR(90)  = NULL,
    @MsgOut           NVARCHAR(500) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Status   INT = 0;
    DECLARE @ErrMsg   NVARCHAR(4000);
    DECLARE @LogMsg   NVARCHAR(500);
    DECLARE @Src      NVARCHAR(400) = N'dbo.sp_Anagrafica_Aggiorna';
    DECLARE @IdStr    NVARCHAR(100);
    DECLARE @JsonPrec NVARCHAR(MAX);

    BEGIN TRY
        IF @Id IS NULL
            BEGIN SET @Status = 50001; SET @MsgOut = N'Id obbligatorio'; END

        IF @Status = 0 AND (@Denominazione IS NULL OR LTRIM(RTRIM(@Denominazione)) = N'')
            BEGIN SET @Status = 50001; SET @MsgOut = N'Denominazione obbligatoria'; END

        IF @Status = 0 AND NOT EXISTS (SELECT 1 FROM dbo.Anagrafica WHERE AnagraficaId = @Id)
            BEGIN SET @Status = 50301; SET @MsgOut = N'Anagrafica non trovata'; END

        IF @Status = 0
        BEGIN
            SET @JsonPrec = (SELECT * FROM dbo.Anagrafica WHERE AnagraficaId = @Id
                             FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            BEGIN TRANSACTION;

            UPDATE dbo.Anagrafica SET
                Denominazione    = @Denominazione,
                PersonaGiuridica = @PersonaGiuridica,
                CF               = @CF,
                PIVA             = @PIVA,
                NatoA            = @NatoA,
                NatoIl           = @NatoIl,
                Indirizzo        = @Indirizzo,
                Cap              = @Cap,
                Comune           = @Comune,
                Prov             = @Prov,
                ComuneId         = @ComuneId,   -- (1082)
                Telefono         = @Telefono,
                Email            = @Email,
                PEC              = @PEC,
                IBAN             = @IBAN,
                Titolo           = @Titolo,
                Ordine           = @Ordine,
                NumAlbo          = @NumAlbo,
                Note             = @Note
            WHERE AnagraficaId = @Id;

            DELETE FROM dbo.AnagraficaTipo WHERE AnagraficaId = @Id;

            IF @TipiCsv IS NOT NULL AND LTRIM(RTRIM(@TipiCsv)) <> N''
                INSERT INTO dbo.AnagraficaTipo (AnagraficaId, TipoAnagId)
                SELECT DISTINCT @Id, ta.TipoAnagId
                FROM   STRING_SPLIT(@TipiCsv, ',') s
                JOIN   dbo.TipoAnagrafica ta
                    ON ta.TipoAnagId = TRY_CAST(LTRIM(RTRIM(s.value)) AS TINYINT);

            COMMIT TRANSACTION;

            SET @IdStr = CAST(@Id AS NVARCHAR(100));
            EXEC dbo.sp_LogAudit
                @UtenteId       = @OperatoreId,  @Azione         = N'UPDATE',
                @Schema         = N'dbo',        @Tabella        = N'Anagrafica',
                @RecordId       = @IdStr,        @DatiPrecedenti = @JsonPrec,
                @IP             = @IP,           @MsgOut         = @LogMsg OUTPUT;

            SET @MsgOut = N'Anagrafica aggiornata';
        END
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @ErrMsg = ERROR_MESSAGE();
        SET @MsgOut = @ErrMsg;
        SET @Status = ERROR_NUMBER();
        EXEC dbo.sp_LogErrore
            @Sorgente = @Src, @Messaggio = @ErrMsg, @UtenteId = @OperatoreId,
            @IP = @IP, @Livello = N'ERROR', @MsgOut = @LogMsg OUTPUT;
    END CATCH

    SELECT @Status AS Status, @MsgOut AS Messaggio;
    RETURN @Status;
END
GO
