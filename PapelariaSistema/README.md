# Sistema Gerenciador de Papelaria

Aplicação desktop em C# Windows Forms com MySQL para administrar cadastros, estoque, compras, vendas e consultas de uma papelaria.

## Funcionalidades

- Primeiro acesso com criação de administrador e autenticação por senha armazenada com PBKDF2.
- Cadastro, consulta, edição e exclusão ou desativação de clientes, categorias, fornecedores, produtos, usuários e promoções.
- Controle de saldo, estoque mínimo e histórico de movimentações de entrada e saída.
- Pedidos de compra com itens e recebimento integrado ao estoque.
- Vendas com itens, cálculo de total, baixa de estoque e histórico com totalização por período.
- Aplicação automática do maior desconto vigente vinculado ao produto no momento da venda.
- Vínculos entre fornecedores e produtos e entre promoções e produtos.
- Consultas parametrizadas e transações para registrar vendas e receber compras.

## Tecnologias

- C# e Windows Forms, .NET 10.
- MySQL 8.0.16 ou superior.
- MySqlConnector 2.6.2.

## Integrantes

| Integrante | Matrícula |
|---|---:|
| Gustavo Soares Correia | 425106332 |
| Fabricio de Jesus Nazare | 924106733 |
| Kelvin Demétrio dos Santos Pereira | 923109986 |
| Fernando Augusto Domingues Portella | 324103144 |

O planejamento menciona cinco integrantes; o quinto nome não foi informado.

## Estrutura

```text
PapelariaSistema/
  Models/               modelos de dados e definições dos cadastros
  DAO/                  autenticação e consultas/operações MySQL
  Data/                 conexão e hash de senha
  UI/                   formulários de login, cadastros e operações
  database.sql          banco, relacionamentos e gatilhos de estoque/totais
  docs/                 MER e modelo físico
  screenshots/          capturas da aplicação executada
```

## Preparar o banco

1. Instale e inicie o MySQL.
2. Abra `database.sql` no MySQL Workbench e execute o script completo. No terminal Windows, também é possível executar:

```powershell
cmd /c "mysql -u root -p < database.sql"
```

O script cria o banco `papelaria_db`, suas 14 tabelas, chaves e gatilhos. Ele inclui dados demonstrativos idempotentes para fornecedores, clientes, produtos e saldo inicial de estoque. Há quatro relacionamentos muitos-para-muitos representados por tabelas de itens ou associação.

## Configurar e executar

Instale o .NET 10 SDK. Na pasta deste projeto, configure a conexão do MySQL e execute:

```powershell
$env:PAPELARIA_MYSQL = "Server=localhost;Port=3306;Database=papelaria_db;User ID=root;Password=SUA_SENHA;"
dotnet restore
dotnet run
```

Se `PAPELARIA_MYSQL` não estiver definida, a aplicação tenta `localhost`, porta `3306`, banco `papelaria_db`, usuário `root` e senha vazia. No primeiro acesso, a tela pede a criação da conta administradora. Depois, os produtos precisam ser associados a uma categoria antes do cadastro.

## Regras de estoque

O histórico `movimentacoes_estoque` é a origem das atualizações de saldo após a instalação. Os saldos dos dois produtos de demonstração são apenas o saldo inicial carregado pelo script. Os gatilhos do banco atualizam `estoque` quando uma movimentação é gravada, impedem saídas acima do saldo e registram a baixa gerada por cada item de venda. A aplicação calcula o total dos itens e o recebimento da compra dentro da mesma transação.

## Modelo de dados

O [PDF de modelagem](docs/Modelo_MER_e_Fisico.pdf) apresenta o diagrama entidade-relacionamento e as tabelas com suas chaves. A versão textual está em [docs/Modelo_Fisico.md](docs/Modelo_Fisico.md), e o diagrama fonte está em [docs/DER.mmd](docs/DER.mmd).

## Capturas de tela

Adicionar nesta pasta capturas reais da aplicação após conectar a um banco configurado e executá-la. Não havia capturas nos arquivos enviados.

## Entregas do grupo

O projeto, script SQL, README e modelos estão organizados nesta pasta. Para concluir a entrega acadêmica, informar o quinto integrante (caso o grupo tenha cinco pessoas), gerar capturas da execução no ambiente do grupo e publicar o repositório no GitHub conforme as regras da atividade.

O resumo das incompatibilidades entre os arquivos recebidos e das decisões de consolidação está em [docs/INTEGRACAO.md](docs/INTEGRACAO.md).
