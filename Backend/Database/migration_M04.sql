-- M04 (issue #23): marcacoes de Etapa de Elaboracao (Etapa) e de Setor de Teste (Setor).
--
-- Rodar ANTES de subir o servidor novo, na pasta Backend\Database:
--     .\db.ps1 -File .\migration_M04.sql
-- Pode rodar de novo: a marcacao inicial so e feita quando a coluna e criada, e o que foi mudado depois no
-- cadastro fica como esta. A versao anterior do sistema continua funcionando com as colunas criadas.
--
-- O db.ps1 passa o arquivo inteiro no -Q do sqlcmd: aqui nao pode haver GO, aspas duplas nem acentos. Por isso o que
-- usa as colunas novas vai em EXEC.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Etapa', N'EhEtapaElaboracao') IS NULL
BEGIN
    ALTER TABLE dbo.Etapa ADD EhEtapaElaboracao bit NOT NULL
        CONSTRAINT DF_Etapa_EhEtapaElaboracao DEFAULT (0);

    EXEC(N'
        DECLARE @Candidatas TABLE (Id int, Nome nvarchar(50), Ativo bit, Passagens int);
        INSERT INTO @Candidatas (Id, Nome, Ativo, Passagens)
        SELECT e.Id, e.Nome, e.Ativo,
               (SELECT COUNT(*) FROM dbo.ProjetoTarefaHistorico h WHERE h.EtapaId = e.Id AND h.Tipo = ''E'')
        FROM dbo.Etapa e
        WHERE e.EhEtapaFinal = 0 AND e.EhEtapaTeste = 0
          AND (LOWER(e.Nome) LIKE ''%elabora%'' OR LOWER(e.Nome) LIKE ''%desenvolv%'');

        UPDATE dbo.Etapa SET EhEtapaElaboracao = 1
        WHERE Id = (SELECT TOP (1) Id FROM @Candidatas ORDER BY Ativo DESC, Passagens DESC, Id);

        IF NOT EXISTS (SELECT 1 FROM @Candidatas)
            PRINT ''AVISO: nenhuma etapa de elaboracao encontrada. Marque a etapa em Cadastros > Etapas.'';
        IF (SELECT COUNT(*) FROM @Candidatas) > 1
        BEGIN
            PRINT ''AVISO: mais de uma etapa candidata a elaboracao. So a primeira da lista foi marcada; confira.'';
            SELECT LEFT(Nome, 30) AS EtapaCandidata, Ativo, Passagens, Id FROM @Candidatas
            ORDER BY Ativo DESC, Passagens DESC, Id;
        END');
END
ELSE
    PRINT 'Etapa.EhEtapaElaboracao ja existe: nada mudou.';

IF COL_LENGTH(N'dbo.Setor', N'EhSetorTeste') IS NULL
BEGIN
    ALTER TABLE dbo.Setor ADD EhSetorTeste bit NOT NULL
        CONSTRAINT DF_Setor_EhSetorTeste DEFAULT (0);

    EXEC(N'
        DECLARE @Candidatos TABLE (Id int, Nome nvarchar(50), Ativo bit, Colaboradores int);
        INSERT INTO @Candidatos (Id, Nome, Ativo, Colaboradores)
        SELECT s.Id, s.Nome, s.Ativo,
               (SELECT COUNT(*) FROM dbo.Colaborador c WHERE c.SetorId = s.Id AND c.Ativo = 1)
        FROM dbo.Setor s
        WHERE LOWER(s.Nome) LIKE ''%suporte%'';

        UPDATE dbo.Setor SET EhSetorTeste = 1
        WHERE Id = (SELECT TOP (1) Id FROM @Candidatos ORDER BY Ativo DESC, Colaboradores DESC, Id);

        IF NOT EXISTS (SELECT 1 FROM @Candidatos)
            PRINT ''AVISO: nenhum setor de teste encontrado. Marque o setor em Cadastros > Setores.'';
        IF (SELECT COUNT(*) FROM @Candidatos) > 1
        BEGIN
            PRINT ''AVISO: mais de um setor candidato a setor de teste. So o primeiro da lista foi marcado; confira.'';
            SELECT LEFT(Nome, 30) AS SetorCandidato, Ativo, Colaboradores, Id FROM @Candidatos
            ORDER BY Ativo DESC, Colaboradores DESC, Id;
        END');
END
ELSE
    PRINT 'Setor.EhSetorTeste ja existe: nada mudou.';

COMMIT TRANSACTION;

EXEC(N'
    SELECT ''Etapa de elaboracao'' AS Marcacao, LEFT(Nome, 30) AS Nome, Ativo FROM dbo.Etapa WHERE EhEtapaElaboracao = 1
    UNION ALL
    SELECT ''Setor de teste'', LEFT(Nome, 30), Ativo FROM dbo.Setor WHERE EhSetorTeste = 1');
