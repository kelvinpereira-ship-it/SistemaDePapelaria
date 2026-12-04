namespace PapelariaSistema.UI;

internal static class UiFactory
{
    public static DataGridView CreateGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        RowHeadersVisible = false,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.Fixed3D
    };

    public static FlowLayoutPanel Toolbar() => new()
    {
        Dock = DockStyle.Top,
        Height = 48,
        Padding = new Padding(8),
        WrapContents = false,
        AutoScroll = true
    };

    public static Button Button(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Height = 30,
        Margin = new Padding(3)
    };

    public static void FormatGrid(DataGridView grid)
    {
        grid.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.DisplayedCells);
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        foreach (DataGridViewColumn column in grid.Columns)
        {
            column.HeaderText = Humanize(column.Name);
            if (column.Name.Contains("preco", StringComparison.OrdinalIgnoreCase) ||
                column.Name.Contains("total", StringComparison.OrdinalIgnoreCase) ||
                column.Name.Contains("subtotal", StringComparison.OrdinalIgnoreCase))
                column.DefaultCellStyle.Format = "C2";
            if (column.Name.Contains("data", StringComparison.OrdinalIgnoreCase))
                column.DefaultCellStyle.Format = "g";
        }
    }

    public static void ShowError(IWin32Window owner, Exception exception) =>
        MessageBox.Show(owner, LoginForm.DatabaseError(exception), "Não foi possível concluir a operação",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static string Humanize(string name) => string.Join(" ", name.Split('_', StringSplitOptions.RemoveEmptyEntries)
        .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
}
