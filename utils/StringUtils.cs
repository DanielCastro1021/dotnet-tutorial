namespace dotnet_tutorial.Utils;

public static class StringUtils
{
    public static string ToLowerCase(string input)
    {
        return input?.ToLowerInvariant() ?? string.Empty;
    }

    public static string ToUpperCase(string input)
    {
        return input?.ToUpperInvariant() ?? string.Empty;
    }

    public static string Capitalize(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        string[] subs = input.Split(' ');

        if (subs.Length > 1)
        {
            return string.Join(" ", subs.Select(sub =>
                string.IsNullOrEmpty(sub)
                    ? sub
                    : $"{char.ToUpper(sub[0])}{sub[1..].ToLowerInvariant()}"
            ));
        }
        else
        {
            return $"{char.ToUpper(input[0])}{input[1..].ToLowerInvariant()}";
        }
    }
}