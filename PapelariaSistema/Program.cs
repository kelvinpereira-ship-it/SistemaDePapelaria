namespace PapelariaSistema;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var login = new UI.LoginForm();
        if (login.ShowDialog() == DialogResult.OK && login.User is not null)
            Application.Run(new UI.MainForm(login.User));
    }
}
