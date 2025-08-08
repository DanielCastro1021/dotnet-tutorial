using dotnet_tutorial.Utils;

namespace dotnet_tutorial.Models

{
    public class CustomPerson
    {
        private readonly string? _firstName;
        private readonly string? _lastName;
        private int _age;

        public CustomPerson(string? firstName, string? lastName, int age)
        {
            _firstName = firstName;
            _lastName = lastName;
            Age = age;
        }

        public string FullName
        {
            get
            {
                return $"{_firstName} {_lastName}";
            }
        }
        public int Age
        {
            get { return _age; }
            set
            {
                if (value >= 0)
                    _age = value;
                else
                    throw new ArgumentException("Age cannot be negative");
            }
        }

        public string LowerCaseFullName => StringUtils.ToLowerCase(FullName);
        public string UpperCaseFullName => StringUtils.ToUpperCase(FullName);
        public string CapitalizedFullName => StringUtils.Capitalize(FullName);
        public bool IsAdult()
        {
            return _age >= 18;
        }

        public void Introduce()
        {
            Console.WriteLine($"Hello, my name is {FullName} and I am {Age} years old.");
        }
    }
}