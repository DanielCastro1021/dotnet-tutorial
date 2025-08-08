namespace dotnet_tutorial.Models;

public class Cat : Carnivour
{
    public string Color { get; set; }

    public Cat(string name, string color) : base(name)
    {
        Color = color;
    }

    public override void Eat()
    {
        base.Eat();
        Console.WriteLine($"{Name} is eating cat food.");
    }

    public override void MakeSound()
    {
        Console.WriteLine("Meow! Meow!");
    }
}