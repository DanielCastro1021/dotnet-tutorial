namespace dotnet_tutorial.Models;
// Multiple interface implementation
public class Circle : Shape, IDrawable, IResizable
{
    public double Radius { get; set; }
    public string Color { get; private set; } = "Black";

    public Circle(double radius) : base("Circle")
    {
        Radius = radius;
    }
    public override double CalculateArea()
    {
        return Math.PI * Radius * Radius;
    }

    public void Draw()
    {
        Console.WriteLine($"Drawing a {Color} circle with radius {Radius}");
    }

    public void SetColor(string color)
    {
        Color = color;
    }

    public void Resize(double factor)
    {
        Radius *= factor;
    }
}