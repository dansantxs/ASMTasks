namespace API.Testes.Infra
{
    /// <summary>Valores que a API recebe nos testes, no lugar dos segredos de produção.</summary>
    public static class ConfiguracaoDeTeste
    {
        /// <summary>Chave do JWT só dos testes (Jwt:Key). Pelo menos 32 bytes, como pede o HmacSha256.</summary>
        public const string ChaveJwt = "chave-de-teste-do-asmtasks-nao-usar-em-producao-0123456789";

        // Os mesmos padrões do appsettings.json e do AuthController.
        public const string EmissorJwt = "ASMTasks";
        public const string AudienciaJwt = "ASMTasks.Frontend";

        /// <summary>Fuso do container (igual ao docker-compose.yml) e do processo de teste no CI.</summary>
        public const string Fuso = "America/Sao_Paulo";

        /// <summary>Imagem do SQL Server: a mesma do docker-compose.yml (ADR 0002, item 3).</summary>
        public const string ImagemSqlServer = "mcr.microsoft.com/mssql/server:2022-latest";

        /// <summary>Servidor SQL já rodando, no lugar do container (ADR 0002, item 3).</summary>
        public const string VariavelServidorSql = "ASMTASKS_TESTES_SQL";

        /// <summary>Prefixo do banco criado pelos testes; nunca é o banco ASMTasks.</summary>
        public const string PrefixoDoBanco = "ASMTasks_Testes_";

        /// <summary>Trait dos testes que usam o SQL Server (filtro "Categoria!=Banco" sem Docker).</summary>
        public const string Categoria = "Categoria";
        public const string Banco = "Banco";
    }
}
