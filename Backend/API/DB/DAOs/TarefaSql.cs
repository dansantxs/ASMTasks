namespace API.DB.DAOs
{
    /// <summary>
    /// Trechos de SQL sobre a situação de uma tarefa, usados por mais de uma consulta. Ficam num
    /// lugar só para o Kanban, o dashboard e a tela de projetos nunca discordarem.
    /// </summary>
    internal static class TarefaSql
    {
        /// <summary>
        /// 'Em andamento' (cronômetro aberto), 'Pausada' (pausou depois da última troca de etapa)
        /// ou 'Ociosa' (ainda não iniciada nesta etapa). <paramref name="aliasTarefa"/> é o alias
        /// de ProjetoTarefa na consulta.
        /// </summary>
        public static string StatusAtual(string aliasTarefa) => $@"CASE
                        WHEN {aliasTarefa}.DataHoraInicio IS NOT NULL THEN 'Em andamento'
                        WHEN EXISTS (
                            SELECT 1 FROM ProjetoTarefaHistorico hs
                            WHERE hs.TarefaId = {aliasTarefa}.Id AND hs.Tipo = 'P'
                              AND hs.DataHoraAcao > COALESCE(
                                  (SELECT MAX(hs2.DataHoraAcao) FROM ProjetoTarefaHistorico hs2
                                   WHERE hs2.TarefaId = {aliasTarefa}.Id AND hs2.Tipo = 'E'),
                                  '1900-01-01')
                        ) THEN 'Pausada'
                        ELSE 'Ociosa'
                    END";

        /// <summary>
        /// ETP-09: o evento é um início da elaboração. Vale a etapa gravada no evento: o início na análise ou no teste
        /// não conta. O início sem etapa gravada conta, para nenhuma tarefa voltar a Reservada por falta de dado.
        /// <paramref name="aliasEvento"/> é o alias de ProjetoTarefaHistorico na consulta. Tem subconsulta: dentro de
        /// uma agregação, passe por um CROSS APPLY.
        /// </summary>
        public static string EhInicioDaElaboracao(string aliasEvento) =>
            $"{aliasEvento}.Tipo = 'I' AND ({aliasEvento}.EtapaId IS NULL OR {PassagemPelaElaboracao($"{aliasEvento}.EtapaId")})";

        /// <summary>
        /// ETP-09, COM-08: até este evento, a elaboração já tinha sido iniciada. Sem isso, a tarefa estava reservada
        /// naquele instante. O &lt;= no desempate faz a própria linha de início contar como já iniciada.
        /// </summary>
        public static string ElaboracaoIniciadaAte(string aliasEvento) => $@"EXISTS (
                        SELECT 1 FROM ProjetoTarefaHistorico hi
                        WHERE hi.TarefaId = {aliasEvento}.TarefaId AND {EhInicioDaElaboracao("hi")}
                          AND (hi.DataHoraAcao < {aliasEvento}.DataHoraAcao
                               OR (hi.DataHoraAcao = {aliasEvento}.DataHoraAcao AND hi.Id <= {aliasEvento}.Id)))";

        /// <summary>
        /// A elaboração já foi iniciada alguma vez (EhInicioDaElaboracao). É o que separa
        /// "Reservado" (ninguém começou ainda) de "Em elaboração" — inclusive quando a tarefa volta
        /// do teste para a elaboração: ela já foi elaborada, então não volta a ser reservada.
        /// </summary>
        public static string ElaboracaoJaIniciada(string aliasTarefa) => $@"CASE WHEN EXISTS (
                        SELECT 1 FROM ProjetoTarefaHistorico hi
                        WHERE hi.TarefaId = {aliasTarefa}.Id AND {EhInicioDaElaboracao("hi")}
                    ) THEN 1 ELSE 0 END";

        /// <summary>
        /// A etapa de elaboração é a única dividida em "Reservado" (ociosa: alguém vai fazer, mas
        /// não começou) e a própria etapa (já começou). É a que tem a marcação no cadastro (ETP-22).
        /// <paramref name="aliasEtapa"/> é o alias de Etapa na consulta.
        /// </summary>
        public static string EhEtapaElaboracao(string aliasEtapa) =>
            $"{aliasEtapa}.EhEtapaElaboracao = 1";

        /// <summary>
        /// ETP-22: a etapa com este id é a de elaboração, em consulta que não junta a tabela Etapa. É a marcada hoje,
        /// também para as passagens antigas (COM-10). <paramref name="etapaId"/> é a coluna com o id da etapa.
        /// </summary>
        public static string PassagemPelaElaboracao(string etapaId) =>
            $"EXISTS (SELECT 1 FROM Etapa em WHERE em.Id = {etapaId} AND {EhEtapaElaboracao("em")})";

        /// <summary>
        /// Tabela derivada com as saídas de etapa de uma tarefa: cada evento 'E' com a etapa que
        /// ele DEIXOU (EtapaDeixadaId). O ColaboradorId do 'E' é o responsável da etapa deixada,
        /// ou seja, quem fez aquela passagem. <paramref name="expressaoTarefaId"/> é a expressão
        /// do Id da tarefa na consulta de fora.
        /// </summary>
        public static string SaidasDeEtapa(string expressaoTarefaId) => $@"(
                        SELECT he.ColaboradorId, he.DataHoraAcao, he.Id,
                               LAG(he.EtapaId) OVER (ORDER BY he.DataHoraAcao, he.Id) AS EtapaDeixadaId
                        FROM ProjetoTarefaHistorico he
                        WHERE he.TarefaId = {expressaoTarefaId} AND he.Tipo = 'E')";
    }
}
