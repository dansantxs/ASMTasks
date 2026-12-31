-- M06 (issue #22): fim da sessao de cada usuario, para a pausa automatica nao depender da memoria da API.
--
-- Rodar ANTES de subir o servidor novo, na pasta Backend\Database:
--     .\db.ps1 -File .\migration_M06.sql
-- Pode rodar de novo. A versao anterior do sistema continua funcionando com a coluna criada. Quem ja estava com a
-- sessao aberta fica sem valor ate o proximo login; ate la, o limite conta a partir do inicio da tarefa.
--
-- O db.ps1 passa o arquivo inteiro no -Q do sqlcmd: aqui nao pode haver GO, aspas duplas nem acentos.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF COL_LENGTH(N'dbo.Usuario', N'SessaoExpiraEm') IS NULL
BEGIN
    ALTER TABLE dbo.Usuario ADD SessaoExpiraEm datetime NULL;
    PRINT 'Usuario.SessaoExpiraEm criada.';
END
ELSE
    PRINT 'Usuario.SessaoExpiraEm ja existe: nada mudou.';
