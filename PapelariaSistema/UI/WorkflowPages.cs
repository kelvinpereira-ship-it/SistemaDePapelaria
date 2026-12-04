using System.Data;
using PapelariaSistema.DAO;
using PapelariaSistema.Models;

namespace PapelariaSistema.UI;

internal sealed class StockPage : UserControl
{
    private readonly StoreRepository _repository;
    private readonly AppUser _user;
    private readonly TextBox _search = new() { Width = 260, PlaceholderText = "Buscar produto" };
    private readonly DataGridView _stock = UiFactory.CreateGrid();
    private readonly DataGridView _movements = UiFactory.CreateGrid();

    public StockPage(StoreRepository repository, AppUser user)
    {
        _repository = repository; _user = user; Dock = DockStyle.Fill;
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var stockTab = new TabPage("Saldo atual"); var historyTab = new TabPage("Movimentações recentes");
        var toolbar = UiFactory.Toolbar(); var movement = UiFactory.Button("Registrar entrada / saída"); var refresh = UiFactory.Button("Atualizar");
        toolbar.Controls.Add(new Label { Text = "Pesquisar", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }); toolbar.Controls.Add(_search); toolbar.Controls.Add(movement); toolbar.Controls.Add(refresh);
        stockTab.Controls.Add(_stock); stockTab.Controls.Add(toolbar);
        var historyBar = UiFactory.Toolbar(); var refreshHistory = UiFactory.Button("Atualizar histórico"); historyBar.Controls.Add(refreshHistory);
        historyTab.Controls.Add(_movements); historyTab.Controls.Add(historyBar);
        tabs.TabPages.Add(stockTab); tabs.TabPages.Add(historyTab); Controls.Add(tabs);
        _search.TextChanged += (_, _) => LoadStock(); refresh.Click += (_, _) => LoadStock();
        movement.Click += (_, _) => RegisterMovement(); refreshHistory.Click += (_, _) => LoadMovements();
        LoadStock(); LoadMovements();
    }

    private void LoadStock()
    {
        try { _stock.DataSource = _repository.GetStock(_search.Text.Trim()); UiFactory.FormatGrid(_stock); }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }

    private void LoadMovements()
    {
        try { _movements.DataSource = _repository.GetMovements(); UiFactory.FormatGrid(_movements); }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }

    private void RegisterMovement()
    {
        try
        {
            var products = _repository.GetProducts();
            if (products.Count == 0) throw new InvalidOperationException("Cadastre ao menos um produto ativo primeiro.");
            using var dialog = new MovementDialog(products);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
            _repository.RegisterMovement(dialog.Product!.Id, _user.Id, dialog.Type, dialog.Quantity, dialog.Reason);
            LoadStock(); LoadMovements();
        }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }
}

internal sealed class PurchasePage : UserControl
{
    private readonly StoreRepository _repository;
    private readonly AppUser _user;
    private readonly DataGridView _grid = UiFactory.CreateGrid();

    public PurchasePage(StoreRepository repository, AppUser user)
    {
        _repository = repository; _user = user; Dock = DockStyle.Fill;
        var toolbar = UiFactory.Toolbar(); var create = UiFactory.Button("Novo pedido");
        var receive = UiFactory.Button("Receber pedido selecionado"); var refresh = UiFactory.Button("Atualizar");
        toolbar.Controls.AddRange([create, receive, refresh]); Controls.Add(_grid); Controls.Add(toolbar);
        create.Click += (_, _) => CreatePurchase(); receive.Click += (_, _) => ReceivePurchase(); refresh.Click += (_, _) => LoadRows();
        LoadRows();
    }

    private void LoadRows()
    {
        try { _grid.DataSource = _repository.GetPurchases(); UiFactory.FormatGrid(_grid); }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }

    private void CreatePurchase()
    {
        try
        {
            var suppliers = _repository.GetOptions("SELECT id_fornecedor AS id, nome AS nome FROM fornecedores ORDER BY nome");
            var products = _repository.GetProducts();
            if (suppliers.Count == 0 || products.Count == 0) throw new InvalidOperationException("Cadastre pelo menos um fornecedor e um produto ativo antes de criar pedidos.");
            using var dialog = new PurchaseDialog(suppliers, products);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
            _repository.CreatePurchase(Convert.ToInt32(dialog.Supplier!.Id), _user.Id, dialog.Items);
            LoadRows();
            MessageBox.Show(this, "Pedido criado como aberto. Receba-o quando a mercadoria chegar.", "Compras", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }

    private void ReceivePurchase()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DataRowView row)
        { MessageBox.Show(this, "Selecione um pedido."); return; }
        try
        {
            _repository.ReceivePurchase(Convert.ToInt32(row["id_pedido_compra"]), _user.Id);
            LoadRows();
            MessageBox.Show(this, "Pedido recebido e estoque atualizado.", "Compras", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }
}

internal sealed class SalesPage : UserControl
{
    private readonly StoreRepository _repository;
    private readonly AppUser _user;
    private readonly DataGridView _grid = UiFactory.CreateGrid();
    private readonly DateTimePicker _from = new() { Format = DateTimePickerFormat.Short, Width = 135 };
    private readonly DateTimePicker _to = new() { Format = DateTimePickerFormat.Short, Width = 135 };
    private readonly Label _summary = new() { AutoSize = true, Padding = new Padding(8, 7, 0, 0), Font = new Font("Segoe UI", 10, FontStyle.Bold) };

    public SalesPage(StoreRepository repository, AppUser user)
    {
        _repository = repository; _user = user; Dock = DockStyle.Fill;
        _from.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); _to.Value = DateTime.Today;
        var toolbar = UiFactory.Toolbar(); var create = UiFactory.Button("Nova venda"); var report = UiFactory.Button("Consultar período");
        toolbar.Controls.Add(create); toolbar.Controls.Add(new Label { Text = "De", AutoSize = true, Padding = new Padding(8, 7, 0, 0) }); toolbar.Controls.Add(_from);
        toolbar.Controls.Add(new Label { Text = "Até", AutoSize = true, Padding = new Padding(8, 7, 0, 0) }); toolbar.Controls.Add(_to);
        toolbar.Controls.Add(report); toolbar.Controls.Add(_summary);
        Controls.Add(_grid); Controls.Add(toolbar);
        create.Click += (_, _) => CreateSale(); report.Click += (_, _) => LoadReport();
        LoadReport();
    }

    private void LoadReport()
    {
        try
        {
            if (_from.Value.Date > _to.Value.Date) throw new InvalidOperationException("A data inicial deve ser anterior ou igual à data final.");
            _grid.DataSource = _repository.GetSales(_from.Value.Date, _to.Value.Date);
            UiFactory.FormatGrid(_grid);
            _summary.Text = $"Total no período: {_repository.GetSalesTotal(_from.Value.Date, _to.Value.Date):C2}";
        }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }

    private void CreateSale()
    {
        try
        {
            var products = _repository.GetProducts();
            if (products.Count == 0) throw new InvalidOperationException("Cadastre pelo menos um produto ativo antes de vender.");
            var customers = _repository.GetOptions("SELECT id_cliente AS id, nome AS nome FROM clientes ORDER BY nome");
            using var dialog = new SaleDialog(customers, products);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
            _repository.CreateSale(dialog.CustomerId, _user.Id, dialog.Items);
            LoadReport();
            MessageBox.Show(this, "Venda finalizada e estoque atualizado.", "Vendas", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }
}

internal sealed class AssociationPage : UserControl
{
    private readonly StoreRepository _repository;
    public AssociationPage(StoreRepository repository)
    {
        _repository = repository; Dock = DockStyle.Fill;
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(CreateRelation("Fornecedores e produtos", "fornecedor_produto", "id_fornecedor", "id_produto",
            "Fornecedor", "Produto", () => _repository.GetSupplierProducts(),
            "SELECT id_fornecedor AS id, nome AS nome FROM fornecedores ORDER BY nome", "SELECT id_produto AS id, nome AS nome FROM produtos WHERE ativo=TRUE ORDER BY nome", true));
        tabs.TabPages.Add(CreateRelation("Promoções e produtos", "promocao_produto", "id_promocao", "id_produto",
            "Promoção", "Produto", () => _repository.GetPromotionProducts(),
            "SELECT id_promocao AS id, nome AS nome FROM promocoes WHERE ativa=TRUE ORDER BY nome", "SELECT id_produto AS id, nome AS nome FROM produtos WHERE ativo=TRUE ORDER BY nome", false));
        Controls.Add(tabs);
    }

    private TabPage CreateRelation(string title, string table, string leftColumn, string rightColumn,
        string leftLabel, string rightLabel, Func<DataTable> query, string leftSql, string rightSql, bool withPrice)
    {
        var page = new TabPage(title); var grid = UiFactory.CreateGrid(); var toolbar = UiFactory.Toolbar();
        var add = UiFactory.Button("Vincular"); var remove = UiFactory.Button("Desvincular selecionado"); var refresh = UiFactory.Button("Atualizar");
        toolbar.Controls.AddRange([add, remove, refresh]); page.Controls.Add(grid); page.Controls.Add(toolbar);
        void Reload()
        {
            try { grid.DataSource = query(); UiFactory.FormatGrid(grid); }
            catch (Exception ex) { UiFactory.ShowError(this, ex); }
        }
        add.Click += (_, _) =>
        {
            try
            {
                var left = _repository.GetOptions(leftSql); var right = _repository.GetOptions(rightSql);
                if (left.Count == 0 || right.Count == 0) throw new InvalidOperationException("Cadastre os itens relacionados antes de criar o vínculo.");
                using var dialog = new AssociationDialog(title, leftLabel, left, rightLabel, right, withPrice);
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                if (table == "fornecedor_produto") _repository.LinkSupplierProduct(dialog.LeftId, dialog.RightId, dialog.Price);
                else _repository.LinkPromotionProduct(dialog.LeftId, dialog.RightId);
                Reload();
            }
            catch (Exception ex) { UiFactory.ShowError(this, ex); }
        };
        remove.Click += (_, _) =>
        {
            if (grid.CurrentRow?.DataBoundItem is not DataRowView row) { MessageBox.Show(this, "Selecione um vínculo."); return; }
            try
            {
                _repository.Unlink(table, leftColumn, Convert.ToInt32(row[leftColumn]), rightColumn, Convert.ToInt32(row[rightColumn]));
                Reload();
            }
            catch (Exception ex) { UiFactory.ShowError(this, ex); }
        };
        refresh.Click += (_, _) => Reload();
        Reload(); return page;
    }
}
