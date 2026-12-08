# Sistema Gerenciador de Papelaria

[![CI](https://github.com/LucasOlimpio2314/papelaria-gerenciador/actions/workflows/ci.yml/badge.svg)](https://github.com/LucasOlimpio2314/papelaria-gerenciador/actions/workflows/ci.yml)

Sistema desktop para o dia a dia de uma papelaria: vendas no balcão, controle de estoque, cadastros e relatórios.
Desenvolvido em **C# Windows Forms (.NET 8)** com banco **MySQL 8** como Atividade Final da disciplina
**Programação Visual — UNINOVE**.

## Objetivo

Permitir que uma papelaria (materiais escolares e de escritório, informática, livros, impressoras e cartuchos)
gerencie todas as operações do dia a dia em um único lugar:

- controle de estoque;
- vendas;
- clientes;
- fornecedores;
- usuários.

A interface foi pensada para que qualquer funcionário consiga usar sem treinamento.

O projeto aplica os conteúdos da disciplina:

- modelagem de banco (MER e modelo físico);
- MySQL;
- C# Windows Forms;
- orientação a objetos e camada DAO;
- CRUDs e relacionamentos N:N;
- controle de estoque e vendas;
- documentação técnica e GitHub.

## Integrantes

| Nome | RA |
|------|----|
| Lucas Barreto Olimpio | 924100328 |

**Professor:** Arthur Ferreira · **Curso:** Bacharelado em Ciência da Computação · **Unidade:** Campus Memorial

## Funcionalidades

- **Login** com senha protegida por hash PBKDF2-SHA256 com salt e perfis de acesso: Administrador, Gerente, Vendedor e Estoquista.
- **Início (dashboard)**: vendas do dia e do mês, gráfico das vendas dos últimos 30 dias, produtos que precisam de reposição, últimas vendas e atalhos para as tarefas mais comuns.
- **Nova venda**:
  - busca por nome ou código de barras, ignorando acentos;
  - `3*caneta` lança 3 unidades de uma vez;
  - promoções aplicadas automaticamente;
  - combos e kits vendidos pelo preço especial (os produtos do combo saem do estoque normalmente);
  - total e troco calculados na hora;
  - baixa automática do estoque em transação.
- **Histórico de vendas** com filtros por período, situação e pesquisa. O cancelamento exige um motivo e devolve os produtos ao estoque.
- **Relatório de vendas**:
  - indicadores do período;
  - detalhamento por produto, vendedor, forma de pagamento e dia, com gráfico ao lado da tabela;
  - exportação para PDF e Excel (.xlsx).
- **Exportação para PDF e Excel** também no Histórico de vendas e na Consulta de estoque. O PDF leva os indicadores, o gráfico e a tabela; a planilha guarda números e datas como valores de verdade (dá para somar e filtrar).
- **Estoque**:
  - consulta com destaque para o que precisa repor;
  - entrada e saída manual (chegada de mercadoria, perdas, ajustes), com prévia do saldo;
  - histórico de movimentações.
- **Cadastros (CRUD)** de clientes, produtos, categorias, fornecedores (com os produtos que cada um fornece), combos e kits (com os produtos de cada combo e a economia para o cliente) e usuários.
- **Auditoria** de cada operação (quem fez, o quê e quando).
- **Versionamento automático do banco**: ao abrir, o sistema cria ou atualiza o banco sozinho até a versão atual.

### Pensado para não precisar de treinamento

- Todas as telas de cadastro funcionam igual: lista à esquerda, formulário à direita, Salvar e Cancelar sempre no mesmo lugar.
- Cada tela explica no topo o que fazer. Os avisos de erro levam o cursor direto ao campo com problema.
- Atalhos de teclado:

  | Tecla | Ação |
  |-------|------|
  | `F2` | Nova venda (de qualquer tela) |
  | `F10` | Finalizar venda |
  | `Enter` | Próximo campo |
  | `Ctrl+S` | Salvar |
  | `Ctrl+N` | Novo |
  | `Ctrl+F` | Pesquisar |
  | `Esc` | Cancelar |

## Telas do sistema

Capturas feitas com os dados de demonstração de `banco/papelaria.sql`.

### Login
![Tela de login](docs/telas/01-login.png)

### Início (dashboard)
![Início com indicadores, gráfico das vendas dos últimos 30 dias, estoque baixo e últimas vendas](docs/telas/02-inicio.png)

### Nova venda
![Nova venda com um combo e produtos no carrinho, combos na busca e total](docs/telas/03-nova-venda.png)

### Histórico de vendas
![Histórico de vendas com filtros, exportação e itens da venda selecionada](docs/telas/04-historico.png)

### Relatório de vendas
![Relatório de vendas com indicadores, tabela por produto, gráfico e exportação para PDF e Excel](docs/telas/05-relatorio.png)

### Consulta de estoque
![Consulta de estoque com destaque para o que precisa repor e exportação](docs/telas/06-estoque.png)

### Entrada e saída de estoque
![Movimentações de estoque e registro com prévia do saldo](docs/telas/07-entrada-saida.png)

### Cadastro de produtos
![Lista e formulário de produtos](docs/telas/08-produtos.png)

### Cadastro de clientes
![Lista e formulário de clientes](docs/telas/09-clientes.png)

### Combos e kits
![Lista de combos com a economia e formulário com os produtos do combo](docs/telas/10-combos.png)

## Tecnologias

- C# / .NET 8 — Windows Forms
- MySQL 8.4 (pacote `MySql.Data`)
- [QuestPDF](https://www.questpdf.com/) (licença Community) para gerar PDF e [ClosedXML](https://github.com/ClosedXML/ClosedXML) para gerar planilhas do Excel
- Gráficos desenhados com GDI+ (`System.Drawing`), sem biblioteca externa
- Arquitetura em camadas: **Models**, **DAO** (acesso a dados) e **Formularios** (telas), mais **Dados** (conexão, sessão, validação), **Exportacao** (PDF e Excel) e **Versionamento**

## Estrutura do repositório

```
papelaria-gerenciador.sln
banco/
  papelaria.sql            script completo: 20 tabelas, views e dados de demonstração
  configurar-mysql.ps1     configura o MySQL 8.4 como serviço do Windows
docs/
  Modelagem_Papelaria.pdf  MER + modelo físico (entrega)
  gerar_pdf.py             gera o PDF da modelagem
  telas/                   capturas de tela usadas neste README
papelaria-gerenciador/
  Models/  DAO/  Dados/  Formularios/  Exportacao/  Versionamento/
  conexao.exemplo.ini      modelo do arquivo de conexão
```

## Banco de dados

O banco tem 20 tabelas:

- **Cadastros**: usuários, clientes, categorias, fornecedores e produtos.
- **Estoque**: estoque, movimentações de estoque, pedidos de compra e itens dos pedidos.
- **Vendas**: vendas, itens da venda, promoções, produtos em promoção, combos, produtos de cada combo e combos vendidos.
- **Controle**: fornecedores × produtos, auditoria e controle de versão.

Os relacionamentos **N:N** são resolvidos por tabelas associativas:

| Relacionamento | Tabela associativa |
|---|---|
| Vendas × Produtos | `itens_venda` |
| Fornecedores × Produtos | `fornecedores_produtos` |
| Promoções × Produtos | `promocoes_produtos` |
| Pedidos de compra × Produtos | `itens_pedido_compra` |
| Combos × Produtos | `combos_produtos` |
| Vendas × Combos | `vendas_combos` |

O MER e o modelo físico estão em [`docs/Modelagem_Papelaria.pdf`](docs/Modelagem_Papelaria.pdf).

## Como executar

### 1. Pré-requisitos

- Windows 10 ou 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download) ou Visual Studio 2022 com a carga "Desenvolvimento para desktop com .NET"
- [MySQL Server 8](https://dev.mysql.com/downloads/mysql/) rodando em `localhost:3306`

### 2. Configurar a conexão

Copie `papelaria-gerenciador/conexao.exemplo.ini` para `papelaria-gerenciador/conexao.ini` e coloque a senha do seu MySQL:

```ini
[MySQL]
Servidor=localhost
Porta=3306
Banco=papelaria
Usuario=root
Senha=SUA_SENHA
```

> O `conexao.ini` está no `.gitignore` e não é enviado ao GitHub.

### 3. Criar o banco

Há duas opções:

- **Automática (banco vazio)**: abra o sistema. Ele cria o banco, as tabelas, as views e o usuário administrador sozinho.
- **Com dados de demonstração**: rode o script completo antes de abrir o sistema.

  ```powershell
  mysql -u root -p < banco/papelaria.sql
  ```

  > O script apaga e recria o banco `papelaria`.

### 4. Rodar

```powershell
dotnet run --project papelaria-gerenciador
```

Ou abra `papelaria-gerenciador.sln` no Visual Studio e pressione `F5`.

### 5. Testes

```powershell
dotnet test
```

### Usuários para teste

| Login | Senha | Perfil | Disponível em |
|-------|-------|--------|---------------|
| `admin` | `admin123` | Administrador | sempre |
| `maria` | `maria123` | Gerente | só com o script de demonstração |
| `joao` | `joao123` | Vendedor | só com o script de demonstração |
| `carla` | `carla123` | Estoquista | só com o script de demonstração |

Troque a senha do `admin` depois do primeiro acesso, em **Cadastros → Usuários**.

## Versionamento do banco

A classe [`VersaoSistema`](papelaria-gerenciador/Versionamento/VersaoSistema.cs) guarda a versão do sistema em três constantes:

| Constante | Quando muda | Exemplo |
|-----------|-------------|---------|
| `MAIOR` | mudança grande, que quebra compatibilidade | 1.x.x → 2.0.0 |
| `MENOR` | funcionalidade nova | 1.0.x → 1.1.0 |
| `CORRECAO` | ajuste ou correção | 1.0.0 → 1.0.1 |

Cada versão tem um método próprio, por exemplo `Versao_1_0_2()`. O banco guarda a última versão aplicada na tabela
`versao_sistema`. Ao abrir, o sistema executa em ordem, cada uma em transação, as versões que faltam. Cada execução
fica registrada em `versao_sistema_historico`. A versão atual aparece na tela de login.

Para criar uma versão nova:

1. Escreva o método `Versao_X_Y_Z()` com a mudança no banco.
2. Registre o método na lista de versões.
3. Suba as constantes `MAIOR`, `MENOR` e `CORRECAO`.

## Requisitos técnicos atendidos

- **Banco de dados**: 20 tabelas, 6 relacionamentos N:N, chaves estrangeiras, restrições `CHECK`, índices e views.
- **Segurança**: SQL sempre parametrizado (`@parametros`), sem concatenar valores digitados; senhas com PBKDF2-SHA256 (600 mil iterações, salt aleatório) e comparação em tempo constante. Hashes SHA-256 antigos são convertidos sozinhos no próximo login.
- **Testes automatizados**: xUnit em `papelaria-gerenciador.Tests` (hash de senha, CPF, CNPJ), rodando a cada push no GitHub Actions.
- **Transações**: venda, cancelamento e movimentação de estoque são gravados por completo ou desfeitos por completo.
- **Erros e validações**: tratamento de exceções com mensagens amigáveis; validação de CPF, CNPJ, e-mail e campos obrigatórios.
- **Consultas e relatórios**: buscas com filtros, consulta de estoque baixo, histórico de vendas, relatório com gráficos e dashboard.
- **Diferenciais**: dashboard com indicadores, gráficos de vendas, permissões por perfil, exportação para PDF e Excel, tema visual próprio, promoções, combos e kits e auditoria.
- **Dados de teste**: massa de dados de demonstração em `banco/papelaria.sql`.
