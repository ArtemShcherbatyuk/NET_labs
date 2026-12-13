interface IPriced
{
    string Name { get; }
    decimal Price { get; }
}

class Product : IPriced
{
    public string Name { get; }
    public decimal Price { get; }

    public Product(string name, decimal price)
    {
        Name = name;
        Price = price;
    }
}

class TotalChangedEventArgs : EventArgs
{
    public decimal OldTotal { get; }
    public decimal NewTotal { get; }

    public TotalChangedEventArgs(decimal oldTotal, decimal newTotal)
    {
        OldTotal = oldTotal;
        NewTotal = newTotal;
    }
}

class Cart<T> where T : IPriced
{
    private readonly List<T> _items = new();

    private Func<decimal, decimal>? _discount; // null – знижку не задано

    public event EventHandler<TotalChangedEventArgs>? TotalChanged;

    public int Count => _items.Count;

    public void Add(T item)
    {
        decimal oldTotal = GetTotal();
        _items.Add(item);
        OnTotalChanged(new TotalChangedEventArgs(oldTotal, GetTotal()));
    }

    public bool Remove(string name)
    {
        int index = _items.FindIndex(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        if (index < 0)
        {
            return false;
        }

        decimal oldTotal = GetTotal();
        _items.RemoveAt(index);
        OnTotalChanged(new TotalChangedEventArgs(oldTotal, GetTotal()));
        return true;
    }

    public decimal GetTotal()
    {
        decimal sum = 0;

        foreach (T item in _items)
        {
            sum += item.Price;
        }

        return _discount?.Invoke(sum) ?? sum;
    }

    public void ForEach(Action<T> action)
    {
        foreach (T item in _items)
        {
            action(item);
        }
    }

    public void SetDiscount(Func<decimal, decimal>? discount)
    {
        decimal oldTotal = GetTotal();
        _discount = discount;
        OnTotalChanged(new TotalChangedEventArgs(oldTotal, GetTotal()));
    }

    protected virtual void OnTotalChanged(TotalChangedEventArgs e) => TotalChanged?.Invoke(this, e);
}

class Program
{
    const decimal FreeDeliveryFrom = 1000m;

    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        var cart = new Cart<Product>();
        cart.Add(new Product("Навушники", 800m));
        cart.Add(new Product("Кабель", 150m));

        var promoCodes = new Dictionary<string, Func<decimal, decimal>>(StringComparer.OrdinalIgnoreCase)
        {
            ["SALE10"] = total => total * 0.9m,
            ["MINUS100"] = total => Math.Max(total - 100, 0),
            ["BIG20"] = total => total >= 2000 ? total * 0.8m : total
        };

        cart.TotalChanged += ShowNewTotal;
        cart.TotalChanged += (sender, e) =>
        {
            if (e.NewTotal >= FreeDeliveryFrom)
            {
                Console.WriteLine("Доставка безкоштовна!");
            }
            else
            {
                Console.WriteLine($"До безкоштовної доставки: {FreeDeliveryFrom - e.NewTotal:0.##} грн");
            }
        };

        bool isRunning = true;

        while (isRunning)
        {
            Console.WriteLine("\n=== Меню ===");
            Console.WriteLine("0. Вихід");
            Console.WriteLine("1. Додати товар");
            Console.WriteLine("2. Прибрати товар");
            Console.WriteLine("3. Показати кошик");
            Console.WriteLine("4. Ввести промокод");
            Console.WriteLine("5. Скасувати промокод");

            int choice = ReadInt("Ваш вибір: ", 0, 5);

            isRunning = choice switch
            {
                1 => HandleAdd(cart),
                2 => HandleRemove(cart),
                3 => HandleShow(cart),
                4 => HandleApplyPromo(cart, promoCodes),
                5 => HandleCancelPromo(cart),
                0 => false,
                _ => true
            };
        }

        Console.WriteLine("Роботу завершено.");
    }

    static void ShowNewTotal(object? sender, TotalChangedEventArgs e)
    {
        Console.Write($"Сума: {e.NewTotal:0.##} грн. ");
    }

    static bool HandleAdd(Cart<Product> cart)
    {
        string name = ReadNonEmpty("Назва: ");
        decimal price = ReadPositiveDecimal("Ціна: ");
        cart.Add(new Product(name, price));
        return true;
    }

    static bool HandleRemove(Cart<Product> cart)
    {
        string name = ReadNonEmpty("Назва: ");

        if (!cart.Remove(name))
        {
            Console.WriteLine("Товар не знайдено.");
        }

        return true;
    }

    static bool HandleShow(Cart<Product> cart)
    {
        if (cart.Count == 0)
        {
            Console.WriteLine("Кошик порожній.");
            return true;
        }

        cart.ForEach(p => Console.WriteLine($"- {p.Name}: {p.Price:0.##} грн"));
        Console.WriteLine($"Сума до сплати: {cart.GetTotal():0.##} грн");
        return true;
    }

    static bool HandleApplyPromo(Cart<Product> cart, Dictionary<string, Func<decimal, decimal>> promoCodes)
    {
        string code = ReadNonEmpty("Промокод: ");

        if (promoCodes.TryGetValue(code, out var discount))
        {
            cart.SetDiscount(discount);
            Console.WriteLine($"Промокод {code.ToUpper()} застосовано.");
        }
        else
        {
            Console.WriteLine("Невідомий промокод.");
        }

        return true;
    }

    static bool HandleCancelPromo(Cart<Product> cart)
    {
        cart.SetDiscount(null);
        Console.WriteLine("Промокод скасовано.");
        return true;
    }

    static string ReadNonEmpty(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (!string.IsNullOrWhiteSpace(input))
            {
                return input.Trim();
            }

            Console.WriteLine("Значення не може бути порожнім.");
        }
    }

    static decimal ReadPositiveDecimal(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (decimal.TryParse(input, out decimal value) && value > 0)
            {
                return value;
            }

            Console.WriteLine("Некоректне значення. Введіть додатне число.");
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

