namespace papelaria_gerenciador.Versionamento
{
    /// <summary>
    /// VERSIONAMENTO DO SISTEMA
    ///
    /// Ao abrir, o sistema compara a versão abaixo (MAIOR.MENOR.CORRECAO) com a versão
    /// gravada no banco (tabela versao_sistema). Se forem diferentes, executa em ordem
    /// todos os métodos de versão que faltam até o banco ficar igual à classe.
    ///
    /// Níveis da versão:
    ///   MAIOR    → mudança grande / que quebra compatibilidade (1.x.x → 2.0.0)
    ///   MENOR    → funcionalidade nova                         (1.0.x → 1.1.0)
    ///   CORRECAO → ajuste ou correção                          (1.0.0 → 1.0.1)
    ///
    /// COMO CRIAR UMA VERSÃO NOVA
    ///   1. Escreva o método Versao_X_Y_Z() no fim deste arquivo, com o comentário de data e descrição.
    ///   2. Registre-o na lista Versoes().
    ///   3. Suba as constantes MAIOR / MENOR / CORRECAO.
    ///   4. Abra o sistema: o banco é atualizado sozinho.
    ///
    /// REGRAS
    ///   - Nunca altere um método de versão que já foi executado; crie uma versão nova.
    ///   - Cada versão deve poder rodar de novo sem quebrar (use IF NOT EXISTS / Existe()).
    /// </summary>
    public partial class VersaoSistema
    {
        // ======================= VERSÃO DO SISTEMA =======================
        public const int MAIOR = 1;
        public const int MENOR = 1;
        public const int CORRECAO = 1;
        // =================================================================

        /// <summary>Todas as versões, em ordem crescente.</summary>
        private IEnumerable<ItemVersao> Versoes() => new[]
        {
            V(1, 0, 0, "Estrutura inicial: 15 tabelas, chaves primárias, estrangeiras e restrições", Versao_1_0_0),
            V(1, 0, 1, "Views de consulta: estoque baixo, histórico de vendas e vendas por produto", Versao_1_0_1),
            V(1, 0, 2, "Usuário administrador padrão (admin)", Versao_1_0_2),
            V(1, 1, 0, "Combos e kits: tabelas combos, combos_produtos e vendas_combos", Versao_1_1_0),
            V(1, 1, 1, "Senhas com PBKDF2-SHA256 e salt: coluna senha_hash ampliada", Versao_1_1_1),
        };

        // -----------------------------------------------------------------
        // 1.0.0 - 02/12/2026 - Estrutura inicial: 15 tabelas, PKs, FKs e restrições
        // -----------------------------------------------------------------
        private void Versao_1_0_0()
        {
            Sql("""
                CREATE TABLE IF NOT EXISTS usuarios (
                  id_usuario    INT UNSIGNED AUTO_INCREMENT,
                  nome          VARCHAR(100) NOT NULL,
                  login         VARCHAR(40)  NOT NULL,
                  senha_hash    CHAR(64)     NOT NULL COMMENT 'SHA-256 em hexadecimal',
                  perfil        ENUM('ADMIN','GERENTE','VENDEDOR','ESTOQUISTA') NOT NULL DEFAULT 'VENDEDOR',
                  ativo         BOOLEAN      NOT NULL DEFAULT TRUE,
                  criado_em     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
                  CONSTRAINT pk_usuarios PRIMARY KEY (id_usuario),
                  CONSTRAINT uq_usuarios_login UNIQUE (login)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS clientes (
                  id_cliente    INT UNSIGNED AUTO_INCREMENT,
                  nome          VARCHAR(120) NOT NULL,
                  cpf           CHAR(11)     NULL COMMENT 'Somente dígitos',
                  email         VARCHAR(120) NULL,
                  telefone      VARCHAR(20)  NULL,
                  endereco      VARCHAR(150) NULL,
                  cidade        VARCHAR(80)  NULL,
                  uf            CHAR(2)      NULL,
                  data_cadastro DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
                  ativo         BOOLEAN      NOT NULL DEFAULT TRUE,
                  CONSTRAINT pk_clientes PRIMARY KEY (id_cliente),
                  CONSTRAINT uq_clientes_cpf UNIQUE (cpf),
                  CONSTRAINT ck_clientes_cpf CHECK (cpf IS NULL OR cpf REGEXP '^[0-9]{11}$'),
                  INDEX ix_clientes_nome (nome)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS categorias (
                  id_categoria  INT UNSIGNED AUTO_INCREMENT,
                  nome          VARCHAR(60)  NOT NULL,
                  descricao     VARCHAR(255) NULL,
                  CONSTRAINT pk_categorias PRIMARY KEY (id_categoria),
                  CONSTRAINT uq_categorias_nome UNIQUE (nome)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS fornecedores (
                  id_fornecedor INT UNSIGNED AUTO_INCREMENT,
                  razao_social  VARCHAR(150) NOT NULL,
                  nome_fantasia VARCHAR(120) NULL,
                  cnpj          CHAR(14)     NOT NULL COMMENT 'Somente dígitos',
                  email         VARCHAR(120) NULL,
                  telefone      VARCHAR(20)  NULL,
                  endereco      VARCHAR(150) NULL,
                  cidade        VARCHAR(80)  NULL,
                  uf            CHAR(2)      NULL,
                  ativo         BOOLEAN      NOT NULL DEFAULT TRUE,
                  CONSTRAINT pk_fornecedores PRIMARY KEY (id_fornecedor),
                  CONSTRAINT uq_fornecedores_cnpj UNIQUE (cnpj),
                  CONSTRAINT ck_fornecedores_cnpj CHECK (cnpj REGEXP '^[0-9]{14}$')
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS produtos (
                  id_produto    INT UNSIGNED AUTO_INCREMENT,
                  id_categoria  INT UNSIGNED  NOT NULL,
                  codigo_barras VARCHAR(20)   NULL,
                  nome          VARCHAR(120)  NOT NULL,
                  descricao     VARCHAR(255)  NULL,
                  unidade       VARCHAR(5)    NOT NULL DEFAULT 'UN',
                  preco_custo   DECIMAL(10,2) NOT NULL DEFAULT 0,
                  preco_venda   DECIMAL(10,2) NOT NULL,
                  ativo         BOOLEAN       NOT NULL DEFAULT TRUE,
                  CONSTRAINT pk_produtos PRIMARY KEY (id_produto),
                  CONSTRAINT uq_produtos_codigo UNIQUE (codigo_barras),
                  CONSTRAINT fk_produtos_categoria FOREIGN KEY (id_categoria)
                    REFERENCES categorias (id_categoria) ON UPDATE CASCADE ON DELETE RESTRICT,
                  CONSTRAINT ck_produtos_precos CHECK (preco_custo >= 0 AND preco_venda >= 0),
                  INDEX ix_produtos_nome (nome)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS estoque (
                  id_estoque     INT UNSIGNED AUTO_INCREMENT,
                  id_produto     INT UNSIGNED NOT NULL,
                  quantidade     INT          NOT NULL DEFAULT 0,
                  estoque_minimo INT          NOT NULL DEFAULT 5,
                  localizacao    VARCHAR(40)  NULL COMMENT 'Ex.: corredor/prateleira',
                  atualizado_em  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
                  CONSTRAINT pk_estoque PRIMARY KEY (id_estoque),
                  CONSTRAINT uq_estoque_produto UNIQUE (id_produto),
                  CONSTRAINT fk_estoque_produto FOREIGN KEY (id_produto)
                    REFERENCES produtos (id_produto) ON UPDATE CASCADE ON DELETE CASCADE,
                  CONSTRAINT ck_estoque_qtd CHECK (quantidade >= 0 AND estoque_minimo >= 0)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS fornecedores_produtos (
                  id_fornecedor      INT UNSIGNED  NOT NULL,
                  id_produto         INT UNSIGNED  NOT NULL,
                  preco_compra       DECIMAL(10,2) NOT NULL,
                  prazo_entrega_dias SMALLINT      NOT NULL DEFAULT 7,
                  CONSTRAINT pk_fornecedores_produtos PRIMARY KEY (id_fornecedor, id_produto),
                  CONSTRAINT fk_fp_fornecedor FOREIGN KEY (id_fornecedor)
                    REFERENCES fornecedores (id_fornecedor) ON UPDATE CASCADE ON DELETE CASCADE,
                  CONSTRAINT fk_fp_produto FOREIGN KEY (id_produto)
                    REFERENCES produtos (id_produto) ON UPDATE CASCADE ON DELETE CASCADE,
                  CONSTRAINT ck_fp_valores CHECK (preco_compra >= 0 AND prazo_entrega_dias >= 0)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS promocoes (
                  id_promocao         INT UNSIGNED AUTO_INCREMENT,
                  nome                VARCHAR(80)  NOT NULL,
                  descricao           VARCHAR(255) NULL,
                  percentual_desconto DECIMAL(5,2) NOT NULL,
                  data_inicio         DATE         NOT NULL,
                  data_fim            DATE         NOT NULL,
                  ativa               BOOLEAN      NOT NULL DEFAULT TRUE,
                  CONSTRAINT pk_promocoes PRIMARY KEY (id_promocao),
                  CONSTRAINT ck_promocoes_percentual CHECK (percentual_desconto > 0 AND percentual_desconto <= 90),
                  CONSTRAINT ck_promocoes_periodo CHECK (data_fim >= data_inicio)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS promocoes_produtos (
                  id_promocao INT UNSIGNED NOT NULL,
                  id_produto  INT UNSIGNED NOT NULL,
                  CONSTRAINT pk_promocoes_produtos PRIMARY KEY (id_promocao, id_produto),
                  CONSTRAINT fk_pp_promocao FOREIGN KEY (id_promocao)
                    REFERENCES promocoes (id_promocao) ON UPDATE CASCADE ON DELETE CASCADE,
                  CONSTRAINT fk_pp_produto FOREIGN KEY (id_produto)
                    REFERENCES produtos (id_produto) ON UPDATE CASCADE ON DELETE CASCADE
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS vendas (
                  id_venda        INT UNSIGNED AUTO_INCREMENT,
                  id_cliente      INT UNSIGNED  NULL COMMENT 'NULL = consumidor não identificado',
                  id_usuario      INT UNSIGNED  NOT NULL COMMENT 'Vendedor responsável',
                  data_hora       DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
                  subtotal        DECIMAL(12,2) NOT NULL DEFAULT 0,
                  desconto        DECIMAL(12,2) NOT NULL DEFAULT 0,
                  valor_total     DECIMAL(12,2) NOT NULL DEFAULT 0,
                  forma_pagamento ENUM('DINHEIRO','DEBITO','CREDITO','PIX') NOT NULL,
                  status          ENUM('CONCLUIDA','CANCELADA') NOT NULL DEFAULT 'CONCLUIDA',
                  CONSTRAINT pk_vendas PRIMARY KEY (id_venda),
                  CONSTRAINT fk_vendas_cliente FOREIGN KEY (id_cliente)
                    REFERENCES clientes (id_cliente) ON UPDATE CASCADE ON DELETE SET NULL,
                  CONSTRAINT fk_vendas_usuario FOREIGN KEY (id_usuario)
                    REFERENCES usuarios (id_usuario) ON UPDATE CASCADE ON DELETE RESTRICT,
                  CONSTRAINT ck_vendas_valores CHECK (subtotal >= 0 AND desconto >= 0 AND valor_total >= 0),
                  INDEX ix_vendas_data (data_hora)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS itens_venda (
                  id_item_venda  INT UNSIGNED AUTO_INCREMENT,
                  id_venda       INT UNSIGNED  NOT NULL,
                  id_produto     INT UNSIGNED  NOT NULL,
                  quantidade     INT           NOT NULL,
                  preco_unitario DECIMAL(10,2) NOT NULL COMMENT 'Preço praticado no momento da venda',
                  desconto       DECIMAL(10,2) NOT NULL DEFAULT 0,
                  subtotal       DECIMAL(12,2) AS (quantidade * preco_unitario - desconto) STORED,
                  CONSTRAINT pk_itens_venda PRIMARY KEY (id_item_venda),
                  CONSTRAINT uq_itens_venda UNIQUE (id_venda, id_produto),
                  CONSTRAINT fk_iv_venda FOREIGN KEY (id_venda)
                    REFERENCES vendas (id_venda) ON UPDATE CASCADE ON DELETE CASCADE,
                  CONSTRAINT fk_iv_produto FOREIGN KEY (id_produto)
                    REFERENCES produtos (id_produto) ON UPDATE CASCADE ON DELETE RESTRICT,
                  CONSTRAINT ck_iv_valores CHECK (quantidade > 0 AND preco_unitario >= 0 AND desconto >= 0)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS pedidos_compra (
                  id_pedido_compra INT UNSIGNED AUTO_INCREMENT,
                  id_fornecedor    INT UNSIGNED  NOT NULL,
                  id_usuario       INT UNSIGNED  NOT NULL,
                  data_pedido      DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
                  data_recebimento DATETIME      NULL,
                  status           ENUM('ABERTO','RECEBIDO','CANCELADO') NOT NULL DEFAULT 'ABERTO',
                  valor_total      DECIMAL(12,2) NOT NULL DEFAULT 0,
                  observacao       VARCHAR(255)  NULL,
                  CONSTRAINT pk_pedidos_compra PRIMARY KEY (id_pedido_compra),
                  CONSTRAINT fk_pc_fornecedor FOREIGN KEY (id_fornecedor)
                    REFERENCES fornecedores (id_fornecedor) ON UPDATE CASCADE ON DELETE RESTRICT,
                  CONSTRAINT fk_pc_usuario FOREIGN KEY (id_usuario)
                    REFERENCES usuarios (id_usuario) ON UPDATE CASCADE ON DELETE RESTRICT,
                  CONSTRAINT ck_pc_valor CHECK (valor_total >= 0)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS itens_pedido_compra (
                  id_item_pedido   INT UNSIGNED AUTO_INCREMENT,
                  id_pedido_compra INT UNSIGNED  NOT NULL,
                  id_produto       INT UNSIGNED  NOT NULL,
                  quantidade       INT           NOT NULL,
                  custo_unitario   DECIMAL(10,2) NOT NULL,
                  subtotal         DECIMAL(12,2) AS (quantidade * custo_unitario) STORED,
                  CONSTRAINT pk_itens_pedido_compra PRIMARY KEY (id_item_pedido),
                  CONSTRAINT uq_itens_pedido UNIQUE (id_pedido_compra, id_produto),
                  CONSTRAINT fk_ipc_pedido FOREIGN KEY (id_pedido_compra)
                    REFERENCES pedidos_compra (id_pedido_compra) ON UPDATE CASCADE ON DELETE CASCADE,
                  CONSTRAINT fk_ipc_produto FOREIGN KEY (id_produto)
                    REFERENCES produtos (id_produto) ON UPDATE CASCADE ON DELETE RESTRICT,
                  CONSTRAINT ck_ipc_valores CHECK (quantidade > 0 AND custo_unitario >= 0)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS movimentacoes_estoque (
                  id_movimentacao  INT UNSIGNED AUTO_INCREMENT,
                  id_produto       INT UNSIGNED NOT NULL,
                  id_usuario       INT UNSIGNED NOT NULL,
                  tipo             ENUM('ENTRADA','SAIDA') NOT NULL,
                  quantidade       INT          NOT NULL,
                  motivo           ENUM('COMPRA','VENDA','AJUSTE','DEVOLUCAO','PERDA') NOT NULL,
                  id_venda         INT UNSIGNED NULL,
                  id_pedido_compra INT UNSIGNED NULL,
                  observacao       VARCHAR(255) NULL,
                  data_hora        DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
                  CONSTRAINT pk_movimentacoes PRIMARY KEY (id_movimentacao),
                  CONSTRAINT fk_mov_produto FOREIGN KEY (id_produto)
                    REFERENCES produtos (id_produto) ON UPDATE CASCADE ON DELETE RESTRICT,
                  CONSTRAINT fk_mov_usuario FOREIGN KEY (id_usuario)
                    REFERENCES usuarios (id_usuario) ON UPDATE CASCADE ON DELETE RESTRICT,
                  CONSTRAINT fk_mov_venda FOREIGN KEY (id_venda)
                    REFERENCES vendas (id_venda) ON UPDATE CASCADE ON DELETE SET NULL,
                  CONSTRAINT fk_mov_pedido FOREIGN KEY (id_pedido_compra)
                    REFERENCES pedidos_compra (id_pedido_compra) ON UPDATE CASCADE ON DELETE SET NULL,
                  CONSTRAINT ck_mov_qtd CHECK (quantidade > 0),
                  INDEX ix_mov_data (data_hora)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS auditoria (
                  id_auditoria  BIGINT UNSIGNED AUTO_INCREMENT,
                  id_usuario    INT UNSIGNED NULL,
                  tabela        VARCHAR(40)  NOT NULL,
                  operacao      ENUM('INSERT','UPDATE','DELETE','LOGIN') NOT NULL,
                  id_registro   INT UNSIGNED NULL,
                  detalhes      VARCHAR(500) NULL,
                  data_hora     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
                  CONSTRAINT pk_auditoria PRIMARY KEY (id_auditoria),
                  CONSTRAINT fk_auditoria_usuario FOREIGN KEY (id_usuario)
                    REFERENCES usuarios (id_usuario) ON UPDATE CASCADE ON DELETE SET NULL
                ) ENGINE=InnoDB
                """);
        }

        // -----------------------------------------------------------------
        // 1.0.1 - 02/12/2026 - Views: estoque baixo, histórico de vendas e vendas por produto
        // -----------------------------------------------------------------
        private void Versao_1_0_1()
        {
            Sql("""
                CREATE OR REPLACE VIEW vw_estoque_baixo AS
                SELECT p.id_produto, p.nome AS produto, c.nome AS categoria,
                       e.quantidade, e.estoque_minimo, e.localizacao
                FROM produtos p
                JOIN categorias c ON c.id_categoria = p.id_categoria
                JOIN estoque e    ON e.id_produto   = p.id_produto
                WHERE p.ativo = TRUE AND e.quantidade <= e.estoque_minimo
                """);

            Sql("""
                CREATE OR REPLACE VIEW vw_historico_vendas AS
                SELECT v.id_venda, v.data_hora,
                       COALESCE(cl.nome, 'Consumidor') AS cliente,
                       u.nome AS vendedor,
                       v.forma_pagamento, v.subtotal, v.desconto, v.valor_total, v.status,
                       (SELECT SUM(iv.quantidade) FROM itens_venda iv WHERE iv.id_venda = v.id_venda) AS qtd_itens
                FROM vendas v
                LEFT JOIN clientes cl ON cl.id_cliente = v.id_cliente
                JOIN usuarios u       ON u.id_usuario  = v.id_usuario
                """);

            Sql("""
                CREATE OR REPLACE VIEW vw_vendas_por_produto AS
                SELECT p.id_produto, p.nome AS produto, c.nome AS categoria,
                       SUM(iv.quantidade) AS quantidade_vendida,
                       SUM(iv.subtotal)   AS faturamento
                FROM itens_venda iv
                JOIN vendas v     ON v.id_venda     = iv.id_venda AND v.status = 'CONCLUIDA'
                JOIN produtos p   ON p.id_produto   = iv.id_produto
                JOIN categorias c ON c.id_categoria = p.id_categoria
                GROUP BY p.id_produto, p.nome, c.nome
                """);
        }

        // -----------------------------------------------------------------
        // 1.0.2 - 02/12/2026 - Usuário administrador padrão (só cria se não existir)
        //         login: admin  |  senha inicial: admin123
        // -----------------------------------------------------------------
        private void Versao_1_0_2()
        {
            if (!Existe("SELECT 1 FROM usuarios WHERE login = 'admin'"))
                Sql("""
                    INSERT INTO usuarios (nome, login, senha_hash, perfil)
                    VALUES ('Administrador do Sistema', 'admin', SHA2('admin123', 256), 'ADMIN')
                    """);
        }

        // -----------------------------------------------------------------
        // 1.1.0 - 02/12/2026 - Combos e kits
        //   combos          → o combo/kit em si (nome e preço especial)
        //   combos_produtos → N:N combo × produto: quais produtos e quantos de cada formam o combo
        //   vendas_combos   → N:N venda × combo: quais combos saíram em cada venda e por quanto
        //   Ao vender um combo, os produtos dele entram em itens_venda (baixa normal no estoque)
        //   com o desconto que leva o total ao preço do combo.
        // -----------------------------------------------------------------
        private void Versao_1_1_0()
        {
            Sql("""
                CREATE TABLE IF NOT EXISTS combos (
                  id_combo   INT UNSIGNED AUTO_INCREMENT,
                  nome       VARCHAR(80)   NOT NULL,
                  descricao  VARCHAR(255)  NULL,
                  preco      DECIMAL(10,2) NOT NULL COMMENT 'Preço do combo inteiro',
                  ativo      BOOLEAN       NOT NULL DEFAULT TRUE,
                  criado_em  DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
                  CONSTRAINT pk_combos PRIMARY KEY (id_combo),
                  CONSTRAINT uq_combos_nome UNIQUE (nome),
                  CONSTRAINT ck_combos_preco CHECK (preco > 0)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS combos_produtos (
                  id_combo   INT UNSIGNED NOT NULL,
                  id_produto INT UNSIGNED NOT NULL,
                  quantidade INT          NOT NULL DEFAULT 1,
                  CONSTRAINT pk_combos_produtos PRIMARY KEY (id_combo, id_produto),
                  CONSTRAINT fk_cp_combo FOREIGN KEY (id_combo)
                    REFERENCES combos (id_combo) ON UPDATE CASCADE ON DELETE CASCADE,
                  CONSTRAINT fk_cp_produto FOREIGN KEY (id_produto)
                    REFERENCES produtos (id_produto) ON UPDATE CASCADE ON DELETE RESTRICT,
                  CONSTRAINT ck_cp_quantidade CHECK (quantidade > 0)
                ) ENGINE=InnoDB
                """);

            Sql("""
                CREATE TABLE IF NOT EXISTS vendas_combos (
                  id_venda       INT UNSIGNED  NOT NULL,
                  id_combo       INT UNSIGNED  NOT NULL,
                  quantidade     INT           NOT NULL,
                  preco_unitario DECIMAL(10,2) NOT NULL COMMENT 'Preço do combo no momento da venda',
                  CONSTRAINT pk_vendas_combos PRIMARY KEY (id_venda, id_combo),
                  CONSTRAINT fk_vc_venda FOREIGN KEY (id_venda)
                    REFERENCES vendas (id_venda) ON UPDATE CASCADE ON DELETE CASCADE,
                  CONSTRAINT fk_vc_combo FOREIGN KEY (id_combo)
                    REFERENCES combos (id_combo) ON UPDATE CASCADE ON DELETE RESTRICT,
                  CONSTRAINT ck_vc_valores CHECK (quantidade > 0 AND preco_unitario >= 0)
                ) ENGINE=InnoDB
                """);
        }

        // -----------------------------------------------------------------
        // 1.1.1 - 07/12/2026 - Senhas com PBKDF2-SHA256 + salt (antes: SHA-256 puro)
        //   A coluna passa a caber o formato pbkdf2-sha256$iteracoes$salt$hash.
        //   Hashes SHA-256 antigos continuam aceitos e viram PBKDF2 no próximo login.
        // -----------------------------------------------------------------
        private void Versao_1_1_1()
        {
            Sql("""
                ALTER TABLE usuarios
                  MODIFY senha_hash VARCHAR(255) NOT NULL
                  COMMENT 'PBKDF2-SHA256 (pbkdf2-sha256$iter$salt$hash); SHA-256 legado é convertido no 1º login'
                """);
        }
    }
}
