# Modelo físico do banco de dados

Banco: `papelaria_db`, MySQL com `utf8mb4`. Os tipos abaixo correspondem a `database.sql`. Campos marcados `PK` são chaves primárias; `FK` são chaves estrangeiras; `UK` são únicos.

| Tabela | Campos e tipos |
|---|---|
| `usuarios` | `id_usuario INT PK AUTO_INCREMENT`; `nome VARCHAR(100) NOT NULL`; `email VARCHAR(150) NOT NULL UK`; `senha VARCHAR(512) NOT NULL`; `perfil ENUM('ADMINISTRADOR','GERENTE','VENDEDOR')`; `ativo BOOLEAN`; `data_cadastro DATETIME` |
| `clientes` | `id_cliente INT PK AUTO_INCREMENT`; `nome VARCHAR(120) NOT NULL`; `cpf VARCHAR(14) UK NULL`; `telefone VARCHAR(25)`; `email VARCHAR(150)`; `endereco VARCHAR(255)`; `data_cadastro DATETIME` |
| `categorias` | `id_categoria INT PK AUTO_INCREMENT`; `nome VARCHAR(100) NOT NULL UK`; `descricao VARCHAR(255)` |
| `fornecedores` | `id_fornecedor INT PK AUTO_INCREMENT`; `nome VARCHAR(120) NOT NULL`; `cnpj VARCHAR(18) UK NULL`; `telefone VARCHAR(25)`; `email VARCHAR(150)`; `endereco VARCHAR(255)`; `data_cadastro DATETIME` |
| `produtos` | `id_produto INT PK AUTO_INCREMENT`; `id_categoria INT FK`; `nome VARCHAR(120) NOT NULL`; `descricao VARCHAR(255)`; `codigo_barras VARCHAR(50) UK NULL`; `preco_custo DECIMAL(10,2)`; `preco_venda DECIMAL(10,2)`; `ativo BOOLEAN`; `data_cadastro DATETIME` |
| `fornecedor_produto` | `id_fornecedor INT PK/FK`; `id_produto INT PK/FK`; `preco_fornecido DECIMAL(10,2)` |
| `estoque` | `id_estoque INT PK AUTO_INCREMENT`; `id_produto INT FK/UK`; `quantidade_atual INT`; `estoque_minimo INT`; `ultima_atualizacao DATETIME` |
| `vendas` | `id_venda INT PK AUTO_INCREMENT`; `id_cliente INT FK NULL`; `id_usuario INT FK`; `data_venda DATETIME`; `valor_total DECIMAL(10,2)`; `status ENUM('ABERTA','FINALIZADA','CANCELADA')` |
| `itens_venda` | `id_item_venda INT PK AUTO_INCREMENT`; `id_venda INT FK`; `id_produto INT FK`; `quantidade INT`; `preco_unitario DECIMAL(10,2)`; `subtotal DECIMAL(10,2) GENERATED` |
| `pedidos_compra` | `id_pedido_compra INT PK AUTO_INCREMENT`; `id_fornecedor INT FK`; `id_usuario INT FK`; `data_pedido DATETIME`; `valor_total DECIMAL(10,2)`; `status ENUM('ABERTO','RECEBIDO','CANCELADO')` |
| `itens_pedido_compra` | `id_item_pedido INT PK AUTO_INCREMENT`; `id_pedido_compra INT FK`; `id_produto INT FK`; `quantidade INT`; `preco_unitario DECIMAL(10,2)`; `subtotal DECIMAL(10,2) GENERATED` |
| `promocoes` | `id_promocao INT PK AUTO_INCREMENT`; `nome VARCHAR(100) NOT NULL`; `descricao VARCHAR(255)`; `percentual_desconto DECIMAL(5,2)`; `data_inicio DATE`; `data_fim DATE`; `ativa BOOLEAN` |
| `promocao_produto` | `id_promocao INT PK/FK`; `id_produto INT PK/FK` |
| `movimentacoes_estoque` | `id_movimentacao INT PK AUTO_INCREMENT`; `id_produto INT FK`; `id_usuario INT FK NULL`; `tipo ENUM('ENTRADA','SAIDA')`; `quantidade INT`; `motivo VARCHAR(255)`; `data_movimentacao DATETIME` |

## Relacionamentos

- `categorias` 1:N `produtos`; `produtos` 1:1 `estoque`.
- `clientes` 1:N `vendas`; `usuarios` 1:N `vendas` e `pedidos_compra`.
- `vendas` 1:N `itens_venda`; `produtos` 1:N `itens_venda`. Em conjunto, venda-produto é N:N.
- `fornecedores` 1:N `pedidos_compra`; `pedidos_compra` 1:N `itens_pedido_compra`; `produtos` 1:N `itens_pedido_compra`. Pedido-produto é N:N.
- `fornecedores` N:N `produtos` por `fornecedor_produto`.
- `promocoes` N:N `produtos` por `promocao_produto`.
- `produtos` 1:N `movimentacoes_estoque`; `usuarios` 1:N `movimentacoes_estoque`.

As restrições CHECK impedem quantidades, preços e descontos fora das regras do domínio. Gatilhos mantêm o saldo de estoque a partir das movimentações e bloqueiam saídas sem saldo. A aplicação soma os itens de cada documento na transação de gravação.
