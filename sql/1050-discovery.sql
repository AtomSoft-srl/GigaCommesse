/* GigaCommesse — 1050 — DISCOVERY schema reale.
   Lancia in SSMS (Results to Text consigliato), salva l'output in discovery/ con data.
   E' una FOTO: la verita' resta il DB. Rigenera prima di scrivere SP nuove. */
USE GigaCommesse;

-- 1) Tabelle e colonne (tipo, lunghezza, null, ordine)
SELECT t.TABLE_SCHEMA AS Schema_, t.TABLE_NAME AS Tabella,
       c.ORDINAL_POSITION AS Pos, c.COLUMN_NAME AS Colonna,
       c.DATA_TYPE AS Tipo,
       c.CHARACTER_MAXIMUM_LENGTH AS Lunghezza,
       c.NUMERIC_PRECISION AS Prec, c.NUMERIC_SCALE AS Scala,
       c.IS_NULLABLE AS Nullable, c.COLUMN_DEFAULT AS Default_
FROM INFORMATION_SCHEMA.TABLES t
JOIN INFORMATION_SCHEMA.COLUMNS c
     ON c.TABLE_SCHEMA=t.TABLE_SCHEMA AND c.TABLE_NAME=t.TABLE_NAME
WHERE t.TABLE_TYPE='BASE TABLE'
ORDER BY t.TABLE_SCHEMA, t.TABLE_NAME, c.ORDINAL_POSITION;

-- 2) Viste (nomi)
SELECT TABLE_SCHEMA AS Schema_, TABLE_NAME AS Vista
FROM INFORMATION_SCHEMA.VIEWS
ORDER BY TABLE_SCHEMA, TABLE_NAME;

-- 3) Stored procedure e parametri (firma)
SELECT SCHEMA_NAME(p.schema_id) AS Schema_, p.name AS SP,
       par.parameter_id AS Pos, par.name AS Parametro,
       TYPE_NAME(par.user_type_id) AS Tipo, par.max_length AS Lung,
       par.is_output AS Output_
FROM sys.procedures p
LEFT JOIN sys.parameters par ON par.object_id = p.object_id
ORDER BY SCHEMA_NAME(p.schema_id), p.name, par.parameter_id;

-- 4) Foreign key (chi punta a chi)
SELECT SCHEMA_NAME(fk.schema_id) AS Schema_, fk.name AS FK,
       OBJECT_NAME(fk.parent_object_id) AS Tabella,
       cpa.name AS Colonna,
       OBJECT_NAME(fk.referenced_object_id) AS RiferisceTabella,
       cre.name AS RiferisceColonna
FROM sys.foreign_keys fk
JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
JOIN sys.columns cpa ON cpa.object_id=fkc.parent_object_id AND cpa.column_id=fkc.parent_column_id
JOIN sys.columns cre ON cre.object_id=fkc.referenced_object_id AND cre.column_id=fkc.referenced_column_id
ORDER BY Tabella, FK;

-- 5) Lookup e impostazioni correnti (i "dati che governano" il sistema)
SELECT Chiave, Valore, Descrizione FROM dbo.Impostazione ORDER BY Chiave;
SELECT r.Codice AS Ruolo, a.Codice AS Area, ra.Permesso
FROM dbo.RuoloArea ra JOIN dbo.Ruolo r ON r.RuoloId=ra.RuoloId JOIN dbo.Area a ON a.AreaId=ra.AreaId
ORDER BY r.Codice, a.AreaId;
