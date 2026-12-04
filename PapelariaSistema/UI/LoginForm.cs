using PapelariaSistema.Data;
using PapelariaSistema.DAO;
using PapelariaSistema.Models;

namespace PapelariaSistema.UI;

internal sealed class LoginForm : Form
{
    private readonly AuthRepository _auth = new();
    private readonly TextBox _email = new() { Width = 270 };
    private readonly TextBox _password = new() { Width = 270, UseSystemPasswordChar = true };
    public AppUser? User { get; private set; }

    public LoginForm()
    {
        Text = "Papelaria - Entrar";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(390, 240);

        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 6 };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        panel.Controls.Add(new Label { Text = "Sistema Gerenciador de Papelaria", Font = new Font("Segoe UI", 14, FontStyle.Bold), AutoSize = true });
        panel.Controls.Add(new Label { Text = "E-mail", AutoSize = true });
        panel.Controls.Add(_email);
        panel.Controls.Add(new Label { Text = "Senha", AutoSize = true });
        panel.Controls.Add(_password);
        var button = new Button { Text = "Entrar", Width = 100, Height = 32 };
        button.Click += async (_, _) => await LoginAsync();
        panel.Controls.Add(button);
        Controls.Add(panel);
        AcceptButton = button;
        Shown += async (_, _) => await PrepareFirstAccessAsync();
    }

    private async Task PrepareFirstAccessAsync()
    {
        try
        {
            if (await _auth.CountUsersAsync() != 0) return;
            using var setup = new AdminSetupDialog();
            if (setup.ShowDialog(this) != DialogResult.OK)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }
            await _auth.CreateFirstAdminAsync(setup.NameValue, setup.EmailValue, setup.PasswordValue);
            _email.Text = setup.EmailValue;
            MessageBox.Show(this, "Administrador criado. Entre com a senha definida.", "Primeiro acesso",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, DatabaseError(ex), "Falha ao iniciar", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task LoginAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_email.Text) || string.IsNullOrEmpty(_password.Text))
                throw new InvalidOperationException("Informe o e-mail e a senha.");
            User = await _auth.AuthenticateAsync(_email.Text, _password.Text);
            if (User is null)
            {
                MessageBox.Show(this, "E-mail ou senha inválidos, ou usuário inativo.", "Acesso negado",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, DatabaseError(ex), "Não foi possível entrar", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal static string DatabaseError(Exception ex) =>
        ex is MySqlConnector.MySqlException
            ? "Não foi possível conectar ao MySQL. Confira se o serviço está ativo, se o banco papelaria_db foi criado pelo database.sql e se PAPELARIA_MYSQL está configurada.\n\nDetalhe: " + ex.Message
            : ex.Message;
}

internal sealed class AdminSetupDialog : Form
{
    private readonly TextBox _name = new() { Width = 260 };
    private readonly TextBox _email = new() { Width = 260 };
    private readonly TextBox _password = new() { Width = 260, UseSystemPasswordChar = true };
    private readonly TextBox _confirm = new() { Width = 260, UseSystemPasswordChar = true };
    public string NameValue => _name.Text.Trim();
    public string EmailValue => _email.Text.Trim();
    public string PasswordValue => _password.Text;

    public AdminSetupDialog()
    {
        Text = "Criar administrador"; StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        ClientSize = new Size(420, 300);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 6, AutoSize = false };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(layout, 0, "Primeiro acesso", new Label { Text = "Cadastre a conta administradora.", AutoSize = true });
        AddRow(layout, 1, "Nome", _name); AddRow(layout, 2, "E-mail", _email);
        AddRow(layout, 3, "Senha", _password); AddRow(layout, 4, "Confirmar senha", _confirm);
        var save = new Button { Text = "Criar conta", DialogResult = DialogResult.None };
        save.Click += (_, _) =>
        {
            if (NameValue.Length < 2 || !EmailValue.Contains('@') || PasswordValue.Length < 8)
            { MessageBox.Show(this, "Informe o nome, um e-mail válido e uma senha com pelo menos 8 caracteres."); return; }
            if (PasswordValue != _confirm.Text) { MessageBox.Show(this, "As senhas não conferem."); return; }
            DialogResult = DialogResult.OK; Close();
        };
        var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
        buttons.Controls.Add(save); buttons.Controls.Add(cancel); layout.Controls.Add(buttons, 1, 5);
        Controls.Add(layout); AcceptButton = save; CancelButton = cancel;
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control control)
    {
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        layout.Controls.Add(control, 1, row);
    }
}
