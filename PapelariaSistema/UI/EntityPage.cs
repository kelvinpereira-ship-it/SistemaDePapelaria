using System.Data;
using PapelariaSistema.DAO;
using PapelariaSistema.Models;

namespace PapelariaSistema.UI;

internal sealed class EntityPage : UserControl
{
    private readonly EntityDefinition _definition;
    private readonly StoreRepository _repository;
    private readonly DataGridView _grid = UiFactory.CreateGrid();

    public EntityPage(EntityDefinition definition, StoreRepository repository)
    {
        _definition = definition; _repository = repository; Dock = DockStyle.Fill;
        var toolbar = UiFactory.Toolbar();
        var add = UiFactory.Button("Novo"); var edit = UiFactory.Button("Editar selecionado");
        var delete = UiFactory.Button("Excluir / desativar"); var refresh = UiFactory.Button("Atualizar");
        toolbar.Controls.AddRange([add, edit, delete, refresh]);
        Controls.Add(_grid); Controls.Add(toolbar);
        add.Click += (_, _) => ShowEditor(null);
        edit.Click += (_, _) =>
        {
            if (_grid.CurrentRow?.DataBoundItem is not DataRowView row) { MessageBox.Show(this, "Selecione um registro."); return; }
            ShowEditor(row);
        };
        delete.Click += (_, _) => DeleteSelected();
        refresh.Click += (_, _) => Reload();
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ShowEditor(_grid.Rows[e.RowIndex].DataBoundItem as DataRowView); };
        Reload();
    }

    private void Reload()
    {
        try
        {
            _grid.DataSource = _repository.Query(_definition.ListSql);
            UiFactory.FormatGrid(_grid);
        }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }

    private void ShowEditor(DataRowView? selected)
    {
        var editing = selected is not null;
        try
        {
            var lookups = _definition.Fields.Where(f => f.LookupSql is not null)
                .ToDictionary(f => f.Column, f => (IReadOnlyList<OptionItem>)_repository.GetOptions(f.LookupSql!));
            using var dialog = new EntityDialog(_definition, selected?.Row, lookups);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
            var id = editing ? Convert.ToInt32(selected![_definition.IdColumn]) : (int?)null;
            _repository.SaveEntity(_definition, id, dialog.Values);
            Reload();
        }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }

    private void DeleteSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DataRowView row)
        { MessageBox.Show(this, "Selecione um registro."); return; }
        var id = Convert.ToInt32(row[_definition.IdColumn]);
        var action = _definition.SoftDelete ? "desativar" : "excluir";
        if (MessageBox.Show(this, $"Confirma {action} o registro selecionado?", _definition.Title,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { _repository.DeleteEntity(_definition, id); Reload(); }
        catch (Exception ex) { UiFactory.ShowError(this, ex); }
    }
}

internal sealed class EntityDialog : Form
{
    private readonly EntityDefinition _definition;
    private readonly DataRow? _source;
    private readonly Dictionary<string, Control> _controls = new();
    private readonly Dictionary<string, IReadOnlyList<OptionItem>> _lookups;
    public IDictionary<string, object?> Values { get; } = new Dictionary<string, object?>();

    public EntityDialog(EntityDefinition definition, DataRow? source, Dictionary<string, IReadOnlyList<OptionItem>> lookups)
    {
        _definition = definition; _source = source; _lookups = lookups;
        Text = (source is null ? "Novo - " : "Editar - ") + definition.Title;
        StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.SizableToolWindow;
        MinimumSize = new Size(480, 360); ClientSize = new Size(540, Math.Min(700, 150 + definition.Fields.Count * 46));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = definition.Fields.Count + 1, AutoScroll = true };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < definition.Fields.Count; i++)
        {
            var field = definition.Fields[i];
            var control = CreateControl(field);
            _controls[field.Column] = control;
            layout.Controls.Add(new Label { Text = field.Label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, i);
            control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            layout.Controls.Add(control, 1, i);
        }
        var save = UiFactory.Button("Salvar"); var cancel = UiFactory.Button("Cancelar"); cancel.DialogResult = DialogResult.Cancel;
        save.Click += (_, _) => SaveValues();
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
        buttons.Controls.Add(save); buttons.Controls.Add(cancel); layout.Controls.Add(buttons, 1, definition.Fields.Count);
        Controls.Add(layout); AcceptButton = save; CancelButton = cancel;
    }

    private Control CreateControl(FieldDefinition field)
    {
        Control control;
        switch (field.Kind)
        {
            case FieldKind.Money:
                control = new NumericUpDown { DecimalPlaces = 2, Maximum = 99999999, Minimum = 0, ThousandsSeparator = true, Width = 220 };
                break;
            case FieldKind.Integer:
                control = new NumericUpDown { DecimalPlaces = 0, Maximum = 100000000, Minimum = 0, Width = 220 };
                break;
            case FieldKind.Boolean:
                control = new CheckBox { Text = "Sim", AutoSize = true };
                break;
            case FieldKind.Date:
                control = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 220 };
                break;
            case FieldKind.Choice:
                var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280, DisplayMember = nameof(OptionItem.Name), ValueMember = nameof(OptionItem.Id) };
                var values = field.Choices ?? (_lookups.TryGetValue(field.Column, out var items) ? items : Array.Empty<OptionItem>());
                combo.DataSource = values.ToList();
                control = combo;
                break;
            default:
                control = new TextBox { Width = 300 };
                if (field.Kind == FieldKind.Password) ((TextBox)control).UseSystemPasswordChar = true;
                break;
        }
        if (_source is not null && _source.Table.Columns.Contains(field.Column) && _source[field.Column] != DBNull.Value)
        {
            var value = _source[field.Column];
            switch (control)
            {
                case NumericUpDown number: number.Value = Math.Clamp(Convert.ToDecimal(value), number.Minimum, number.Maximum); break;
                case CheckBox check: check.Checked = Convert.ToBoolean(value); break;
                case DateTimePicker date: date.Value = Convert.ToDateTime(value); break;
                case ComboBox choice:
                    try { choice.SelectedValue = value; } catch { }
                    break;
                case TextBox text when field.Kind != FieldKind.Password: text.Text = Convert.ToString(value) ?? ""; break;
            }
        }
        else if (control is CheckBox checkBox && field.Column is "ativo" or "ativa") checkBox.Checked = true;
        return control;
    }

    private void SaveValues()
    {
        foreach (var field in _definition.Fields)
        {
            object? value = _controls[field.Column] switch
            {
                NumericUpDown number => field.Kind == FieldKind.Integer ? Decimal.ToInt32(number.Value) : number.Value,
                CheckBox check => check.Checked,
                DateTimePicker date => date.Value.Date,
                ComboBox choice => choice.SelectedValue,
                TextBox text => text.Text.Trim(),
                _ => null
            };
            var textValue = value as string;
            var required = field.Required || (field.Kind == FieldKind.Password && _source is null);
            if (required && (value is null || (textValue is not null && textValue.Length == 0)))
            { MessageBox.Show(this, $"Preencha o campo {field.Label}.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (textValue is { Length: 0 }) value = null;
            Values[field.Column] = value;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
