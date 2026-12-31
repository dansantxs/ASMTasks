using Microsoft.Data.SqlClient;
using Respawn;
using Respawn.Graph;
using Testcontainers.MsSql;

namespace API.Testes.Infra
{
    /// <summary>
    /// Banco dos testes (ADR 0002, itens 3 e 4): um SQL Server em container pelo Testcontainers, ou
    /// o servidor de ASMTASKS_TESTES_SQL. A cada execução cria um banco novo, com nome de teste, a
    /// partir do schema.sql; zera os dados (Respawn) antes de cada caso; e sobe a API em processo
    /// apontando para ele. Sem Docker e sem a variável, os testes de banco falham com a explicação.
    /// </summary>
    public sealed class BancoDeTeste : IAsyncLifetime
    {
        // A API sincroniza os níveis de acesso padrão ao subir (NivelAcesso.SincronizarPadroesAsync).
        private static readonly Table[] _tabelasMantidas = ["NivelAcesso", "NivelAcessoPermissao"];

        private MsSqlContainer? _container;
        private Respawner? _respawner;
        private bool _servidorExterno;
        private string _stringConexaoServidor = string.Empty;

        public string NomeDoBanco { get; } = ConfiguracaoDeTeste.PrefixoDoBanco + Guid.NewGuid().ToString("N")[..12];

        public string StringConexao { get; private set; } = string.Empty;

        public ApiDeTeste Api { get; private set; } = null!;

        public async ValueTask InitializeAsync()
        {
            _stringConexaoServidor = await SubirServidorAsync();
            StringConexao = await CriarBancoAsync(NomeDoBanco);

            Api = new ApiDeTeste(StringConexao);
            // Força a subida agora: o Program.cs sincroniza os níveis de acesso no banco novo.
            _ = Api.Server;

            await using var con = await AbrirConexaoAsync();
            _respawner = await Respawner.CreateAsync(con, new RespawnerOptions
            {
                DbAdapter = DbAdapter.SqlServer,
                TablesToIgnore = _tabelasMantidas
            });
        }

        public async ValueTask DisposeAsync()
        {
            if (Api != null)
                await Api.DisposeAsync();

            if (_servidorExterno && !string.IsNullOrEmpty(_stringConexaoServidor))
            {
                await ApagarBancoAsync(NomeDoBanco);
            }

            if (_container != null)
                await _container.DisposeAsync();
        }

        /// <summary>Apaga os dados e solta o relógio do caso anterior (M01-04). Chamado antes de cada teste de banco.</summary>
        public async Task ZerarAsync()
        {
            Api.Relogio.Fixar(null);
            await using var con = await AbrirConexaoAsync();
            await _respawner!.ResetAsync(con);
        }

        public async Task<SqlConnection> AbrirConexaoAsync()
        {
            var con = new SqlConnection(StringConexao);
            await con.OpenAsync();
            return con;
        }

        /// <summary>
        /// Um banco só do teste, com a estrutura do schema.sql e sem a API, para o que muda a estrutura (scripts de
        /// migração). É apagado no fim.
        /// </summary>
        public async Task ComBancoProprioAsync(Func<SqlConnection, Task> usar)
        {
            var nome = ConfiguracaoDeTeste.PrefixoDoBanco + Guid.NewGuid().ToString("N")[..12];
            try
            {
                await using var con = new SqlConnection(await CriarBancoAsync(nome));
                await con.OpenAsync();
                await usar(con);
            }
            finally
            {
                await ApagarBancoAsync(nome);
            }
        }

        private async Task ApagarBancoAsync(string nome)
        {
            SqlConnection.ClearAllPools();
            await using var con = new SqlConnection(_stringConexaoServidor);
            await con.OpenAsync();
            await using var cmd = con.CreateCommand();
            cmd.CommandText =
                $"IF DB_ID(N'{nome}') IS NOT NULL BEGIN " +
                $"ALTER DATABASE [{nome}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                $"DROP DATABASE [{nome}]; END";
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task<string> SubirServidorAsync()
        {
            var externo = Environment.GetEnvironmentVariable(ConfiguracaoDeTeste.VariavelServidorSql);
            if (!string.IsNullOrWhiteSpace(externo))
            {
                _servidorExterno = true;
                return new SqlConnectionStringBuilder(externo) { InitialCatalog = "master" }.ConnectionString;
            }

            try
            {
                _container = new MsSqlBuilder(ConfiguracaoDeTeste.ImagemSqlServer)
                    .WithEnvironment("TZ", ConfiguracaoDeTeste.Fuso)
                    .Build();
                await _container.StartAsync();
                return _container.GetConnectionString();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "Os testes de banco (Categoria=Banco) precisam do Docker em execução (Docker Desktop aberto) " +
                    $"para subir o SQL Server ({ConfiguracaoDeTeste.ImagemSqlServer}), ou da variável " +
                    $"{ConfiguracaoDeTeste.VariavelServidorSql} com a string de conexão de um SQL Server já rodando. " +
                    "Sem nenhum dos dois, rode só os outros com --filter \"Categoria!=Banco\". Ver GUIA-POWERSHELL.md, " +
                    "\"Rodar os testes\".", ex);
            }
        }

        private async Task<string> CriarBancoAsync(string nome)
        {
            await using (var con = new SqlConnection(_stringConexaoServidor))
            {
                await con.OpenAsync();
                await using var cmd = con.CreateCommand();
                cmd.CommandText = $"CREATE DATABASE [{nome}]";
                await cmd.ExecuteNonQueryAsync();
            }

            var stringConexao = new SqlConnectionStringBuilder(_stringConexaoServidor)
            {
                InitialCatalog = nome,
                TrustServerCertificate = true
            }.ConnectionString;

            await using var conBanco = new SqlConnection(stringConexao);
            await conBanco.OpenAsync();
            foreach (var lote in EsquemaDoBanco.LerLotes())
            {
                await using var cmd = conBanco.CreateCommand();
                cmd.CommandText = lote;
                try
                {
                    await cmd.ExecuteNonQueryAsync();
                }
                catch (SqlException ex)
                {
                    var inicio = lote.Length > 200 ? lote[..200] + "…" : lote;
                    throw new InvalidOperationException($"O schema.sql falhou num banco vazio, no lote:\n{inicio}", ex);
                }
            }

            return stringConexao;
        }
    }

    /// <summary>Os testes de banco rodam em série, com um banco por execução (ADR 0002, item 4).</summary>
    [CollectionDefinition(Nome, DisableParallelization = true)]
    public sealed class ColecaoDoBanco : ICollectionFixture<BancoDeTeste>
    {
        public const string Nome = "Banco";
    }

    /// <summary>
    /// Base dos testes que usam o SQL Server: zera os dados antes de cada teste (M01-04). Toda
    /// classe derivada leva [Collection(ColecaoDoBanco.Nome)] e [Trait("Categoria", "Banco")].
    /// </summary>
    public abstract class TesteDeBanco(BancoDeTeste banco) : IAsyncLifetime
    {
        protected BancoDeTeste Banco { get; } = banco;

        public virtual async ValueTask InitializeAsync() => await Banco.ZerarAsync();

        public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;

        /// <summary>Monta o cadastro do `dado` (com o padrão) no banco.</summary>
        protected Task<CadastroMontado> MontarAsync(System.Text.Json.Nodes.JsonObject? dado = null) =>
            MontadorDeCadastro.MontarAsync(Banco, dado);

        /// <summary>HttpClient da API em processo, autenticado como o colaborador da chave.</summary>
        protected HttpClient ClientePara(CadastroMontado cadastro, string chaveColaborador)
        {
            var cliente = Banco.Api.CreateClient();
            cliente.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", cadastro.TokenDe(chaveColaborador));
            return cliente;
        }
    }
}
