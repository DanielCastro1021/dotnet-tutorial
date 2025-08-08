
namespace dotnet_tutorial.Models;

public class PolymorphismDemo
{
    public static void MakeSound()
    {
        // Array of base class references
        Animal[] animals = {
            new Dog(name:"Buddy", breed:"Golden Retriever"),
            new Cat(name:"Whiskers", color:"Orange"),
            new Animal(name:"Generic")
        };

        // Polymorphic method calls
        foreach (Animal animal in animals)
        {
            animal.MakeSound(); // Calls overridden methods
        }
    }

    public static void DrawShape()
    {
        var shapes = new Shape[]
        {
            new Rectangle(width: 5, height: 10),
            new Circle(radius: 3)
        };

        foreach (var shape in shapes)
        {
            ((IDrawable)shape).Draw();
            ((IResizable)shape).Resize(1.5); // Resize by 150%
            ((IDrawable)shape).Draw();
        }
    }
}