-- =====================================================================
--  SISTEMA GERENCIADOR DE PAPELARIA - Script completo do banco (MySQL 8)
--  Disciplina: Programação Visual - Atividade Final
--  Conteúdo: criação do schema, tabelas, restrições, índices, views e
--            massa de dados para demonstração.
-- =====================================================================

DROP DATABASE IF EXISTS papelaria;
CREATE DATABASE papelaria
  DEFAULT CHARACTER SET utf8mb4
  DEFAULT COLLATE utf8mb4_0900_ai_ci;
USE papelaria;

-- ---------------------------------------------------------------------
-- 1. USUARIOS - operadores do sistema (login e controle de permissões)
-- ---------------------------------------------------------------------
CREATE TABLE usuarios (
  id_usuario    INT UNSIGNED AUTO_INCREMENT,
  nome          VARCHAR(100) NOT NULL,
  login         VARCHAR(40)  NOT NULL,
  senha_hash    VARCHAR(255) NOT NULL COMMENT 'PBKDF2-SHA256 (pbkdf2-sha256$iter$salt$hash); SHA-256 legado é convertido no 1º login',
  perfil        ENUM('ADMIN','GERENTE','VENDEDOR','ESTOQUISTA') NOT NULL DEFAULT 'VENDEDOR',
  ativo         BOOLEAN      NOT NULL DEFAULT TRUE,
  criado_em     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT pk_usuarios PRIMARY KEY (id_usuario),
  CONSTRAINT uq_usuarios_login UNIQUE (login)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 2. CLIENTES
-- ---------------------------------------------------------------------
CREATE TABLE clientes (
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
  CONSTRAINT ck_clientes_cpf CHECK (cpf IS NULL OR cpf REGEXP '^[0-9]{11}$')
) ENGINE=InnoDB;
CREATE INDEX ix_clientes_nome ON clientes (nome);

-- ---------------------------------------------------------------------
-- 3. CATEGORIAS
-- ---------------------------------------------------------------------
CREATE TABLE categorias (
  id_categoria  INT UNSIGNED AUTO_INCREMENT,
  nome          VARCHAR(60)  NOT NULL,
  descricao     VARCHAR(255) NULL,
  CONSTRAINT pk_categorias PRIMARY KEY (id_categoria),
  CONSTRAINT uq_categorias_nome UNIQUE (nome)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 4. FORNECEDORES
-- ---------------------------------------------------------------------
CREATE TABLE fornecedores (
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
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 5. PRODUTOS (N:1 com CATEGORIAS)
-- ---------------------------------------------------------------------
CREATE TABLE produtos (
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
  CONSTRAINT ck_produtos_precos CHECK (preco_custo >= 0 AND preco_venda >= 0)
) ENGINE=InnoDB;
CREATE INDEX ix_produtos_nome ON produtos (nome);

-- ---------------------------------------------------------------------
-- 6. ESTOQUE (1:1 com PRODUTOS) - saldo atual por produto
-- ---------------------------------------------------------------------
CREATE TABLE estoque (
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
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 7. FORNECEDORES_PRODUTOS  (N:N  Fornecedor <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE fornecedores_produtos (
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
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 8. PROMOCOES
-- ---------------------------------------------------------------------
CREATE TABLE promocoes (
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
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 9. PROMOCOES_PRODUTOS  (N:N  Promoção <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE promocoes_produtos (
  id_promocao INT UNSIGNED NOT NULL,
  id_produto  INT UNSIGNED NOT NULL,
  CONSTRAINT pk_promocoes_produtos PRIMARY KEY (id_promocao, id_produto),
  CONSTRAINT fk_pp_promocao FOREIGN KEY (id_promocao)
    REFERENCES promocoes (id_promocao) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT fk_pp_produto FOREIGN KEY (id_produto)
    REFERENCES produtos (id_produto) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 10. VENDAS
-- ---------------------------------------------------------------------
CREATE TABLE vendas (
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
  CONSTRAINT ck_vendas_valores CHECK (subtotal >= 0 AND desconto >= 0 AND valor_total >= 0)
) ENGINE=InnoDB;
CREATE INDEX ix_vendas_data ON vendas (data_hora);

-- ---------------------------------------------------------------------
-- 11. ITENS_VENDA  (N:N  Venda <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE itens_venda (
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
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 12. PEDIDOS_COMPRA  (compras feitas aos fornecedores)
-- ---------------------------------------------------------------------
CREATE TABLE pedidos_compra (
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
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 13. ITENS_PEDIDO_COMPRA  (N:N  Pedido de Compra <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE itens_pedido_compra (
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
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 14. MOVIMENTACOES_ESTOQUE  (histórico de entradas e saídas)
-- ---------------------------------------------------------------------
CREATE TABLE movimentacoes_estoque (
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
  CONSTRAINT ck_mov_qtd CHECK (quantidade > 0)
) ENGINE=InnoDB;
CREATE INDEX ix_mov_data ON movimentacoes_estoque (data_hora);

-- ---------------------------------------------------------------------
-- 15. AUDITORIA  (registro de operações - diferencial)
-- ---------------------------------------------------------------------
CREATE TABLE auditoria (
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
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 16. COMBOS  (combos e kits vendidos por um preço especial - diferencial)
-- ---------------------------------------------------------------------
CREATE TABLE combos (
  id_combo   INT UNSIGNED AUTO_INCREMENT,
  nome       VARCHAR(80)   NOT NULL,
  descricao  VARCHAR(255)  NULL,
  preco      DECIMAL(10,2) NOT NULL COMMENT 'Preço do combo inteiro',
  ativo      BOOLEAN       NOT NULL DEFAULT TRUE,
  criado_em  DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT pk_combos PRIMARY KEY (id_combo),
  CONSTRAINT uq_combos_nome UNIQUE (nome),
  CONSTRAINT ck_combos_preco CHECK (preco > 0)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 17. COMBOS_PRODUTOS  (N:N  Combo <-> Produto) - o que vem no combo
-- ---------------------------------------------------------------------
CREATE TABLE combos_produtos (
  id_combo   INT UNSIGNED NOT NULL,
  id_produto INT UNSIGNED NOT NULL,
  quantidade INT          NOT NULL DEFAULT 1,
  CONSTRAINT pk_combos_produtos PRIMARY KEY (id_combo, id_produto),
  CONSTRAINT fk_cp_combo FOREIGN KEY (id_combo)
    REFERENCES combos (id_combo) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT fk_cp_produto FOREIGN KEY (id_produto)
    REFERENCES produtos (id_produto) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT ck_cp_quantidade CHECK (quantidade > 0)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 18. VENDAS_COMBOS  (N:N  Venda <-> Combo) - combos vendidos em cada venda
--   Os produtos do combo também entram em ITENS_VENDA (baixa no estoque),
--   com o desconto que leva o total ao preço do combo.
-- ---------------------------------------------------------------------
CREATE TABLE vendas_combos (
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
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 19-20. CONTROLE DE VERSÃO DO BANCO (usado pelo VersaoSistema do sistema)
--   Ao abrir, o sistema compara a versão gravada aqui com a das constantes
--   MAIOR.MENOR.CORRECAO e executa, em ordem, as versões que faltam.
-- ---------------------------------------------------------------------
CREATE TABLE versao_sistema (
  id            TINYINT UNSIGNED NOT NULL DEFAULT 1,
  maior         INT      NOT NULL,
  menor         INT      NOT NULL,
  correcao      INT      NOT NULL,
  atualizado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT pk_versao_sistema PRIMARY KEY (id),
  CONSTRAINT ck_versao_sistema_unica CHECK (id = 1)
) ENGINE=InnoDB COMMENT='Versão atual do banco (uma única linha)';

CREATE TABLE versao_sistema_historico (
  id_historico BIGINT UNSIGNED AUTO_INCREMENT,
  versao       VARCHAR(20)  NOT NULL,
  descricao    VARCHAR(255) NOT NULL,
  sucesso      BOOLEAN      NOT NULL,
  erro         TEXT         NULL,
  tempo_ms     INT          NOT NULL,
  executado_em DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT pk_versao_historico PRIMARY KEY (id_historico)
) ENGINE=InnoDB COMMENT='Log de cada versão executada';

-- Este script já entrega o banco na versão 1.1.1 (estrutura + views + admin + combos + senha PBKDF2)
INSERT INTO versao_sistema (id, maior, menor, correcao) VALUES (1, 1, 1, 1);
INSERT INTO versao_sistema_historico (versao, descricao, sucesso, tempo_ms) VALUES
('1.1.1', 'Banco criado pelo script banco/papelaria.sql', TRUE, 0);

-- =====================================================================
-- VIEWS de apoio às consultas do sistema
-- =====================================================================

-- Produtos com estoque igual ou abaixo do mínimo
CREATE VIEW vw_estoque_baixo AS
SELECT p.id_produto, p.nome AS produto, c.nome AS categoria,
       e.quantidade, e.estoque_minimo, e.localizacao
FROM produtos p
JOIN categorias c ON c.id_categoria = p.id_categoria
JOIN estoque e    ON e.id_produto   = p.id_produto
WHERE p.ativo = TRUE AND e.quantidade <= e.estoque_minimo;

-- Histórico de vendas com cliente e vendedor
CREATE VIEW vw_historico_vendas AS
SELECT v.id_venda, v.data_hora,
       COALESCE(cl.nome, 'Consumidor') AS cliente,
       u.nome AS vendedor,
       v.forma_pagamento, v.subtotal, v.desconto, v.valor_total, v.status,
       (SELECT SUM(iv.quantidade) FROM itens_venda iv WHERE iv.id_venda = v.id_venda) AS qtd_itens
FROM vendas v
LEFT JOIN clientes cl ON cl.id_cliente = v.id_cliente
JOIN usuarios u       ON u.id_usuario  = v.id_usuario;

-- Relatório de vendas por produto (somente vendas concluídas)
CREATE VIEW vw_vendas_por_produto AS
SELECT p.id_produto, p.nome AS produto, c.nome AS categoria,
       SUM(iv.quantidade) AS quantidade_vendida,
       SUM(iv.subtotal)   AS faturamento
FROM itens_venda iv
JOIN vendas v     ON v.id_venda     = iv.id_venda AND v.status = 'CONCLUIDA'
JOIN produtos p   ON p.id_produto   = iv.id_produto
JOIN categorias c ON c.id_categoria = p.id_categoria
GROUP BY p.id_produto, p.nome, c.nome;

-- =====================================================================
-- MASSA DE DADOS PARA DEMONSTRAÇÃO
-- Senhas de teste (SHA-256): admin/admin123, maria/maria123,
-- joao/joao123, carla/carla123
-- =====================================================================

INSERT INTO usuarios (nome, login, senha_hash, perfil) VALUES
('Administrador do Sistema', 'admin', SHA2('admin123',256), 'ADMIN'),
('Maria Oliveira',           'maria', SHA2('maria123',256), 'GERENTE'),
('João Santos',              'joao',  SHA2('joao123',256),  'VENDEDOR'),
('Carla Souza',              'carla', SHA2('carla123',256), 'ESTOQUISTA');

INSERT INTO categorias (nome, descricao) VALUES
('Material Escolar',   'Cadernos, lápis, borrachas, mochilas'),
('Escritório',         'Grampeadores, pastas, clipes, papel sulfite'),
('Informática',        'Pen drives, mouses, teclados, cabos'),
('Livros',             'Livros didáticos e paradidáticos'),
('Impressão',          'Impressoras, cartuchos e toners'),
('Escrita',            'Canetas, marcadores e lapiseiras');

INSERT INTO produtos (id_categoria, codigo_barras, nome, descricao, preco_custo, preco_venda) VALUES
(1, '7890000000011', 'Caderno Universitário 10 Matérias', '200 folhas, capa dura',      14.50, 29.90),
(1, '7890000000028', 'Caderno Brochura 96 fls',           'Capa flexível',                4.20,  8.90),
(1, '7890000000035', 'Lápis Preto HB (cx 12)',            'Caixa com 12 unidades',        6.00, 12.50),
(1, '7890000000042', 'Borracha Branca',                   'Borracha macia',               0.80,  2.00),
(1, '7890000000059', 'Mochila Escolar',                   'Mochila com 2 compartimentos',45.00, 89.90),
(2, '7890000000066', 'Papel Sulfite A4 (500 fls)',        'Resma 75g/m²',                18.00, 32.90),
(2, '7890000000073', 'Grampeador de Mesa',                'Para 20 folhas',              12.00, 24.90),
(2, '7890000000080', 'Clipes nº 2/0 (cx 100)',            'Clipes galvanizados',          2.10,  4.50),
(2, '7890000000097', 'Pasta Catálogo 50 envelopes',       'Pasta preta',                  9.50, 19.90),
(3, '7890000000103', 'Pen Drive 32GB',                    'USB 3.0',                     18.00, 39.90),
(3, '7890000000110', 'Mouse Óptico USB',                  '1200 DPI',                    15.00, 34.90),
(3, '7890000000127', 'Teclado USB ABNT2',                 'Teclado padrão',              28.00, 59.90),
(4, '7890000000134', 'Dicionário Escolar',                'Língua portuguesa',           22.00, 44.90),
(4, '7890000000141', 'Livro Matemática 6º ano',           'Edição atual',                55.00, 99.90),
(5, '7890000000158', 'Impressora Multifuncional',         'Jato de tinta, Wi-Fi',       420.00,699.00),
(5, '7890000000165', 'Cartucho Preto 664',                'Cartucho original',           35.00, 64.90),
(5, '7890000000172', 'Cartucho Colorido 664',             'Cartucho original',           38.00, 69.90),
(6, '7890000000189', 'Caneta Esferográfica Azul (cx 50)', 'Ponta média',                 25.00, 49.90),
(6, '7890000000196', 'Marca-Texto Amarelo',               'Ponta chanfrada',              1.80,  4.90),
(6, '7890000000202', 'Lapiseira 0.7mm',                   'Corpo plástico',               5.50, 12.90);

INSERT INTO estoque (id_produto, quantidade, estoque_minimo, localizacao) VALUES
(1, 40, 10, 'A1'), (2, 120, 30, 'A1'), (3, 35, 10, 'A2'), (4, 200, 50, 'A2'),
(5, 4, 5, 'B1'),   (6, 60, 20, 'C1'),  (7, 8, 5, 'C2'),   (8, 90, 20, 'C2'),
(9, 15, 5, 'C3'),  (10, 25, 10, 'D1'), (11, 3, 5, 'D1'),  (12, 12, 4, 'D2'),
(13, 10, 3, 'E1'), (14, 2, 5, 'E1'),   (15, 3, 2, 'F1'),  (16, 18, 6, 'F2'),
(17, 5, 6, 'F2'),  (18, 22, 8, 'G1'),  (19, 150, 40, 'G1'),(20, 45, 10, 'G2');

INSERT INTO clientes (nome, cpf, email, telefone, endereco, cidade, uf) VALUES
('Ana Paula Ferreira',  '12345678909', 'ana.ferreira@email.com', '(11) 98888-1001', 'Rua das Flores, 120',     'São Paulo', 'SP'),
('Bruno Almeida',       '23456789092', 'bruno.almeida@email.com','(11) 98888-1002', 'Av. Paulista, 1500',      'São Paulo', 'SP'),
('Camila Rodrigues',    '34567890175', 'camila.r@email.com',     '(11) 98888-1003', 'Rua Vergueiro, 300',      'São Paulo', 'SP'),
('Diego Martins',       '45678901249', 'diego.m@email.com',      '(11) 98888-1004', 'Rua Augusta, 45',         'São Paulo', 'SP'),
('Eduarda Lima',        '56789012303', 'eduarda.lima@email.com', '(11) 98888-1005', 'Rua Domingos de Morais, 9','São Paulo','SP'),
('Escola Saber Mais',   NULL,          'compras@sabermais.edu',  '(11) 3333-2000',  'Rua do Ensino, 77',       'Guarulhos', 'SP');

INSERT INTO fornecedores (razao_social, nome_fantasia, cnpj, email, telefone, cidade, uf) VALUES
('Distribuidora Escolar Brasil Ltda', 'DEB Escolar',   '11222333000181', 'vendas@debescolar.com.br', '(11) 4000-1000', 'São Paulo',  'SP'),
('Office Supply Comércio S.A.',       'Office Supply', '22333444000181', 'contato@officesupply.com', '(11) 4000-2000', 'Barueri',    'SP'),
('TecInfo Distribuição Ltda',         'TecInfo',       '33444555000181', 'comercial@tecinfo.com',    '(19) 4000-3000', 'Campinas',   'SP'),
('Editora Conhecimento Ltda',         'Ed. Conhecimento','44555666000181','pedidos@edconhecimento.com','(21) 4000-4000','Rio de Janeiro','RJ'),
('PrintMax Suprimentos Ltda',         'PrintMax',      '55666777000181', 'vendas@printmax.com',      '(41) 4000-5000', 'Curitiba',   'PR');

INSERT INTO fornecedores_produtos (id_fornecedor, id_produto, preco_compra, prazo_entrega_dias) VALUES
(1, 1, 14.50, 5), (1, 2, 4.20, 5), (1, 3, 6.00, 5), (1, 4, 0.80, 5), (1, 5, 45.00, 10),
(1, 18, 25.00, 5), (1, 19, 1.80, 5), (1, 20, 5.50, 5),
(2, 6, 18.00, 3), (2, 7, 12.00, 3), (2, 8, 2.10, 3), (2, 9, 9.50, 3), (2, 18, 24.50, 4), (2, 1, 15.00, 4),
(3, 10, 18.00, 7), (3, 11, 15.00, 7), (3, 12, 28.00, 7),
(4, 13, 22.00, 15), (4, 14, 55.00, 15),
(5, 15, 420.00, 10), (5, 16, 35.00, 5), (5, 17, 38.00, 5), (3, 16, 36.50, 8);

INSERT INTO promocoes (nome, descricao, percentual_desconto, data_inicio, data_fim, ativa) VALUES
('Volta às Aulas',      'Desconto em material escolar',       15.00, '2026-01-15', '2026-02-28', FALSE),
('Black Friday',        'Descontos em informática e impressão',20.00, '2026-11-20', '2026-11-30', FALSE),
('Natal na Papelaria',  'Descontos de fim de ano',             10.00, '2026-12-01', '2026-12-24', TRUE);

INSERT INTO promocoes_produtos (id_promocao, id_produto) VALUES
(1, 1), (1, 2), (1, 3), (1, 4), (1, 5),
(2, 10), (2, 11), (2, 12), (2, 15),
(3, 5), (3, 13), (3, 18), (3, 20);

INSERT INTO pedidos_compra (id_fornecedor, id_usuario, data_pedido, data_recebimento, status, valor_total, observacao) VALUES
(1, 4, '2026-11-03 09:00:00', '2026-11-08 14:00:00', 'RECEBIDO', 0, 'Reposição mensal escolar'),
(3, 4, '2026-11-10 10:30:00', '2026-11-17 11:00:00', 'RECEBIDO', 0, 'Reposição informática'),
(5, 2, '2026-11-25 16:00:00', NULL,                  'ABERTO',   0, 'Cartuchos para dezembro');

INSERT INTO itens_pedido_compra (id_pedido_compra, id_produto, quantidade, custo_unitario) VALUES
(1, 1, 30, 14.50), (1, 2, 100, 4.20), (1, 3, 20, 6.00), (1, 19, 100, 1.80),
(2, 10, 20, 18.00), (2, 11, 10, 15.00),
(3, 16, 20, 35.00), (3, 17, 20, 38.00);

UPDATE pedidos_compra pc
SET valor_total = (SELECT SUM(subtotal) FROM itens_pedido_compra i WHERE i.id_pedido_compra = pc.id_pedido_compra);

INSERT INTO vendas (id_cliente, id_usuario, data_hora, forma_pagamento, status) VALUES
(1, 3, '2026-11-18 10:15:00', 'PIX',      'CONCLUIDA'),
(2, 3, '2026-11-20 15:40:00', 'CREDITO',  'CONCLUIDA'),
(NULL, 3, '2026-11-22 11:05:00', 'DINHEIRO', 'CONCLUIDA'),
(6, 2, '2026-11-26 09:30:00', 'DEBITO',   'CONCLUIDA'),
(3, 3, '2026-11-28 17:20:00', 'PIX',      'CANCELADA'),
(4, 3, '2026-12-01 13:00:00', 'CREDITO',  'CONCLUIDA');

INSERT INTO itens_venda (id_venda, id_produto, quantidade, preco_unitario, desconto) VALUES
(1, 1, 2, 29.90, 0), (1, 18, 1, 49.90, 0), (1, 4, 3, 2.00, 0),
(2, 10, 1, 39.90, 7.98), (2, 11, 1, 34.90, 6.98),
(3, 6, 2, 32.90, 0), (3, 8, 1, 4.50, 0),
(4, 2, 30, 8.90, 0), (4, 3, 10, 12.50, 0), (4, 19, 20, 4.90, 0),
(5, 15, 1, 699.00, 0),
(6, 13, 1, 44.90, 4.49), (6, 20, 2, 12.90, 2.58);

UPDATE vendas v
SET subtotal    = (SELECT SUM(quantidade * preco_unitario) FROM itens_venda i WHERE i.id_venda = v.id_venda),
    desconto    = (SELECT SUM(desconto) FROM itens_venda i WHERE i.id_venda = v.id_venda),
    valor_total = (SELECT SUM(subtotal) FROM itens_venda i WHERE i.id_venda = v.id_venda);

INSERT INTO movimentacoes_estoque (id_produto, id_usuario, tipo, quantidade, motivo, id_venda, id_pedido_compra, data_hora) VALUES
(1, 4, 'ENTRADA', 30, 'COMPRA', NULL, 1, '2026-11-08 14:00:00'),
(2, 4, 'ENTRADA', 100,'COMPRA', NULL, 1, '2026-11-08 14:00:00'),
(3, 4, 'ENTRADA', 20, 'COMPRA', NULL, 1, '2026-11-08 14:00:00'),
(19,4, 'ENTRADA', 100,'COMPRA', NULL, 1, '2026-11-08 14:00:00'),
(10,4, 'ENTRADA', 20, 'COMPRA', NULL, 2, '2026-11-17 11:00:00'),
(11,4, 'ENTRADA', 10, 'COMPRA', NULL, 2, '2026-11-17 11:00:00'),
(1, 3, 'SAIDA', 2,  'VENDA', 1, NULL, '2026-11-18 10:15:00'),
(18,3, 'SAIDA', 1,  'VENDA', 1, NULL, '2026-11-18 10:15:00'),
(4, 3, 'SAIDA', 3,  'VENDA', 1, NULL, '2026-11-18 10:15:00'),
(10,3, 'SAIDA', 1,  'VENDA', 2, NULL, '2026-11-20 15:40:00'),
(11,3, 'SAIDA', 1,  'VENDA', 2, NULL, '2026-11-20 15:40:00'),
(6, 3, 'SAIDA', 2,  'VENDA', 3, NULL, '2026-11-22 11:05:00'),
(8, 3, 'SAIDA', 1,  'VENDA', 3, NULL, '2026-11-22 11:05:00'),
(2, 2, 'SAIDA', 30, 'VENDA', 4, NULL, '2026-11-26 09:30:00'),
(3, 2, 'SAIDA', 10, 'VENDA', 4, NULL, '2026-11-26 09:30:00'),
(19,2, 'SAIDA', 20, 'VENDA', 4, NULL, '2026-11-26 09:30:00'),
(13,3, 'SAIDA', 1,  'VENDA', 6, NULL, '2026-12-01 13:00:00'),
(20,3, 'SAIDA', 2,  'VENDA', 6, NULL, '2026-12-01 13:00:00'),
(9, 4, 'SAIDA', 1,  'PERDA', NULL, NULL, '2026-11-29 18:00:00');

INSERT INTO auditoria (id_usuario, tabela, operacao, id_registro, detalhes) VALUES
(1, 'usuarios', 'LOGIN', 1, 'Login do administrador'),
(3, 'vendas',   'INSERT', 6, 'Venda registrada no valor de R$ 63,63'),
(3, 'vendas',   'UPDATE', 5, 'Venda cancelada a pedido do cliente');

-- Combos e kits (preço do combo menor que a soma dos produtos)
INSERT INTO combos (nome, descricao, preco) VALUES
('Kit Volta às Aulas', '2 cadernos universitários, lápis, borracha e caneta', 99.90),
('Kit Escritório',     'Resma de sulfite, grampeador e clipes',               54.90),
('Combo Impressão',    'Cartucho preto + cartucho colorido 664',             124.90);

INSERT INTO combos_produtos (id_combo, id_produto, quantidade) VALUES
(1, 1, 2), (1, 3, 1), (1, 4, 1), (1, 18, 1),
(2, 6, 1), (2, 7, 1), (2, 8, 1),
(3, 16, 1), (3, 17, 1);
