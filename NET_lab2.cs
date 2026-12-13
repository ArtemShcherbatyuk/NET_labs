abstract class Shape : IComparable<Shape>
{ 
    private string _name = "";

    public string Name
    {
        get => _name;
        set => _name = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Назва фігури не може бути порожньою.")
            : value;
    }

    protected Shape(string name)
    {
        Name = name;
    }

    public abstract double GetArea();

    public abstract double GetPerimeter();

    public void PrintInfo()
    {
        Console.WriteLine($"{Name}: площа = {GetArea():F2}, периметр = {GetPerimeter():F2}");
    }

    public int CompareTo(Shape? other)
    {
        if (other is null)
        {
            return 1;
        }

        return GetArea().CompareTo(other.GetArea());
    }
}

class Circle : Shape
{
    private double _radius;

    public double Radius
    {
        get => _radius;
        set => _radius = value > 0
            ? value
            : throw new InvalidSizeException("Радіус має бути додатним.");
    }

    public Circle(double radius) : base("Коло")
    {
        Radius = radius;
    }

    public override double GetArea() => Math.PI * Radius * Radius;

    public override double GetPerimeter() => 2 * Math.PI * Radius;
}

class Rectangle : Shape
{
    private double _width;
    private double _height;

    public double Width
    {
        get => _width;
        set => _width = value > 0
            ? value
            : throw new InvalidSizeException("Ширина має бути додатною.");
    }

    public double Height
    {
        get => _height;
        set => _height = value > 0
            ? value
            : throw new InvalidSizeException("Висота має бути додатною.");
    }

    public Rectangle(double width, double height) : base("Прямокутник")
    {
        Width = width;
        Height = height;
    }

    public Rectangle(double side) : this(side, side)
    {
    }

    public override double GetArea() => Width * Height;

    public override double GetPerimeter() => 2 * (Width + Height);
}

class InvalidSizeException : Exception
{
    public InvalidSizeException() { }

    public InvalidSizeException(string message) : base(message) { }

    public InvalidSizeException(string message, Exception inner) : base(message, inner) { }
}

class Program
{
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        List<Shape> shapes = new()
        {
            new Circle(5),
            new Rectangle(4, 6),
            new Circle(2.5),
            new Rectangle(3)
        };

        bool isRunning = true;

        while (isRunning)
        {
            Console.WriteLine("\n=== Меню ===");
            Console.WriteLine("0. Вихід");
            Console.WriteLine("1. Додати фігуру");
            Console.WriteLine("2. Показати всі фігури");
            Console.WriteLine("3. Відсортувати фігури за площею");
            Console.WriteLine("4. Показати сумарну площу та периметр");
            Console.WriteLine("5. Перевірити обробку винятків");

            int choice = ReadInt("Ваш вибір: ", 0, 5);

            isRunning = choice switch
            {
                1 => HandleAdd(shapes),
                2 => HandleShow(shapes),
                3 => HandleSort(shapes),
                4 => HandleTotals(shapes),
                5 => HandleExceptionsDemo(),
                0 => false,
                _ => true
            };
        }

        Console.WriteLine("Роботу завершено.");
    }

    static bool HandleAdd(List<Shape> shapes)
    {
        Console.WriteLine("Тип фігури: 1 – коло, 2 – прямокутник");
        int type = ReadInt("Ваш вибір: ", 1, 2);

        try
        {
            if (type == 1)
            {
                double radius = ReadDouble("Радіус: ");
                shapes.Add(new Circle(radius));
            }
            else
            {
                double width = ReadDouble("Ширина: ");
                double height = ReadDouble("Висота: ");
                shapes.Add(new Rectangle(width, height));
            }

            Console.WriteLine("Фігуру додано.");
        }
        catch (InvalidSizeException ex)
        {
            Console.WriteLine($"Помилка: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Непередбачена помилка: {ex.Message}");
        }

        return true;
    }

    static bool HandleShow(List<Shape> shapes)
    {
        if (shapes.Count == 0)
        {
            Console.WriteLine("Немає даних.");
            return true;
        }

        foreach (Shape shape in shapes)
        {
            shape.PrintInfo();
        }

        return true;
    }

    static bool HandleSort(List<Shape> shapes)
    {
        if (shapes.Count == 0)
        {
            Console.WriteLine("Немає даних.");
            return true;
        }

        shapes.Sort();
        Console.WriteLine("Фігури за зростанням площі:");

        foreach (Shape shape in shapes)
        {
            shape.PrintInfo();
        }

        return true;
    }

    static bool HandleTotals(List<Shape> shapes)
    {
        if (shapes.Count == 0)
        {
            Console.WriteLine("Немає даних.");
            return true;
        }

        double totalArea = 0;
        double totalPerimeter = 0;

        foreach (Shape shape in shapes)
        {
            totalArea += shape.GetArea();
            totalPerimeter += shape.GetPerimeter();
        }

        Console.WriteLine($"Сумарна площа: {totalArea:F2}");
        Console.WriteLine($"Сумарний периметр: {totalPerimeter:F2}");
        return true;
    }

    static bool HandleExceptionsDemo()
    {
        try
        {
            Shape shape = new Circle(1);
            shape.Name = " ";
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"ArgumentException: {ex.Message}");
        }

        try
        {
            Shape shape = new Rectangle(0, 5);
        }
        catch (InvalidSizeException ex)
        {
            Console.WriteLine($"InvalidSizeException: {ex.Message}");
        }
        finally
        {
            Console.WriteLine("Перевірку завершено.");
        }

        return true;
    }

    static double ReadDouble(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (double.TryParse(input, out double value) && double.IsFinite(value))
            {
                return value;
            }

            Console.WriteLine("Некоректне значення. Введіть число.");
        }
    }

    static int ReadInt(string prompt, int min = int.MinValue, int max = int.MaxValue)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (int.TryParse(input, out int value) && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Некоректне значення. Введіть ціле число від {min} до {max}.");
        }
    }
}
