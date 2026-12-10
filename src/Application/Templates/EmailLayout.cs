namespace Application.Templates;

public static class EmailLayout
{
    public const string Header = "Olá,";

    public const string Footer = "Equipe FIAP X";

    public static string Wrap(string content) => $"{Header}\n\n{content}\n\n{Footer}";
}
