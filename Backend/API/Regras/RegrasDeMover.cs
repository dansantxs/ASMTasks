namespace API.Regras
{
    /// <summary>A tarefa como está gravada, antes do pedido. <c>EtapaId</c> null = Atendimento.</summary>
    public sealed record TarefaAtual(int? EtapaId, int? ResponsavelId, bool CronometroAberto);

    /// <summary>Quem faz o pedido (o colaborador logado).</summary>
    public sealed record QuemPede(int ColaboradorId, bool EhAdministrador);

    /// <summary>O colaborador escolhido como responsável, como está no cadastro.</summary>
    public sealed record ColaboradorEscolhido(bool Ativo, string? SetorNome);

    /// <summary>O pedido de mover. <c>EtapaId</c> null = Atendimento; <c>ResponsavelId</c> null = sem responsável.</summary>
    /// <param name="EhEtapaTeste">A etapa de destino tem a flag "Etapa de Teste" (ETP-02).</param>
    /// <param name="Escolhido">O cadastro de <c>ResponsavelId</c>; null quando não há escolhido ou ele não existe.</param>
    public sealed record PedidoDeMover(int? EtapaId, bool EhEtapaTeste, int? ResponsavelId, ColaboradorEscolhido? Escolhido);

    /// <summary>O pedido de trocar o responsável sem mover. <c>ResponsavelId</c> null = sem responsável.</summary>
    /// <param name="TarefaNaEtapaDeTeste">A etapa em que a tarefa está tem a flag "Etapa de Teste" (ETP-02).</param>
    /// <param name="Escolhido">O cadastro de <c>ResponsavelId</c>; null quando não há escolhido ou ele não existe.</param>
    public sealed record PedidoDeTrocar(bool TarefaNaEtapaDeTeste, int? ResponsavelId, ColaboradorEscolhido? Escolhido);

    /// <summary>Por que o pedido foi recusado; quem chama traduz para o código HTTP (ADR 0003, item 4).</summary>
    public enum MotivoDaRecusa { NaoEncontrada, SemPermissao, EscolhaInvalida }

    public sealed record Recusa(MotivoDaRecusa Motivo, string Mensagem);

    /// <summary>Evento a gravar no histórico da tarefa; a data e quem realizou são de quem grava.</summary>
    public sealed record EventoDeMover(char Tipo, int? ColaboradorId = null, int? EtapaId = null, string? Observacao = null);

    /// <summary>
    /// Resultado da conferência: a recusa, ou (com <c>Recusa</c> null) o responsável com que a tarefa
    /// fica e os eventos do histórico, na ordem de gravação.
    /// </summary>
    public sealed record DecisaoDeMover(Recusa? Recusa, int? ResponsavelId, bool EtapaMudou, IReadOnlyList<EventoDeMover> Eventos);

    /// <summary>
    /// Resultado da conferência da troca: a recusa, ou (com <c>Recusa</c> null) os eventos do histórico, na
    /// ordem de gravação. Sem recusa e sem eventos, nada muda e nada é gravado.
    /// </summary>
    public sealed record DecisaoDeTrocar(Recusa? Recusa, IReadOnlyList<EventoDeMover> Eventos);

    /// <summary>
    /// Regras de mover uma tarefa no Kanban e de trocar o responsável sem mover, em funções puras: sem banco,
    /// HTTP ou relógio (ADR 0003, item 1; design do M03, D5). O quadro tem uma cópia de ETP-03, ETP-04, ETP-07 e
    /// ETP-15 para antecipar a recusa (regrasMover.js e trocarVarias.js, em
    /// Frontend/src/app/projetos/kanban/utils): mudou aqui, mude lá.
    /// </summary>
    public static class RegrasDeMover
    {
        public const string TarefaNaoEncontrada = "Tarefa não encontrada.";
        public const string SoAdministradorTiraDoAtendimento = "Apenas um administrador pode tirar uma tarefa do Atendimento.";
        public const string SoAdministradorDevolveAoAtendimento = "Apenas um administrador pode devolver uma tarefa para o Atendimento.";
        public const string SoResponsavelOuAdministradorMove = "Apenas o responsável ou um administrador pode mover esta tarefa.";
        public const string SoResponsavelOuAdministradorTroca = "Apenas o responsável ou um administrador pode alterar o responsável desta tarefa.";
        public const string AtendimentoSemResponsavel = "Em Atendimento a tarefa não tem responsável.";
        public const string TesteSoComSuporte = "Na etapa de teste, o responsável tem de ser um colaborador ativo do setor Suporte.";

        /// <summary>Observação do 'P' gravado quando o responsável muda com o cronômetro aberto (ETP-05, ETP-17).</summary>
        private const string TrocaDeColaborador = "Troca de colaborador";

        /// <summary>Confere o pedido na ordem da D5 e diz o que gravar. <paramref name="tarefa"/> null = não existe.</summary>
        public static DecisaoDeMover Mover(TarefaAtual? tarefa, PedidoDeMover pedido, QuemPede quem)
        {
            if (tarefa == null)
                return Recusar(MotivoDaRecusa.NaoEncontrada, TarefaNaoEncontrada);

            var etapaMudou = pedido.EtapaId != tarefa.EtapaId;

            // ETP-15: tirar do Atendimento e devolver para lá são do administrador, mesmo sem responsável.
            if (etapaMudou && !quem.EhAdministrador)
            {
                if (tarefa.EtapaId == null)
                    return Recusar(MotivoDaRecusa.SemPermissao, SoAdministradorTiraDoAtendimento);
                if (pedido.EtapaId == null)
                    return Recusar(MotivoDaRecusa.SemPermissao, SoAdministradorDevolveAoAtendimento);
            }

            // ETP-03
            if (!PodeAlterar(tarefa, quem))
                return Recusar(MotivoDaRecusa.SemPermissao, SoResponsavelOuAdministradorMove);

            // ETP-04: no Atendimento a tarefa não tem responsável; o do pedido é descartado.
            var responsavelId = pedido.EtapaId == null ? null : pedido.ResponsavelId;
            var responsavelMudou = responsavelId != tarefa.ResponsavelId;

            // ETP-07: vale para quem fica responsável no teste, também quando o administrador escolhe. Quem já
            // estava lá não é conferido de novo.
            if (pedido.EhEtapaTeste && (etapaMudou || responsavelMudou) && !PodeFicarNoTeste(responsavelId, pedido.Escolhido))
                return Recusar(MotivoDaRecusa.EscolhaInvalida, TesteSoComSuporte);

            return new DecisaoDeMover(null, responsavelId, etapaMudou,
                EventosDoMovimento(tarefa, pedido.EtapaId, responsavelId, etapaMudou, responsavelMudou));
        }

        /// <summary>
        /// ETP-17: confere a troca do responsável sem mover, na ordem da D5, e diz o que gravar.
        /// <paramref name="tarefa"/> null = não existe.
        /// </summary>
        public static DecisaoDeTrocar Trocar(TarefaAtual? tarefa, PedidoDeTrocar pedido, QuemPede quem)
        {
            if (tarefa == null)
                return RecusarTroca(MotivoDaRecusa.NaoEncontrada, TarefaNaoEncontrada);

            // ETP-03
            if (!PodeAlterar(tarefa, quem))
                return RecusarTroca(MotivoDaRecusa.SemPermissao, SoResponsavelOuAdministradorTroca);

            // ETP-17: trocar para o mesmo responsável não grava nada. Vem antes de ETP-04 e ETP-07, para não
            // acusar o dado antigo de quem não está mudando nada.
            if (pedido.ResponsavelId == tarefa.ResponsavelId)
                return new DecisaoDeTrocar(null, []);

            // ETP-04: tirar o responsável de quem ficou no Atendimento com um é aceito.
            if (tarefa.EtapaId == null && pedido.ResponsavelId != null)
                return RecusarTroca(MotivoDaRecusa.EscolhaInvalida, AtendimentoSemResponsavel);

            // ETP-07
            if (pedido.TarefaNaEtapaDeTeste && !PodeFicarNoTeste(pedido.ResponsavelId, pedido.Escolhido))
                return RecusarTroca(MotivoDaRecusa.EscolhaInvalida, TesteSoComSuporte);

            // ETP-17: o 'P' leva o responsável de antes e a etapa, como o de ETP-05 (issue #42).
            var eventos = new List<EventoDeMover>();
            if (tarefa.CronometroAberto)
                eventos.Add(new EventoDeMover('P', tarefa.ResponsavelId, tarefa.EtapaId, TrocaDeColaborador));
            eventos.Add(new EventoDeMover('A', pedido.ResponsavelId));
            return new DecisaoDeTrocar(null, eventos);
        }

        /// <summary>ETP-03: com responsável, só ele ou um administrador; sem responsável, qualquer pessoa.</summary>
        private static bool PodeAlterar(TarefaAtual tarefa, QuemPede quem) =>
            quem.EhAdministrador || tarefa.ResponsavelId == null || tarefa.ResponsavelId == quem.ColaboradorId;

        /// <summary>ETP-07: sem responsável, ou um colaborador que existe, está ativo e é do Suporte.</summary>
        private static bool PodeFicarNoTeste(int? responsavelId, ColaboradorEscolhido? escolhido) =>
            responsavelId == null || (escolhido is { Ativo: true } && EhSetorSuporte(escolhido.SetorNome));

        /// <summary>
        /// O setor Suporte é reconhecido pelo nome ("Dependências do cadastro" de etapas-e-fluxo.md), como na
        /// tela (ehSetorSuporte, em opcoesResponsavel.js).
        /// </summary>
        private static bool EhSetorSuporte(string? setorNome) =>
            setorNome?.Contains("suporte", StringComparison.OrdinalIgnoreCase) == true;

        /// <summary>ETP-05: o que é gravado ao mover, nesta ordem.</summary>
        private static List<EventoDeMover> EventosDoMovimento(TarefaAtual tarefa, int? etapaId, int? responsavelId,
            bool etapaMudou, bool responsavelMudou)
        {
            var eventos = new List<EventoDeMover>();

            // 1. A mudança de etapa encerra a elaboração em andamento.
            if (etapaMudou && tarefa.CronometroAberto)
                eventos.Add(new EventoDeMover('F'));

            // 2. A troca de responsável vem antes da mudança de etapa. A pausa só entra quando a etapa não
            //    mudou: quando muda, o 'F' já encerrou a elaboração.
            if (responsavelMudou)
            {
                if (tarefa.CronometroAberto && !etapaMudou)
                    eventos.Add(new EventoDeMover('P', tarefa.ResponsavelId, tarefa.EtapaId, TrocaDeColaborador));
                eventos.Add(new EventoDeMover('A', responsavelId, etapaId));
            }

            // 3. A mudança de etapa leva o responsável de antes, que fez a etapa que está sendo deixada.
            if (etapaMudou)
                eventos.Add(new EventoDeMover('E', tarefa.ResponsavelId, etapaId));

            return eventos;
        }

        private static DecisaoDeMover Recusar(MotivoDaRecusa motivo, string mensagem) =>
            new(new Recusa(motivo, mensagem), null, false, []);

        private static DecisaoDeTrocar RecusarTroca(MotivoDaRecusa motivo, string mensagem) =>
            new(new Recusa(motivo, mensagem), []);
    }
}
