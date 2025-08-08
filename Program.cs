using dotnet_tutorial.Models;

namespace HelloWorld
{
    class Program
    {
        static void Main(string[] args)
        {
            //csharpStatic();
            //csharpBasics();
            //csharpOop();
            //csharpOopWithAnimals();
            //csharpOopWithShapes();
            csharpPolymorphism();
        }


        static void csharpStatic()
        {
            Random random = new Random();
            double additionResult = Calculator.Add(random.NextDouble(), random.NextDouble());
            double subtractionResult = Calculator.Subtract(random.NextDouble(), random.NextDouble());
            double multiplicationResult = Calculator.Multiply(random.NextDouble(), random.NextDouble());
            double divisionResult = Calculator.Divide(random.NextDouble(), random.NextDouble());

            Console.WriteLine($"Addition: {additionResult}");
            Console.WriteLine($"Subtraction: {subtractionResult}");
            Console.WriteLine($"Multiplication: {multiplicationResult}");
            Console.WriteLine($"Division: {divisionResult}");
        }
        static void csharpBasics()
        {
            int number = 42;
            string message = $"The answer to life, the universe, and everything is: {number}";
            string json = $$"""
            {
                "message": "{{message}}"
            }
            """;
            Console.WriteLine(json);
        }

        static void csharpOop()
        {
            CustomPerson person = new CustomPerson(firstName: "Daniel", lastName: "Castro", age: 18);

            person.Introduce();

            if (person.IsAdult())
            {
                Console.WriteLine($"{person.UpperCaseFullName} is an adult.");
                Console.WriteLine($"{person.CapitalizedFullName} is an adult.");
            }
            else
            {
                Console.WriteLine($"{person.LowerCaseFullName} is not an adult.");
            }
        }
        static void csharpOopWithAnimals()
        {
            Dog dog = new Dog("Buddy", "Golden Retriever");
            dog.MakeSound();
            dog.Sleep();
            dog.Eat();

            Console.WriteLine($"Dog Breed: {dog.Breed}");
        }

        static void csharpOopWithShapes()
        {
            var rectangle = new Rectangle(width: 5, height: 10) { Name = "Rectangle" };
            rectangle.Display();
            rectangle.PrintInfo();
            rectangle.Draw();
            rectangle.Resize(1.5);
            rectangle.Draw();

            var circle = new Circle(radius: 3) { Name = "Circle" };
            circle.Display();
            circle.PrintInfo();
            circle.Draw();
            circle.Resize(2);
            circle.Draw();
        }

        static void csharpPolymorphism()
        {


            PolymorphismDemo.MakeSound();
            PolymorphismDemo.DrawShape();
        }

    }
}