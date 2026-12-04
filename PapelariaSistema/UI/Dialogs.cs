using System.ComponentModel;
using PapelariaSistema.Models;

namespace PapelariaSistema.UI;

internal sealed class MovementDialog : Form
{
    private readonly ComboBox _product = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 360 };
    private readonly ComboBox _type = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly NumericUpDown _quantity = new() { Minimum = 1, Maximum = 1000000, Value = 1, Width = 160 };
    private readonly TextBox _reason = new() { Width = 360 };
    public ProductOption? Product => _product.SelectedItem as ProductOption;
    public int Quantity => Decimal.ToInt32(_quantity.Value);
    public string Type => Convert.ToString(_type.SelectedItem) ?? "ENTRADA";
    public string Reason => _reason.Text.Trim();

    public MovementDialog(IReadOnlyList<ProductOption> products)
    {
        Text = "Registrar movimentação"; StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ClientSize = new Size(520, 260);
        _product.DataSource = products.ToList(); _type.Items.AddRange(["ENTRADA", "SAIDA"]); _type.SelectedIndex = 0;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 5 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(layout, 0, "Produto", _product); AddRow(layout, 1, "Tipo", _type); AddRow(layout, 2, "Quantidade", _quantity); AddRow(layout, 3, "Motivo", _reason);
        var save = UiFactory.Button("Salvar"); var cancel = UiFactory.Button("Cancelar"); cancel.DialogResult = DialogResult.Cancel;
        save.Click += (_, _) =>
        {
            if (Product is null || Reason.Length == 0) { MessageBox.Show(this, "Selecione o produto e informe o motivo."); return; }
            DialogResult = DialogResult.OK; Close();
        };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.Add(save); buttons.Controls.Add(cancel); layout.Controls.Add(buttons, 1, 4);
        Controls.Add(layout); AcceptButton = save; CancelButton = cancel;
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control control)
    {
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        control.Anchor = AnchorStyles.Left | AnchorStyles.Right; layout.Controls.Add(control, 1, row);
    }
}

internal sealed class PurchaseDialog : Form
{
    private readonly ComboBox _supplier = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    private readonly ComboBox _product = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    private readonly NumericUpDown _quantity = new() { Minimum = 1, Maximum = 1000000, Value = 1, Width = 100 };
    private readonly NumericUpDown _price = new() { Minimum = 0, Maximum = 99999999, DecimalPlaces = 2, Value = 0, Width = 125 };
    private readonly BindingList<PurchaseLine> _lines = [];
    private readonly DataGridView _grid = UiFactory.CreateGrid();
    private readonly Label _total = new() { AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
    public OptionItem? Supplier => _supplier.SelectedItem as OptionItem;
    public IReadOnlyCollection<PurchaseLine> Items => _lines.ToList();

    public PurchaseDialog(IReadOnlyList<OptionItem> suppliers, IReadOnlyList<ProductOption> products)
    {
        Text = "Novo pedido de compra"; StartPosition = FormStartPosition.CenterParent; MinimumSize = new Size(820, 520); Size = new Size(900, 580);
        _supplier.DataSource = suppliers.ToList(); _supplier.DisplayMember = nameof(OptionItem.Name); _supplier.ValueMember = nameof(OptionItem.Id);
        _product.DataSource = products.ToList();
        _grid.DataSource = _lines; _grid.AutoGenerateColumns = true; _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        var top = UiFactory.Toolbar(); top.Height = 88;
        top.Controls.Add(new Label { Text = "Fornecedor", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }); top.Controls.Add(_supplier);
        top.Controls.Add(new Label { Text = "Produto", AutoSize = true, Padding = new Padding(8, 7, 0, 0) }); top.Controls.Add(_product);
        top.Controls.Add(new Label { Text = "Qtd.", AutoSize = true, Padding = new Padding(8, 7, 0, 0) }); top.Controls.Add(_quantity);
        top.Controls.Add(new Label { Text = "Preço unitário", AutoSize = true, Padding = new Padding(8, 7, 0, 0) }); top.Controls.Add(_price);
        var add = UiFactory.Button("Adicionar item"); add.Click += (_, _) => AddLine(); top.Controls.Add(add);
        _grid.Dock = DockStyle.Fill;
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(8), FlowDirection = FlowDirection.RightToLeft };
        var save = UiFactory.Button("Criar pedido"); var cancel = UiFactory.Button("Cancelar"); cancel.DialogResult = DialogResult.Cancel;
        var remove = UiFactory.Button("Remover item selecionado"); remove.Click += (_, _) => RemoveLine();
        save.Click += (_, _) => { if (Supplier is null || _lines.Count == 0) { MessageBox.Show(this, "Selecione o fornecedor e adicione ao menos um item."); return; } DialogResult = DialogResult.OK; Close(); };
        bottom.Controls.Add(save); bottom.Controls.Add(cancel); bottom.Controls.Add(remove); bottom.Controls.Add(_total);
        Controls.Add(_grid); Controls.Add(bottom); Controls.Add(top); UpdateTotal();
    }

    private void AddLine()
    {
        if (_product.SelectedItem is not ProductOption product) return;
        _lines.Add(new PurchaseLine { ProductId = product.Id, ProductName = product.Name, Quantity = Decimal.ToInt32(_quantity.Value), UnitPrice = _price.Value });
        UpdateTotal();
    }

    private void RemoveLine()
    {
        if (_grid.CurrentRow?.DataBoundItem is PurchaseLine line) _lines.Remove(line);
        UpdateTotal();
    }

    private void UpdateTotal() => _total.Text = $"Total: {_lines.Sum(line => line.Subtotal):C2}";
}

internal sealed class SaleDialog : Form
{
    private readonly ComboBox _customer = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280 };
    private readonly ComboBox _product = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 310 };
    private readonly NumericUpDown _quantity = new() { Minimum = 1, Maximum = 1000000, Value = 1, Width = 100 };
    private readonly Label _price = new() { AutoSize = true, Padding = new Padding(6, 7, 0, 0) };
    private readonly BindingList<SaleLine> _lines = [];
    private readonly DataGridView _grid = UiFactory.CreateGrid();
    private readonly Label _total = new() { AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
    public int? CustomerId => _customer.SelectedItem is OptionItem option && Convert.ToInt32(option.Id) > 0 ? Convert.ToInt32(option.Id) : null;
    public IReadOnlyCollection<SaleLine> Items => _lines.ToList();

    public SaleDialog(IReadOnlyList<OptionItem> customers, IReadOnlyList<ProductOption> products)
    {
        Text = "Registrar venda"; StartPosition = FormStartPosition.CenterParent; MinimumSize = new Size(820, 520); Size = new Size(900, 580);
        var customerList = new List<OptionItem> { new(0, "Consumidor final") }; customerList.AddRange(customers);
        _customer.DataSource = customerList; _customer.DisplayMember = nameof(OptionItem.Name); _customer.ValueMember = nameof(OptionItem.Id);
        _product.DataSource = products.ToList();
        _grid.DataSource = _lines; _grid.AutoGenerateColumns = true; _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        var top = UiFactory.Toolbar(); top.Height = 88;
        top.Controls.Add(new Label { Text = "Cliente", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }); top.Controls.Add(_customer);
        top.Controls.Add(new Label { Text = "Produto", AutoSize = true, Padding = new Padding(8, 7, 0, 0) }); top.Controls.Add(_product);
        top.Controls.Add(new Label { Text = "Qtd.", AutoSize = true, Padding = new Padding(8, 7, 0, 0) }); top.Controls.Add(_quantity);
        top.Controls.Add(_price);
        if (_product.SelectedItem is ProductOption selected) _price.Text = $"Venda: {selected.Price:C2}";
        _product.SelectedIndexChanged += (_, _) => { if (_product.SelectedItem is ProductOption item) _price.Text = $"Venda: {item.Price:C2}"; };
        var add = UiFactory.Button("Adicionar item"); add.Click += (_, _) => AddLine(); top.Controls.Add(add);
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(8), FlowDirection = FlowDirection.RightToLeft };
        var save = UiFactory.Button("Finalizar venda"); var cancel = UiFactory.Button("Cancelar"); cancel.DialogResult = DialogResult.Cancel;
        var remove = UiFactory.Button("Remover item selecionado"); remove.Click += (_, _) => RemoveLine();
        save.Click += (_, _) => { if (_lines.Count == 0) { MessageBox.Show(this, "Adicione ao menos um produto."); return; } DialogResult = DialogResult.OK; Close(); };
        bottom.Controls.Add(save); bottom.Controls.Add(cancel); bottom.Controls.Add(remove); bottom.Controls.Add(_total);
        Controls.Add(_grid); Controls.Add(bottom); Controls.Add(top); UpdateTotal();
    }

    private void AddLine()
    {
        if (_product.SelectedItem is not ProductOption product) return;
        var quantity = Decimal.ToInt32(_quantity.Value);
        var alreadyAdded = _lines.Where(line => line.ProductId == product.Id).Sum(line => line.Quantity);
        if (alreadyAdded + quantity > product.Stock)
        { MessageBox.Show(this, $"Saldo disponível para {product.Name}: {Math.Max(0, product.Stock - alreadyAdded)}."); return; }
        _lines.Add(new SaleLine { ProductId = product.Id, ProductName = product.Name, Quantity = quantity, UnitPrice = product.Price });
        UpdateTotal();
    }

    private void RemoveLine()
    {
        if (_grid.CurrentRow?.DataBoundItem is SaleLine line) _lines.Remove(line);
        UpdateTotal();
    }

    private void UpdateTotal() => _total.Text = $"Total: {_lines.Sum(line => line.Subtotal):C2}";
}

internal sealed class AssociationDialog : Form
{
    private readonly ComboBox _left = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    private readonly ComboBox _right = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    private readonly NumericUpDown? _price;
    public int LeftId => Convert.ToInt32(_left.SelectedValue);
    public int RightId => Convert.ToInt32(_right.SelectedValue);
    public decimal? Price => _price is not null && _price.Value > 0 ? _price.Value : null;

    public AssociationDialog(string title, string leftLabel, IReadOnlyList<OptionItem> leftValues,
        string rightLabel, IReadOnlyList<OptionItem> rightValues, bool withPrice)
    {
        Text = title; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false; ClientSize = new Size(560, withPrice ? 220 : 180);
        _left.DataSource = leftValues.ToList(); _left.DisplayMember = nameof(OptionItem.Name); _left.ValueMember = nameof(OptionItem.Id);
        _right.DataSource = rightValues.ToList(); _right.DisplayMember = nameof(OptionItem.Name); _right.ValueMember = nameof(OptionItem.Id);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = withPrice ? 4 : 3 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(layout, 0, leftLabel, _left); AddRow(layout, 1, rightLabel, _right);
        if (withPrice) { _price = new NumericUpDown { Minimum = 0, Maximum = 99999999, DecimalPlaces = 2, Width = 180 }; AddRow(layout, 2, "Preço fornecido", _price); }
        var save = UiFactory.Button("Vincular"); var cancel = UiFactory.Button("Cancelar"); cancel.DialogResult = DialogResult.Cancel;
        save.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.Add(save); buttons.Controls.Add(cancel); layout.Controls.Add(buttons, 1, withPrice ? 3 : 2);
        Controls.Add(layout); AcceptButton = save; CancelButton = cancel;
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control control)
    {
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        control.Anchor = AnchorStyles.Left | AnchorStyles.Right; layout.Controls.Add(control, 1, row);
    }
}
