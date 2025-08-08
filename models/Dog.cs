namespace dotnet_tutorial.Models;

public class Dog : Carnivour
{
    public string Breed { get; set; }

    public Dog(string name, string breed) : base(name)
    {
        Breed = breed;
    }

    public override void Eat()
    {
        base.Eat();
        Console.WriteLine($"{Name} is eating dog food.");
    }

    public override void MakeSound()
    {
        Console.WriteLine("Woof! Woof!");
    }
}