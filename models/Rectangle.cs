namespace dotnet_tutorial.Models;

public class Rectangle : Shape, IDrawable, IResizable
{
    public double Width { get; set; }
    public double Height { get; set; }

    public Rectangle(double width, double height) : base("Rectangle")
    {
        Width = width;
        Height = height;
    }

    public override double CalculateArea()
    {
        return Width * Height;
    }

    public void Draw()
    {
        Console.WriteLine($"Drawing a {Name} with width {Width} and height {Height}");
    }

    public void Resize(double percentage)
    {
        Width *= percentage;
        Height *= percentage;
    }
    public void SetColor(string color)
    {
        // This method is not applicable for Rectangle, but required by IDrawable
        Console.WriteLine($"Setting color of {Name} to {color}");
    }
}