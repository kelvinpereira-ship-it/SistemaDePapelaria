# Integração dos arquivos recebidos

## Situação encontrada

- O arquivo SQL principal define o esquema `papelaria_db` e as entidades centrais da atividade.
- O ZIP `PapelariaEstoqueCompras` continha um protótipo Windows Forms em outro esquema (`papelaria`), um script SQL próprio e uma demonstração web separada.
- O ZIP `ProjetoPapelaria` continha classes de estoque e compras em .NET Framework, mas não uma interface completa; algumas consultas esperavam nomes de tabelas e colunas diferentes dos definidos no SQL principal.

## Consolidação realizada

- A aplicação final usa C# Windows Forms e um único esquema MySQL, `papelaria_db`.
- Os cadastros, vendas, compras, estoque e relacionamentos usam os nomes de tabela do SQL principal.
- As operações de venda e recebimento de compra foram integradas em transações. O estoque é atualizado a partir de `movimentacoes_estoque` por gatilhos.
- Foram incluídos login com senha armazenada por PBKDF2, dados demonstrativos, filtros, consultas e documentação MER/modelo físico.

## Itens para a entrega do grupo

Foram informados quatro integrantes, já listados no README. O planejamento menciona cinco; se o grupo tiver cinco pessoas, falta o nome do quinto integrante. Os arquivos não incluem capturas da aplicação em execução. A pasta `screenshots` tem instrução para adicionar capturas reais depois de configurar o MySQL e iniciar o sistema.
