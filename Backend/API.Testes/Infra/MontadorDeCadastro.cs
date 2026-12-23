using System.Globalization;
using System.Text.Json.Nodes;
using API.Models;
using Microsoft.Data.SqlClient;

namespace API.Testes.Infra
{
    /// <summary>Ids gravados para cada chave do caso, e o token de cada colaborador.</summary>
    public sealed class CadastroMontado
    {
        public Dictionary<string, int> Setores { get; } = [];
        public Dictionary<string, int> Etapas { get; } = [];
        public Dictionary<string, int> Clientes { get; } = [];
        public Dictionary<string, int> Projetos { get; } = [];
        public Dictionary<string, int> Tarefas { get; } = [];
        /// <summary>Chave do projeto de cada tarefa (pela chave da tarefa).</summary>
        public Dictionary<string, string> ProjetoDaTarefa { get; } = [];
        public Dictionary<string, ColaboradorMontado> Colaboradores { get; } = [];
        public int PrioridadeId { get; set; }
        public int CargoId { get; set; }

        public ColaboradorMontado Colaborador(string chave) =>
            Colaboradores.TryGetValue(chave, out var col)
                ? col
                : throw new InvalidOperationException($"O caso cita o colaborador \"{chave}\", que não está no cadastro.");

        /// <summary>Chave do colaborador pelo id que a API devolve (null fica null).</summary>
        public string? ChaveDoColaborador(int? id) =>
            id == null ? null : Colaboradores.FirstOrDefault(p => p.Value.Id == id).Key ?? $"#{id}";

        public string? ChaveDaEtapa(int? id) => ChavePorId(Etapas, id);

        public string? ChaveDoSetor(int? id) => ChavePorId(Setores, id);

        public string? ChaveDaTarefa(int? id) => ChavePorId(Tarefas, id);

        public int IdDaTarefa(string chave) =>
            Tarefas.TryGetValue(chave, out var id)
                ? id
                : throw new InvalidOperationException($"O caso cita a tarefa \"{chave}\", que não está em dado.tarefas.");

        public int IdDaEtapa(string chave) =>
            Etapas.TryGetValue(chave, out var id)
                ? id
                : throw new InvalidOperationException($"O caso cita a etapa \"{chave}\", que não está no cadastro.");

        // Id sem chave no caso (não deveria acontecer) aparece como "#id" na diferença.
        private static string? ChavePorId(Dictionary<string, int> ids, int? id) =>
            id == null ? null : ids.FirstOrDefault(p => p.Value == id).Key ?? $"#{id}";

        public string TokenDe(string chaveColaborador)
        {
            var col = Colaborador(chaveColaborador);
            return TokenDeTeste.Gerar(col.UsuarioId, col.Id, col.Nome, col.Administrador, col.Login, col.NivelAcessoId);
        }
    }

    public sealed record ColaboradorMontado(int Id, int UsuarioId, string Nome, string Login, bool Administrador, int NivelAcessoId);

    /// <summary>
    /// Montador do cadastro básico no banco: junta o Testes/casos/cadastro-padrao.json com o `dado` do
    /// caso e grava com ADO.NET e SQL parametrizado, como os DAOs (design do M01). O frontend faz a
    /// mesma junção em Frontend/testes/casos/montador.js.
    /// </summary>
    public static class MontadorDeCadastro
    {
        public static readonly string[] SecoesDoCadastro = ["setores", "colaboradores", "etapas", "clientes", "projetos"];

        private const string SenhaDeTeste = "teste123";

        /// <summary>Cadastro efetivo: padrão + `dado` (chave nova acrescenta, existente altera os campos escritos, null remove).</summary>
        public static JsonObject JuntarCadastro(JsonObject? dado, JsonObject? padrao = null)
        {
            dado ??= new JsonObject();
            var usarPadrao = dado["cadastroPadrao"]?.GetValue<bool>() ?? true;
            var basePadrao = usarPadrao ? (padrao ?? Casos.CadastroPadrao()) : new JsonObject();

            var cadastro = new JsonObject();
            foreach (var secao in SecoesDoCadastro)
            {
                var itens = basePadrao[secao]?.DeepClone() as JsonObject ?? new JsonObject();
                if (dado[secao] is JsonObject doCaso)
                {
                    foreach (var (chave, valor) in doCaso)
                    {
                        if (valor is null)
                        {
                            itens.Remove(chave);
                            continue;
                        }
                        var item = itens[chave] as JsonObject ?? new JsonObject();
                        foreach (var (campo, valorCampo) in (JsonObject)valor)
                            item[campo] = valorCampo?.DeepClone();
                        itens[chave] = item;
                    }
                }
                cadastro[secao] = itens;
            }
            cadastro["tarefas"] = dado["tarefas"]?.DeepClone() ?? new JsonObject();
            return cadastro;
        }

        public static async Task<CadastroMontado> MontarAsync(BancoDeTeste banco, JsonObject? dado)
        {
            var efetivo = JuntarCadastro(dado);
            var montado = new CadastroMontado();
            var agora = DateTime.Now;

            await using var con = await banco.AbrirConexaoAsync();

            montado.CargoId = await InserirAsync(con,
                "INSERT INTO Cargo (Nome, Descricao, Ativo) OUTPUT INSERTED.Id VALUES (@Nome, NULL, 1)",
                ("@Nome", "Cargo de teste"));

            montado.PrioridadeId = await InserirAsync(con,
                "INSERT INTO Prioridade (Nome, Descricao, Cor, Ativo, Ordem) OUTPUT INSERTED.Id VALUES (@Nome, NULL, @Cor, 1, 1)",
                ("@Nome", "Normal"), ("@Cor", "#3B82F6"));

            foreach (var (chave, item) in Itens(efetivo, "setores"))
            {
                montado.Setores[chave] = await InserirAsync(con,
                    "INSERT INTO Setor (Nome, Descricao, Ativo) OUTPUT INSERTED.Id VALUES (@Nome, NULL, @Ativo)",
                    ("@Nome", Texto(item, "nome", chave)), ("@Ativo", Logico(item, "ativo", true)));
            }

            var nivelAdministrador = await NivelAcessoAsync(con, "ADMINISTRADOR");
            var nivelPadrao = await NivelAcessoAsync(con, "PADRAO");
            var senhaHash = Usuario.GerarHashSenha(SenhaDeTeste);
            var n = 0;
            foreach (var (chave, item) in Itens(efetivo, "colaboradores"))
            {
                n++;
                var nome = Texto(item, "nome", chave) ?? chave;
                var ativo = Logico(item, "ativo", true);
                var administrador = Logico(item, "administrador", false);
                var setor = Texto(item, "setor", null)
                            ?? throw new InvalidOperationException($"O colaborador \"{chave}\" está sem setor (o cadastro exige).");
                var colaboradorId = await InserirAsync(con,
                    @"INSERT INTO Colaborador (Nome, CPF, Email, DataNascimento, DataAdmissao, Ativo, SetorId, CargoId)
                      OUTPUT INSERTED.Id
                      VALUES (@Nome, @CPF, @Email, @DataNascimento, @DataAdmissao, @Ativo, @SetorId, @CargoId)",
                    ("@Nome", nome), ("@CPF", $"000.000.{n:000}-00"), ("@Email", $"{chave}@teste.local"),
                    ("@DataNascimento", new DateTime(1990, 1, 1)), ("@DataAdmissao", new DateTime(2020, 1, 1)),
                    ("@Ativo", ativo), ("@SetorId", Id(montado.Setores, setor, "o setor")), ("@CargoId", montado.CargoId));

                var nivel = administrador ? nivelAdministrador : nivelPadrao;
                var usuarioId = await InserirAsync(con,
                    @"INSERT INTO Usuario (ColaboradorId, Login, SenhaHash, Ativo, DataCadastro, NivelAcesso)
                      OUTPUT INSERTED.Id VALUES (@ColaboradorId, @Login, @SenhaHash, @Ativo, @DataCadastro, @NivelAcesso)",
                    ("@ColaboradorId", colaboradorId), ("@Login", chave.ToLowerInvariant()), ("@SenhaHash", senhaHash),
                    ("@Ativo", ativo), ("@DataCadastro", agora), ("@NivelAcesso", nivel));

                montado.Colaboradores[chave] = new ColaboradorMontado(colaboradorId, usuarioId, nome, chave.ToLowerInvariant(), administrador, nivel);
            }

            foreach (var (chave, item) in Itens(efetivo, "etapas"))
            {
                montado.Etapas[chave] = await InserirAsync(con,
                    @"INSERT INTO Etapa (Nome, Descricao, Ativo, Ordem, EhEtapaFinal, EhEtapaTeste)
                      OUTPUT INSERTED.Id VALUES (@Nome, NULL, @Ativo, @Ordem, @Final, @Teste)",
                    ("@Nome", Texto(item, "nome", chave)), ("@Ativo", Logico(item, "ativo", true)),
                    ("@Ordem", item["ordem"]?.GetValue<int>() ?? 0),
                    ("@Final", Logico(item, "final", false)), ("@Teste", Logico(item, "teste", false)));
            }

            n = 0;
            foreach (var (chave, item) in Itens(efetivo, "clientes"))
            {
                n++;
                montado.Clientes[chave] = await InserirAsync(con,
                    @"INSERT INTO Cliente (Nome, Documento, TipoPessoa, Ativo, NomeFantasia)
                      OUTPUT INSERTED.Id VALUES (@Nome, @Documento, 'J', 1, @NomeFantasia)",
                    ("@Nome", Texto(item, "nome", chave)), ("@Documento", $"00.000.000/0001-{n:00}"),
                    ("@NomeFantasia", (object?)Texto(item, "nomeFantasia", null)));
            }

            var cadastradoPor = montado.Colaboradores.TryGetValue("adm", out var adm)
                ? adm.Id
                : montado.Colaboradores.Values.FirstOrDefault()?.Id
                  ?? throw new InvalidOperationException("O caso não tem colaborador para cadastrar o projeto.");

            foreach (var (chave, item) in Itens(efetivo, "projetos"))
            {
                montado.Projetos[chave] = await InserirAsync(con,
                    @"INSERT INTO Projeto (Titulo, Descricao, ClienteId, CadastradoPorColaboradorId, DataCadastro, Ativo, Concluido)
                      OUTPUT INSERTED.Id VALUES (@Titulo, NULL, @ClienteId, @CadastradoPor, @DataCadastro, 1, @Concluido)",
                    ("@Titulo", Texto(item, "titulo", chave)),
                    ("@ClienteId", Id(montado.Clientes, Texto(item, "cliente", "cliente")!, "o cliente")),
                    ("@CadastradoPor", cadastradoPor), ("@DataCadastro", agora),
                    ("@Concluido", Logico(item, "concluido", false)));
            }

            foreach (var (chave, item) in Itens(efetivo, "tarefas"))
            {
                var responsavel = Texto(item, "responsavel", null);
                var etapa = Texto(item, "etapa", null);
                var setor = Texto(item, "setor", null);
                var projeto = Texto(item, "projeto", "projeto")!;
                // Cronômetro aberto = DataHoraInicio preenchida (ETP-10, ETP-11). Só abre o cronômetro:
                // o `I` do histórico não é gravado; o caso que precisa dele o escreve em `historico`.
                var cronometroAberto = Logico(item, "cronometroAberto", false);
                montado.ProjetoDaTarefa[chave] = projeto;
                montado.Tarefas[chave] = await InserirAsync(con,
                    @"INSERT INTO ProjetoTarefa (ProjetoId, Titulo, Descricao, PrioridadeId, ColaboradorResponsavelId,
                                                 DataHoraAtribuicao, EtapaId, DataHoraInicio, SetorId, CadastradoPorColaboradorId, DataCadastro)
                      OUTPUT INSERTED.Id
                      VALUES (@ProjetoId, @Titulo, NULL, @PrioridadeId, @Responsavel, @Atribuicao, @EtapaId, @Inicio, @SetorId,
                              @CadastradoPor, @DataCadastro)",
                    ("@ProjetoId", Id(montado.Projetos, projeto, "o projeto")),
                    ("@Titulo", Texto(item, "titulo", chave)), ("@PrioridadeId", montado.PrioridadeId),
                    ("@Responsavel", responsavel == null ? null : montado.Colaborador(responsavel).Id),
                    ("@Atribuicao", responsavel == null ? null : agora),
                    ("@EtapaId", etapa == null ? null : Id(montado.Etapas, etapa, "a etapa")),
                    ("@Inicio", cronometroAberto ? agora.AddHours(-1) : null),
                    ("@SetorId", setor == null ? null : Id(montado.Setores, setor, "o setor")),
                    ("@CadastradoPor", cadastradoPor), ("@DataCadastro", agora));

                await GravarHistoricoAsync(con, montado, efetivo, chave, item);
            }

            return montado;
        }

        /// <summary>
        /// Histórico da tarefa escrito no caso (`dado.tarefas.&lt;chave&gt;.historico`), gravado como está, na
        /// ordem do caso: { tipo, colaborador, etapa, observacao, dataHora }. O montador não confere se o
        /// histórico combina com a etapa e o responsável da tarefa; isso é do caso.
        /// </summary>
        private static async Task GravarHistoricoAsync(SqlConnection con, CadastroMontado montado, JsonObject efetivo,
            string chaveTarefa, JsonObject tarefa)
        {
            if (tarefa["historico"] is not JsonArray historico) return;
            foreach (var evento in historico.OfType<JsonObject>())
            {
                var tipo = Texto(evento, "tipo", null)
                           ?? throw new InvalidOperationException($"Evento do histórico de \"{chaveTarefa}\" sem tipo.");
                var dataHora = Texto(evento, "dataHora", null)
                               ?? throw new InvalidOperationException($"Evento {tipo} do histórico de \"{chaveTarefa}\" sem dataHora.");
                var colaborador = Texto(evento, "colaborador", null);
                var etapa = Texto(evento, "etapa", null);
                await InserirAsync(con,
                    @"INSERT INTO ProjetoTarefaHistorico (TarefaId, Tipo, ColaboradorId, ColaboradorNome, EtapaId, EtapaNome,
                                                         DataHoraAcao, Observacao)
                      OUTPUT INSERTED.Id
                      VALUES (@TarefaId, @Tipo, @ColaboradorId, @ColaboradorNome, @EtapaId, @EtapaNome, @DataHoraAcao, @Observacao)",
                    ("@TarefaId", montado.Tarefas[chaveTarefa]), ("@Tipo", tipo),
                    ("@ColaboradorId", colaborador == null ? null : montado.Colaborador(colaborador).Id),
                    ("@ColaboradorNome", colaborador == null ? null : montado.Colaborador(colaborador).Nome),
                    ("@EtapaId", etapa == null ? null : Id(montado.Etapas, etapa, "a etapa")),
                    ("@EtapaNome", etapa == null ? null : Texto(efetivo["etapas"]![etapa]!.AsObject(), "nome", etapa)),
                    ("@DataHoraAcao", DateTime.Parse(dataHora, CultureInfo.InvariantCulture, DateTimeStyles.None)),
                    ("@Observacao", Texto(evento, "observacao", null)));
            }
        }

        private static IEnumerable<(string Chave, JsonObject Item)> Itens(JsonObject cadastro, string secao) =>
            (cadastro[secao] as JsonObject ?? new JsonObject())
                .Select(p => (p.Key, p.Value as JsonObject ?? new JsonObject()))
                .ToList();

        private static string? Texto(JsonObject item, string campo, string? padrao) =>
            item.TryGetPropertyValue(campo, out var valor) ? valor?.GetValue<string>() : padrao;

        private static bool Logico(JsonObject item, string campo, bool padrao) =>
            item[campo]?.GetValue<bool>() ?? padrao;

        private static int Id(Dictionary<string, int> ids, string chave, string oQue) =>
            ids.TryGetValue(chave, out var id)
                ? id
                : throw new InvalidOperationException($"O caso cita {oQue} \"{chave}\", que não está no cadastro.");

        private static async Task<int> NivelAcessoAsync(SqlConnection con, string nome)
        {
            await using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT Id FROM NivelAcesso WHERE Nome = @Nome";
            cmd.Parameters.AddWithValue("@Nome", nome);
            return await cmd.ExecuteScalarAsync() is int id
                ? id
                : throw new InvalidOperationException($"O nível de acesso {nome} não existe: a API não sincronizou os padrões ao subir.");
        }

        private static async Task<int> InserirAsync(SqlConnection con, string sql, params (string Nome, object? Valor)[] parametros)
        {
            await using var cmd = con.CreateCommand();
            cmd.CommandText = sql;
            foreach (var (nome, valor) in parametros)
                cmd.Parameters.AddWithValue(nome, valor ?? DBNull.Value);
            return (int)(await cmd.ExecuteScalarAsync())!;
        }
    }
}
