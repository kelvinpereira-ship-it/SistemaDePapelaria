namespace PapelariaSistema.Models;

internal enum FieldKind { Text, Money, Integer, Boolean, Date, Choice, Password }

internal sealed record OptionItem(object Id, string Name)
{
    public override string ToString() => Name;
}

internal sealed record FieldDefinition(
    string Column,
    string Label,
    FieldKind Kind = FieldKind.Text,
    bool Required = false,
    string? LookupSql = null,
    IReadOnlyList<OptionItem>? Choices = null);

internal sealed record EntityDefinition(
    string Table,
    string Title,
    string IdColumn,
    string ListSql,
    IReadOnlyList<FieldDefinition> Fields,
    bool CreatesStock = false,
    bool SoftDelete = false);

internal static class EntityCatalog
{
    private static readonly string CategoryOptions = "SELECT id_categoria AS id, nome AS nome FROM categorias ORDER BY nome";
    private static readonly IReadOnlyList<OptionItem> Profiles =
    [
        new("ADMINISTRADOR", "ADMINISTRADOR"), new("GERENTE", "GERENTE"), new("VENDEDOR", "VENDEDOR")
    ];

    public static IReadOnlyList<EntityDefinition> Definitions =>
    [
        new("clientes", "Clientes", "id_cliente",
            "SELECT id_cliente, nome, cpf, telefone, email, endereco, data_cadastro FROM clientes ORDER BY nome",
            [new("nome", "Nome", Required: true), new("cpf", "CPF"), new("telefone", "Telefone"),
             new("email", "E-mail"), new("endereco", "Endereço")]),
        new("categorias", "Categorias", "id_categoria",
            "SELECT id_categoria, nome, descricao FROM categorias ORDER BY nome",
            [new("nome", "Nome", Required: true), new("descricao", "Descrição")]),
        new("fornecedores", "Fornecedores", "id_fornecedor",
            "SELECT id_fornecedor, nome, cnpj, telefone, email, endereco, data_cadastro FROM fornecedores ORDER BY nome",
            [new("nome", "Nome", Required: true), new("cnpj", "CNPJ"), new("telefone", "Telefone"),
             new("email", "E-mail"), new("endereco", "Endereço")]),
        new("produtos", "Produtos", "id_produto",
            "SELECT id_produto, id_categoria, nome, descricao, codigo_barras, preco_custo, preco_venda, ativo, data_cadastro FROM produtos ORDER BY nome",
            [new("id_categoria", "Categoria", FieldKind.Choice, true, CategoryOptions),
             new("nome", "Nome", Required: true), new("descricao", "Descrição"), new("codigo_barras", "Código de barras"),
             new("preco_custo", "Preço de custo", FieldKind.Money, true), new("preco_venda", "Preço de venda", FieldKind.Money, true),
             new("ativo", "Ativo", FieldKind.Boolean)], CreatesStock: true, SoftDelete: true),
        new("usuarios", "Usuários", "id_usuario",
            "SELECT id_usuario, nome, email, perfil, ativo, data_cadastro FROM usuarios ORDER BY nome",
            [new("nome", "Nome", Required: true), new("email", "E-mail", Required: true),
             new("senha", "Senha (deixe em branco para manter)", FieldKind.Password),
             new("perfil", "Perfil", FieldKind.Choice, true, Choices: Profiles),
             new("ativo", "Ativo", FieldKind.Boolean)], SoftDelete: true),
        new("promocoes", "Promoções", "id_promocao",
            "SELECT id_promocao, nome, descricao, percentual_desconto, data_inicio, data_fim, ativa FROM promocoes ORDER BY data_inicio DESC",
            [new("nome", "Nome", Required: true), new("descricao", "Descrição"),
             new("percentual_desconto", "Desconto (%)", FieldKind.Money, true),
             new("data_inicio", "Início", FieldKind.Date, true), new("data_fim", "Fim", FieldKind.Date, true),
             new("ativa", "Ativa", FieldKind.Boolean)])
    ];
}

internal sealed class PurchaseLine
{
    public int ProductId { get; init; }
    public string ProductName { get; init; } = "";
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal Subtotal => Quantity * UnitPrice;
}

internal sealed class SaleLine
{
    public int ProductId { get; init; }
    public string ProductName { get; init; } = "";
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal Subtotal => Quantity * UnitPrice;
}

internal sealed record ProductOption(int Id, string Name, decimal Price, int Stock, decimal Discount = 0)
{
    public override string ToString() => Discount > 0
        ? $"{Name} (promoção {Discount:0.##}% | estoque: {Stock})"
        : $"{Name} (estoque: {Stock})";
}
