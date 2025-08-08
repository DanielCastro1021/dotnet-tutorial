namespace dotnet_tutorial.Models;

public class Animal
{
    public string? Name { get; set; }

    public Animal(string name)
    {
        Name = name;
    }
    public virtual void Eat()
    {
        Console.WriteLine($"{Name} is eating.");
    }

    public virtual void MakeSound()
    {
        Console.WriteLine("Some generic animal sound");
    }

    // Sealed method cannot be overridden further
    public void Sleep()
    {
        Console.WriteLine($"{Name} is sleeping");
    }
}