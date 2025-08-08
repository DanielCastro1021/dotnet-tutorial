namespace dotnet_tutorial.Models;

public abstract class Carnivour : Animal
{
    protected Carnivour(string name) : base(name)
    {
    }

    public override void Eat()
    {
        Console.WriteLine($"{Name} is eating meat.");
    }
}