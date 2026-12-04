using System.Data;
using MySqlConnector;
using PapelariaSistema.Data;
using PapelariaSistema.Models;

namespace PapelariaSistema.DAO;

internal sealed class StoreRepository
{
    public DataTable Query(string sql, params MySqlParameter[] parameters)
    {
        using var connection = Database.CreateConnection();
        connection.Open();
        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        using var adapter = new MySqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public List<OptionItem> GetOptions(string sql)
    {
        var table = Query(sql);
        return table.Rows.Cast<DataRow>()
            .Select(row => new OptionItem(Convert.ToInt32(row["id"]), Convert.ToString(row["nome"]) ?? ""))
            .ToList();
    }

    public List<ProductOption> GetProducts()
    {
        const string sql = @"SELECT p.id_produto, p.nome,
            ROUND(p.preco_venda * (1 - COALESCE(promo.percentual_desconto, 0) / 100), 2) AS preco_venda,
            COALESCE(e.quantidade_atual, 0) AS quantidade_atual,
            COALESCE(promo.percentual_desconto, 0) AS percentual_desconto
            FROM produtos p LEFT JOIN estoque e ON e.id_produto = p.id_produto
            LEFT JOIN (
              SELECT pp.id_produto, MAX(pr.percentual_desconto) AS percentual_desconto
              FROM promocao_produto pp JOIN promocoes pr ON pr.id_promocao = pp.id_promocao
              WHERE pr.ativa = TRUE AND CURRENT_DATE BETWEEN pr.data_inicio AND pr.data_fim
              GROUP BY pp.id_produto
            ) promo ON promo.id_produto = p.id_produto
            WHERE p.ativo = TRUE ORDER BY p.nome;";
        var table = Query(sql);
        return table.Rows.Cast<DataRow>().Select(row => new ProductOption(
            Convert.ToInt32(row["id_produto"]), Convert.ToString(row["nome"]) ?? "",
            Convert.ToDecimal(row["preco_venda"]), Convert.ToInt32(row["quantidade_atual"]),
            Convert.ToDecimal(row["percentual_desconto"]))).ToList();
    }

    public void SaveEntity(EntityDefinition definition, int? id, IDictionary<string, object?> values)
    {
        var prepared = new Dictionary<string, object?>();
        foreach (var field in definition.Fields)
        {
            if (!values.TryGetValue(field.Column, out var value)) continue;
            if (field.Kind == FieldKind.Password)
            {
                var password = Convert.ToString(value) ?? "";
                if (password.Length == 0 && id.HasValue) continue;
                if (password.Length == 0) throw new InvalidOperationException("Informe uma senha para o novo usuário.");
                prepared[field.Column] = PasswordHasher.Hash(password);
            }
            else
            {
                prepared[field.Column] = value ?? DBNull.Value;
            }
        }
        if (prepared.Count == 0) throw new InvalidOperationException("Não há dados para salvar.");

        using var connection = Database.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            if (id.HasValue)
            {
                var assignments = prepared.Keys.Select((key, index) => $"`{key}` = @v{index}");
                using var command = new MySqlCommand(
                    $"UPDATE `{definition.Table}` SET {string.Join(", ", assignments)} WHERE `{definition.IdColumn}` = @id;",
                    connection, transaction);
                AddValues(command, prepared);
                command.Parameters.AddWithValue("@id", id.Value);
                command.ExecuteNonQuery();
            }
            else
            {
                var columns = string.Join(", ", prepared.Keys.Select(key => $"`{key}`"));
                var parameters = string.Join(", ", prepared.Keys.Select((_, index) => $"@v{index}"));
                using var command = new MySqlCommand(
                    $"INSERT INTO `{definition.Table}` ({columns}) VALUES ({parameters});",
                    connection, transaction);
                AddValues(command, prepared);
                command.ExecuteNonQuery();
                if (definition.CreatesStock)
                {
                    using var stock = new MySqlCommand(
                        "INSERT INTO estoque (id_produto, quantidade_atual, estoque_minimo) VALUES (LAST_INSERT_ID(), 0, 5);",
                        connection, transaction);
                    stock.ExecuteNonQuery();
                }
            }
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void DeleteEntity(EntityDefinition definition, int id)
    {
        using var connection = Database.CreateConnection();
        connection.Open();
        var sql = definition.SoftDelete
            ? $"UPDATE `{definition.Table}` SET ativo = FALSE WHERE `{definition.IdColumn}` = @id;"
            : $"DELETE FROM `{definition.Table}` WHERE `{definition.IdColumn}` = @id;";
        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public DataTable GetStock(string search = "") => Query(@"
        SELECT p.id_produto, p.nome, COALESCE(e.quantidade_atual, 0) AS quantidade_atual,
               COALESCE(e.estoque_minimo, 5) AS estoque_minimo,
               CASE WHEN COALESCE(e.quantidade_atual, 0) <= COALESCE(e.estoque_minimo, 5)
                    THEN 'ESTOQUE BAIXO' ELSE 'NORMAL' END AS situacao
        FROM produtos p LEFT JOIN estoque e ON e.id_produto = p.id_produto
        WHERE p.ativo = TRUE AND (@busca = '' OR p.nome LIKE @like OR CAST(p.id_produto AS CHAR) LIKE @like)
        ORDER BY p.nome;",
        new MySqlParameter("@busca", search), new MySqlParameter("@like", $"%{search}%"));

    public void RegisterMovement(int productId, int userId, string type, int quantity, string reason)
    {
        if (quantity <= 0) throw new ArgumentException("A quantidade deve ser maior que zero.");
        if (type is not ("ENTRADA" or "SAIDA")) throw new ArgumentException("Tipo de movimentação inválido.");
        using var connection = Database.CreateConnection();
        connection.Open();
        using var command = new MySqlCommand(@"INSERT INTO movimentacoes_estoque
            (id_produto, id_usuario, tipo, quantidade, motivo) VALUES (@produto, @usuario, @tipo, @quantidade, @motivo);", connection);
        command.Parameters.AddWithValue("@produto", productId);
        command.Parameters.AddWithValue("@usuario", userId);
        command.Parameters.AddWithValue("@tipo", type);
        command.Parameters.AddWithValue("@quantidade", quantity);
        command.Parameters.AddWithValue("@motivo", reason.Trim());
        command.ExecuteNonQuery();
    }

    public DataTable GetMovements() => Query(@"SELECT m.id_movimentacao, p.nome AS produto, u.nome AS usuario,
        m.tipo, m.quantidade, m.motivo, m.data_movimentacao
        FROM movimentacoes_estoque m JOIN produtos p ON p.id_produto = m.id_produto
        LEFT JOIN usuarios u ON u.id_usuario = m.id_usuario
        ORDER BY m.data_movimentacao DESC LIMIT 250;");

    public void CreatePurchase(int supplierId, int userId, IReadOnlyCollection<PurchaseLine> items)
    {
        if (items.Count == 0) throw new InvalidOperationException("Inclua pelo menos um produto no pedido.");
        using var connection = Database.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            using var header = new MySqlCommand(@"INSERT INTO pedidos_compra (id_fornecedor, id_usuario, status)
                VALUES (@fornecedor, @usuario, 'ABERTO'); SELECT LAST_INSERT_ID();", connection, transaction);
            header.Parameters.AddWithValue("@fornecedor", supplierId);
            header.Parameters.AddWithValue("@usuario", userId);
            var orderId = Convert.ToInt32(header.ExecuteScalar());
            foreach (var item in items)
            {
                using var line = new MySqlCommand(@"INSERT INTO itens_pedido_compra
                    (id_pedido_compra, id_produto, quantidade, preco_unitario) VALUES (@pedido, @produto, @quantidade, @preco);", connection, transaction);
                line.Parameters.AddWithValue("@pedido", orderId);
                line.Parameters.AddWithValue("@produto", item.ProductId);
                line.Parameters.AddWithValue("@quantidade", item.Quantity);
                line.Parameters.AddWithValue("@preco", item.UnitPrice);
                line.ExecuteNonQuery();
            }
            using (var total = new MySqlCommand(@"UPDATE pedidos_compra
                SET valor_total = (SELECT COALESCE(SUM(subtotal), 0) FROM itens_pedido_compra WHERE id_pedido_compra = @id)
                WHERE id_pedido_compra = @id;", connection, transaction))
            {
                total.Parameters.AddWithValue("@id", orderId);
                total.ExecuteNonQuery();
            }
            transaction.Commit();
        }
        catch { transaction.Rollback(); throw; }
    }

    public void ReceivePurchase(int orderId, int userId)
    {
        using var connection = Database.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            using var statusCommand = new MySqlCommand("SELECT status FROM pedidos_compra WHERE id_pedido_compra = @id FOR UPDATE;", connection, transaction);
            statusCommand.Parameters.AddWithValue("@id", orderId);
            var status = Convert.ToString(statusCommand.ExecuteScalar());
            if (status is null) throw new InvalidOperationException("Pedido não encontrado.");
            if (status != "ABERTO") throw new InvalidOperationException("Somente pedidos abertos podem ser recebidos.");

            var products = new List<(int ProductId, int Quantity)>();
            using (var items = new MySqlCommand("SELECT id_produto, quantidade FROM itens_pedido_compra WHERE id_pedido_compra = @id;", connection, transaction))
            {
                items.Parameters.AddWithValue("@id", orderId);
                using var reader = items.ExecuteReader();
                while (reader.Read()) products.Add((reader.GetInt32(0), reader.GetInt32(1)));
            }
            if (products.Count == 0) throw new InvalidOperationException("O pedido está sem itens.");

            foreach (var item in products)
            {
                using var movement = new MySqlCommand(@"INSERT INTO movimentacoes_estoque
                    (id_produto, id_usuario, tipo, quantidade, motivo)
                    VALUES (@produto, @usuario, 'ENTRADA', @quantidade, @motivo);", connection, transaction);
                movement.Parameters.AddWithValue("@produto", item.ProductId);
                movement.Parameters.AddWithValue("@usuario", userId);
                movement.Parameters.AddWithValue("@quantidade", item.Quantity);
                movement.Parameters.AddWithValue("@motivo", $"Recebimento do pedido {orderId}");
                movement.ExecuteNonQuery();
            }

            using var update = new MySqlCommand("UPDATE pedidos_compra SET status = 'RECEBIDO' WHERE id_pedido_compra = @id;", connection, transaction);
            update.Parameters.AddWithValue("@id", orderId);
            update.ExecuteNonQuery();
            transaction.Commit();
        }
        catch { transaction.Rollback(); throw; }
    }

    public DataTable GetPurchases() => Query(@"SELECT pc.id_pedido_compra, f.nome AS fornecedor, u.nome AS usuario,
        pc.data_pedido, pc.valor_total, pc.status
        FROM pedidos_compra pc JOIN fornecedores f ON f.id_fornecedor = pc.id_fornecedor
        JOIN usuarios u ON u.id_usuario = pc.id_usuario ORDER BY pc.id_pedido_compra DESC;");

    public void CreateSale(int? customerId, int userId, IReadOnlyCollection<SaleLine> items)
    {
        if (items.Count == 0) throw new InvalidOperationException("Inclua pelo menos um produto na venda.");
        using var connection = Database.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            using var header = new MySqlCommand(@"INSERT INTO vendas (id_cliente, id_usuario, status)
                VALUES (@cliente, @usuario, 'ABERTA'); SELECT LAST_INSERT_ID();", connection, transaction);
            header.Parameters.AddWithValue("@cliente", customerId.HasValue ? customerId.Value : DBNull.Value);
            header.Parameters.AddWithValue("@usuario", userId);
            var saleId = Convert.ToInt32(header.ExecuteScalar());
            foreach (var item in items)
            {
                using var line = new MySqlCommand(@"INSERT INTO itens_venda
                    (id_venda, id_produto, quantidade, preco_unitario) VALUES (@venda, @produto, @quantidade, @preco);", connection, transaction);
                line.Parameters.AddWithValue("@venda", saleId);
                line.Parameters.AddWithValue("@produto", item.ProductId);
                line.Parameters.AddWithValue("@quantidade", item.Quantity);
                line.Parameters.AddWithValue("@preco", item.UnitPrice);
                line.ExecuteNonQuery();
            }
            using var finish = new MySqlCommand(@"UPDATE vendas
                SET valor_total = (SELECT COALESCE(SUM(subtotal), 0) FROM itens_venda WHERE id_venda = @id),
                    status = 'FINALIZADA'
                WHERE id_venda = @id;", connection, transaction);
            finish.Parameters.AddWithValue("@id", saleId);
            finish.ExecuteNonQuery();
            transaction.Commit();
        }
        catch { transaction.Rollback(); throw; }
    }

    public DataTable GetSales(DateTime from, DateTime to) => Query(@"SELECT v.id_venda, COALESCE(c.nome, 'Consumidor final') AS cliente,
        u.nome AS vendedor, v.data_venda, v.valor_total, v.status
        FROM vendas v LEFT JOIN clientes c ON c.id_cliente = v.id_cliente
        JOIN usuarios u ON u.id_usuario = v.id_usuario
        WHERE v.data_venda >= @inicio AND v.data_venda < @fim ORDER BY v.data_venda DESC;",
        new MySqlParameter("@inicio", from.Date), new MySqlParameter("@fim", to.Date.AddDays(1)));

    public decimal GetSalesTotal(DateTime from, DateTime to)
    {
        using var connection = Database.CreateConnection();
        connection.Open();
        using var command = new MySqlCommand("SELECT COALESCE(SUM(valor_total), 0) FROM vendas WHERE status = 'FINALIZADA' AND data_venda >= @inicio AND data_venda < @fim;", connection);
        command.Parameters.AddWithValue("@inicio", from.Date);
        command.Parameters.AddWithValue("@fim", to.Date.AddDays(1));
        return Convert.ToDecimal(command.ExecuteScalar());
    }

    public (int Products, int LowStock, int OpenPurchases, decimal TodaySales) GetDashboard()
    {
        using var connection = Database.CreateConnection();
        connection.Open();
        using var command = new MySqlCommand(@"SELECT
            (SELECT COUNT(*) FROM produtos WHERE ativo = TRUE),
            (SELECT COUNT(*) FROM estoque e JOIN produtos p ON p.id_produto=e.id_produto WHERE p.ativo=TRUE AND e.quantidade_atual<=e.estoque_minimo),
            (SELECT COUNT(*) FROM pedidos_compra WHERE status='ABERTO'),
            (SELECT COALESCE(SUM(valor_total),0) FROM vendas WHERE status='FINALIZADA' AND DATE(data_venda)=CURRENT_DATE());", connection);
        using var reader = command.ExecuteReader();
        reader.Read();
        return (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetDecimal(3));
    }

    public DataTable GetSupplierProducts() => Query(@"SELECT f.id_fornecedor, f.nome AS fornecedor, p.id_produto,
        p.nome AS produto, fp.preco_fornecido FROM fornecedor_produto fp
        JOIN fornecedores f ON f.id_fornecedor=fp.id_fornecedor JOIN produtos p ON p.id_produto=fp.id_produto
        ORDER BY f.nome,p.nome;");

    public DataTable GetPromotionProducts() => Query(@"SELECT pr.id_promocao, pr.nome AS promocao, p.id_produto,
        p.nome AS produto FROM promocao_produto pp JOIN promocoes pr ON pr.id_promocao=pp.id_promocao
        JOIN produtos p ON p.id_produto=pp.id_produto ORDER BY pr.nome,p.nome;");

    public void LinkSupplierProduct(int supplierId, int productId, decimal? price)
    {
        using var connection = Database.CreateConnection(); connection.Open();
        using var command = new MySqlCommand("INSERT INTO fornecedor_produto (id_fornecedor,id_produto,preco_fornecido) VALUES (@f,@p,@preco);", connection);
        command.Parameters.AddWithValue("@f", supplierId); command.Parameters.AddWithValue("@p", productId);
        command.Parameters.AddWithValue("@preco", price.HasValue ? price.Value : DBNull.Value); command.ExecuteNonQuery();
    }

    public void LinkPromotionProduct(int promotionId, int productId)
    {
        using var connection = Database.CreateConnection(); connection.Open();
        using var command = new MySqlCommand("INSERT INTO promocao_produto (id_promocao,id_produto) VALUES (@pr,@p);", connection);
        command.Parameters.AddWithValue("@pr", promotionId); command.Parameters.AddWithValue("@p", productId); command.ExecuteNonQuery();
    }

    public void Unlink(string table, string leftColumn, int leftId, string rightColumn, int rightId)
    {
        using var connection = Database.CreateConnection(); connection.Open();
        using var command = new MySqlCommand($"DELETE FROM `{table}` WHERE `{leftColumn}`=@left AND `{rightColumn}`=@right;", connection);
        command.Parameters.AddWithValue("@left", leftId); command.Parameters.AddWithValue("@right", rightId); command.ExecuteNonQuery();
    }

    private static void AddValues(MySqlCommand command, IDictionary<string, object?> values)
    {
        var index = 0;
        foreach (var value in values.Values) command.Parameters.AddWithValue($"@v{index++}", value ?? DBNull.Value);
    }
}
