public class BasicPerson
{
    public string? Name { get; set; }
    public int Age { get; set; }
    public DateTime BirthDate { get; set; }

    public BasicPerson() : this("Unknown", 0) { }

    public BasicPerson(string name) : this(name, 0) { }

    public BasicPerson(string name, int age)
    {
        Name = name;
        Age = age;
        BirthDate = DateTime.Now.AddYears(-age);
    }

    // Static constructor
    static BasicPerson()
    {
        Console.WriteLine("BasicPerson class loaded");
    }

}
