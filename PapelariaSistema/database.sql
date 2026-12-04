CREATE DATABASE IF NOT EXISTS papelaria_db
  CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE papelaria_db;

CREATE TABLE IF NOT EXISTS usuarios (
  id_usuario INT AUTO_INCREMENT PRIMARY KEY,
  nome VARCHAR(100) NOT NULL,
  email VARCHAR(150) NOT NULL UNIQUE,
  senha VARCHAR(512) NOT NULL,
  perfil ENUM('ADMINISTRADOR','GERENTE','VENDEDOR') NOT NULL DEFAULT 'VENDEDOR',
  ativo BOOLEAN NOT NULL DEFAULT TRUE,
  data_cadastro DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS clientes (
  id_cliente INT AUTO_INCREMENT PRIMARY KEY,
  nome VARCHAR(120) NOT NULL,
  cpf VARCHAR(14) NULL UNIQUE,
  telefone VARCHAR(25) NULL,
  email VARCHAR(150) NULL,
  endereco VARCHAR(255) NULL,
  data_cadastro DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS categorias (
  id_categoria INT AUTO_INCREMENT PRIMARY KEY,
  nome VARCHAR(100) NOT NULL UNIQUE,
  descricao VARCHAR(255) NULL
);

CREATE TABLE IF NOT EXISTS fornecedores (
  id_fornecedor INT AUTO_INCREMENT PRIMARY KEY,
  nome VARCHAR(120) NOT NULL,
  cnpj VARCHAR(18) NULL UNIQUE,
  telefone VARCHAR(25) NULL,
  email VARCHAR(150) NULL,
  endereco VARCHAR(255) NULL,
  data_cadastro DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS produtos (
  id_produto INT AUTO_INCREMENT PRIMARY KEY,
  id_categoria INT NOT NULL,
  nome VARCHAR(120) NOT NULL,
  descricao VARCHAR(255) NULL,
  codigo_barras VARCHAR(50) NULL UNIQUE,
  preco_custo DECIMAL(10,2) NOT NULL DEFAULT 0.00,
  preco_venda DECIMAL(10,2) NOT NULL,
  ativo BOOLEAN NOT NULL DEFAULT TRUE,
  data_cadastro DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_produtos_categorias FOREIGN KEY (id_categoria) REFERENCES categorias(id_categoria),
  CONSTRAINT chk_produto_custo CHECK (preco_custo >= 0),
  CONSTRAINT chk_produto_venda CHECK (preco_venda >= 0)
);

CREATE TABLE IF NOT EXISTS fornecedor_produto (
  id_fornecedor INT NOT NULL,
  id_produto INT NOT NULL,
  preco_fornecido DECIMAL(10,2) NULL,
  PRIMARY KEY (id_fornecedor, id_produto),
  CONSTRAINT fk_fp_fornecedor FOREIGN KEY (id_fornecedor) REFERENCES fornecedores(id_fornecedor),
  CONSTRAINT fk_fp_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto),
  CONSTRAINT chk_fp_preco CHECK (preco_fornecido IS NULL OR preco_fornecido >= 0)
);

CREATE TABLE IF NOT EXISTS estoque (
  id_estoque INT AUTO_INCREMENT PRIMARY KEY,
  id_produto INT NOT NULL UNIQUE,
  quantidade_atual INT NOT NULL DEFAULT 0,
  estoque_minimo INT NOT NULL DEFAULT 5,
  ultima_atualizacao DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_estoque_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto),
  CONSTRAINT chk_estoque_quantidade CHECK (quantidade_atual >= 0),
  CONSTRAINT chk_estoque_minimo CHECK (estoque_minimo >= 0)
);

CREATE TABLE IF NOT EXISTS vendas (
  id_venda INT AUTO_INCREMENT PRIMARY KEY,
  id_cliente INT NULL,
  id_usuario INT NOT NULL,
  data_venda DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  valor_total DECIMAL(10,2) NOT NULL DEFAULT 0.00,
  status ENUM('ABERTA','FINALIZADA','CANCELADA') NOT NULL DEFAULT 'ABERTA',
  CONSTRAINT fk_venda_cliente FOREIGN KEY (id_cliente) REFERENCES clientes(id_cliente),
  CONSTRAINT fk_venda_usuario FOREIGN KEY (id_usuario) REFERENCES usuarios(id_usuario),
  CONSTRAINT chk_venda_total CHECK (valor_total >= 0),
  INDEX idx_vendas_data (data_venda)
);

CREATE TABLE IF NOT EXISTS itens_venda (
  id_item_venda INT AUTO_INCREMENT PRIMARY KEY,
  id_venda INT NOT NULL,
  id_produto INT NOT NULL,
  quantidade INT NOT NULL,
  preco_unitario DECIMAL(10,2) NOT NULL,
  subtotal DECIMAL(10,2) GENERATED ALWAYS AS (quantidade * preco_unitario) STORED,
  CONSTRAINT fk_iv_venda FOREIGN KEY (id_venda) REFERENCES vendas(id_venda),
  CONSTRAINT fk_iv_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto),
  CONSTRAINT chk_iv_quantidade CHECK (quantidade > 0),
  CONSTRAINT chk_iv_preco CHECK (preco_unitario >= 0)
);

CREATE TABLE IF NOT EXISTS pedidos_compra (
  id_pedido_compra INT AUTO_INCREMENT PRIMARY KEY,
  id_fornecedor INT NOT NULL,
  id_usuario INT NOT NULL,
  data_pedido DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  valor_total DECIMAL(10,2) NOT NULL DEFAULT 0.00,
  status ENUM('ABERTO','RECEBIDO','CANCELADO') NOT NULL DEFAULT 'ABERTO',
  CONSTRAINT fk_pc_fornecedor FOREIGN KEY (id_fornecedor) REFERENCES fornecedores(id_fornecedor),
  CONSTRAINT fk_pc_usuario FOREIGN KEY (id_usuario) REFERENCES usuarios(id_usuario),
  CONSTRAINT chk_pc_total CHECK (valor_total >= 0),
  INDEX idx_pedidos_data (data_pedido)
);

CREATE TABLE IF NOT EXISTS itens_pedido_compra (
  id_item_pedido INT AUTO_INCREMENT PRIMARY KEY,
  id_pedido_compra INT NOT NULL,
  id_produto INT NOT NULL,
  quantidade INT NOT NULL,
  preco_unitario DECIMAL(10,2) NOT NULL,
  subtotal DECIMAL(10,2) GENERATED ALWAYS AS (quantidade * preco_unitario) STORED,
  CONSTRAINT fk_ipc_pedido FOREIGN KEY (id_pedido_compra) REFERENCES pedidos_compra(id_pedido_compra),
  CONSTRAINT fk_ipc_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto),
  CONSTRAINT chk_ipc_quantidade CHECK (quantidade > 0),
  CONSTRAINT chk_ipc_preco CHECK (preco_unitario >= 0)
);

CREATE TABLE IF NOT EXISTS promocoes (
  id_promocao INT AUTO_INCREMENT PRIMARY KEY,
  nome VARCHAR(100) NOT NULL,
  descricao VARCHAR(255) NULL,
  percentual_desconto DECIMAL(5,2) NOT NULL,
  data_inicio DATE NOT NULL,
  data_fim DATE NOT NULL,
  ativa BOOLEAN NOT NULL DEFAULT TRUE,
  CONSTRAINT chk_promocao_percentual CHECK (percentual_desconto > 0 AND percentual_desconto <= 100),
  CONSTRAINT chk_promocao_datas CHECK (data_fim >= data_inicio)
);

CREATE TABLE IF NOT EXISTS promocao_produto (
  id_promocao INT NOT NULL,
  id_produto INT NOT NULL,
  PRIMARY KEY (id_promocao, id_produto),
  CONSTRAINT fk_pp_promocao FOREIGN KEY (id_promocao) REFERENCES promocoes(id_promocao),
  CONSTRAINT fk_pp_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto)
);

CREATE TABLE IF NOT EXISTS movimentacoes_estoque (
  id_movimentacao INT AUTO_INCREMENT PRIMARY KEY,
  id_produto INT NOT NULL,
  id_usuario INT NULL,
  tipo ENUM('ENTRADA','SAIDA') NOT NULL,
  quantidade INT NOT NULL,
  motivo VARCHAR(255) NULL,
  data_movimentacao DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_me_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto),
  CONSTRAINT fk_me_usuario FOREIGN KEY (id_usuario) REFERENCES usuarios(id_usuario),
  CONSTRAINT chk_me_quantidade CHECK (quantidade > 0),
  INDEX idx_movimentacao_data (data_movimentacao)
);

DROP TRIGGER IF EXISTS verificar_estoque_saida;
DROP TRIGGER IF EXISTS atualizar_estoque_movimentacao;
DROP TRIGGER IF EXISTS registrar_saida_venda;
DELIMITER //

CREATE TRIGGER verificar_estoque_saida
BEFORE INSERT ON movimentacoes_estoque
FOR EACH ROW
BEGIN
  DECLARE saldo_atual INT DEFAULT 0;
  DECLARE CONTINUE HANDLER FOR NOT FOUND SET saldo_atual = 0;
  IF NEW.tipo = 'SAIDA' THEN
    SELECT quantidade_atual INTO saldo_atual
      FROM estoque WHERE id_produto = NEW.id_produto FOR UPDATE;
    IF NEW.quantidade > saldo_atual THEN
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Estoque insuficiente para realizar esta saída.';
    END IF;
  END IF;
END//

CREATE TRIGGER atualizar_estoque_movimentacao
AFTER INSERT ON movimentacoes_estoque
FOR EACH ROW
BEGIN
  INSERT INTO estoque (id_produto, quantidade_atual, estoque_minimo)
  VALUES (NEW.id_produto, IF(NEW.tipo = 'ENTRADA', NEW.quantidade, -NEW.quantidade), 5)
  ON DUPLICATE KEY UPDATE quantidade_atual = quantidade_atual +
    IF(NEW.tipo = 'ENTRADA', NEW.quantidade, -NEW.quantidade);
END//

CREATE TRIGGER registrar_saida_venda
AFTER INSERT ON itens_venda
FOR EACH ROW
BEGIN
  DECLARE usuario_responsavel INT;
  SELECT id_usuario INTO usuario_responsavel FROM vendas WHERE id_venda = NEW.id_venda;
  INSERT INTO movimentacoes_estoque (id_produto, id_usuario, tipo, quantidade, motivo)
  VALUES (NEW.id_produto, usuario_responsavel, 'SAIDA', NEW.quantidade,
    CONCAT('Venda número ', NEW.id_venda));
END//

DELIMITER ;

INSERT IGNORE INTO categorias (nome, descricao) VALUES
  ('Papelaria', 'Materiais escolares e de escritório'),
  ('Informática', 'Acessórios e suprimentos de informática'),
  ('Livros', 'Livros, cadernos e materiais de leitura');

INSERT IGNORE INTO fornecedores (nome, cnpj, telefone, email, endereco)
VALUES ('Distribuidora Escolar Demonstração', 'DEMO-FORN-001', '(11) 4000-0000', 'contato@demo.local', 'Endereço demonstrativo');

INSERT IGNORE INTO clientes (nome, cpf, telefone, email, endereco)
VALUES ('Cliente Demonstração', 'DEMO-CLI-001', '(11) 90000-0000', 'cliente@demo.local', 'Endereço demonstrativo');

INSERT IGNORE INTO produtos (id_categoria, nome, descricao, codigo_barras, preco_custo, preco_venda)
SELECT c.id_categoria, 'Caneta azul - demonstração', 'Produto demonstrativo para venda e estoque', 'DEMO-CANETA-AZUL', 1.50, 3.00
FROM categorias c
WHERE c.nome = 'Papelaria';

INSERT IGNORE INTO produtos (id_categoria, nome, descricao, codigo_barras, preco_custo, preco_venda)
SELECT c.id_categoria, 'Caderno universitário - demonstração', 'Produto demonstrativo para compras', 'DEMO-CADERNO-UNIV', 8.00, 14.90
FROM categorias c
WHERE c.nome = 'Papelaria';

INSERT IGNORE INTO fornecedor_produto (id_fornecedor, id_produto, preco_fornecido)
SELECT f.id_fornecedor, p.id_produto, p.preco_custo
FROM fornecedores f JOIN produtos p ON p.codigo_barras IN ('DEMO-CANETA-AZUL', 'DEMO-CADERNO-UNIV')
WHERE f.cnpj = 'DEMO-FORN-001';

INSERT IGNORE INTO estoque (id_produto, quantidade_atual, estoque_minimo)
SELECT id_produto, 40, 5 FROM produtos WHERE codigo_barras = 'DEMO-CANETA-AZUL';
INSERT IGNORE INTO estoque (id_produto, quantidade_atual, estoque_minimo)
SELECT id_produto, 20, 5 FROM produtos WHERE codigo_barras = 'DEMO-CADERNO-UNIV';
