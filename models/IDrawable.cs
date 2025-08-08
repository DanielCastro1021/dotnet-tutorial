namespace dotnet_tutorial.Models;

public interface IDrawable
{
    void Draw();
    void SetColor(string color);

    void Reset()
    {
        SetColor("Black");
        Console.WriteLine("Object reset to default state");
    }
}