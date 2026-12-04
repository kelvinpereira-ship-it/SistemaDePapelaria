using PapelariaSistema.DAO;
using PapelariaSistema.Models;

namespace PapelariaSistema.UI;

internal sealed class MainForm : Form
{
    private readonly AppUser _user;
    private readonly StoreRepository _repository = new();

    public MainForm(AppUser user)
    {
        _user = user;
        Text = $"Papelaria | {_user.Name} ({_user.Profile})";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1050, 680);
        Size = new Size(1280, 820);

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(12, 5) };
        var dashboard = new TabPage("Início");
        dashboard.Controls.Add(CreateDashboard());
        tabs.TabPages.Add(dashboard);
        foreach (var definition in EntityCatalog.Definitions)
        {
            var page = new TabPage(definition.Title);
            page.Controls.Add(new EntityPage(definition, _repository));
            tabs.TabPages.Add(page);
        }
        tabs.TabPages.Add(new TabPage("Estoque") { Controls = { new StockPage(_repository, _user) } });
        tabs.TabPages.Add(new TabPage("Compras") { Controls = { new PurchasePage(_repository, _user) } });
        tabs.TabPages.Add(new TabPage("Vendas e relatórios") { Controls = { new SalesPage(_repository, _user) } });
        tabs.TabPages.Add(new TabPage("Vínculos N:N") { Controls = { new AssociationPage(_repository) } });
        Controls.Add(tabs);
    }

    private Control CreateDashboard()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
        var heading = new Label { Text = $"Bem-vindo(a), {_user.Name}", Font = new Font("Segoe UI", 20, FontStyle.Bold), AutoSize = true };
        root.Controls.Add(heading, 0, 0);
        var cards = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        var product = Card("Produtos ativos", "—"); var low = Card("Estoque baixo", "—");
        var purchase = Card("Compras abertas", "—"); var sales = Card("Vendas de hoje", "—");
        cards.Controls.AddRange([product.Panel, low.Panel, purchase.Panel, sales.Panel]);
        root.Controls.Add(cards, 0, 1);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50 };
        var refresh = UiFactory.Button("Atualizar resumo");
        var note = new Label { Text = "Cadastre categorias, produtos e fornecedores antes de iniciar as movimentações.", AutoSize = true, Padding = new Padding(12, 8, 0, 0) };
        actions.Controls.Add(refresh); actions.Controls.Add(note); root.Controls.Add(actions, 0, 2);
        refresh.Click += (_, _) => UpdateDashboard(product.Value, low.Value, purchase.Value, sales.Value);
        UpdateDashboard(product.Value, low.Value, purchase.Value, sales.Value);
        return root;
    }

    private void UpdateDashboard(Label product, Label low, Label purchase, Label sales)
    {
        try
        {
            var summary = _repository.GetDashboard();
            product.Text = summary.Products.ToString(); low.Text = summary.LowStock.ToString();
            purchase.Text = summary.OpenPurchases.ToString(); sales.Text = summary.TodaySales.ToString("C2");
        }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }

    private static (Panel Panel, Label Value) Card(string title, string initial)
    {
        var panel = new Panel { Width = 230, Height = 110, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(8), Padding = new Padding(12) };
        var heading = new Label { Text = title, Dock = DockStyle.Top, Height = 30, Font = new Font("Segoe UI", 10, FontStyle.Regular) };
        var value = new Label { Text = initial, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 20, FontStyle.Bold), Name = "value" };
        panel.Controls.Add(value); panel.Controls.Add(heading);
        return (panel, value);
    }
}
