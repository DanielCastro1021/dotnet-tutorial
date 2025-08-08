namespace dotnet_tutorial.Models;

public abstract class Shape
{
    public string Name { get; set; }

    // Constructor
    protected Shape()
    {
        Name = "Unknown Shape";
    }

    // Constructor with name
    protected Shape(string name)
    {
        Name = name;
    }

    // Abstract method - must be implemented
    public abstract double CalculateArea();

    // Virtual method - can be overridden
    public virtual void Display()
    {
        Console.WriteLine($"This is a {Name} with area: {CalculateArea()}");
    }

    // Concrete method
    public void PrintInfo()
    {
        Console.WriteLine($"Shape: {Name}");
    }
}