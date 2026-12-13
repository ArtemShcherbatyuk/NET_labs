using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;

record Offer(string Shop, string Product, string Category, decimal Price, bool InStock);

record WishItem(string Product, decimal MaxPrice);

record ReportItem(string Product, string? Shop, decimal? Price, string Status);

class Program
{
    static List<Offer> _offers = new();

    static readonly List<WishItem> WishList = new()
    {
        new WishItem("Lenovo IdeaPad 3", 24500m),
        new WishItem("Samsung Galaxy A55", 18500m),
        new WishItem("Xiaomi Redmi Note 13", 8000m),
        new WishItem("JBL Tune 510BT", 1550m),
        new WishItem("Apple iPhone 13", 22000m)
    };

    static async Task Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        bool running = true;
        while (running)
        {
            Console.WriteLine();
            Console.WriteLine("=== Порівняння цін в інтернет-магазинах ===");
            Console.WriteLine("1. Вихід");
            Console.WriteLine("2. Завантажити пропозиції (паралельно)");
            Console.WriteLine("3. Завантажити пропозиції (послідовно)");
            Console.WriteLine("4. Найдешевша пропозиція по кожному товару");
            Console.WriteLine("5. Статистика по категоріях");
            Console.WriteLine("6. Пошук за діапазоном цін");
            Console.WriteLine("7. Список бажань");
            Console.WriteLine("8. Зберегти звіт у JSON");

            int choice = ReadInt("Ваш вибір: ", 1, 8);

            switch (choice)
            {
                case 1:
                    running = false;
                    break;
                case 2:
                    await LoadConcurrentAsync();
                    break;
                case 3:
                    await LoadSequentialAsync();
                    break;
                case 4:
                    ShowCheapest();
                    break;
                case 5:
                    ShowCategoryStats();
                    break;
                case 6:
                    ShowPriceRange();
                    break;
                case 7:
                    ShowWishList();
                    break;
                case 8:
                    await SaveReportAsync("report.json");
                    break;
            }
        }
    }

    // ---------- Асинхронні джерела даних ----------

    static async Task<List<Offer>> LoadTehnoMarketAsync(CancellationToken ct = default)
    {
        await Task.Delay(1000, ct);
        return new List<Offer>
        {
            new("ТехноМаркет", "Lenovo IdeaPad 3", "Ноутбуки", 24999m, true),
            new("ТехноМаркет", "Acer Aspire 5", "Ноутбуки", 26499m, true),
            new("ТехноМаркет", "ASUS VivoBook 15", "Ноутбуки", 23999m, false),
            new("ТехноМаркет", "Samsung Galaxy A55", "Смартфони", 18999m, true),
            new("ТехноМаркет", "Xiaomi Redmi Note 13", "Смартфони", 8499m, true),
            new("ТехноМаркет", "Apple iPhone 13", "Смартфони", 21999m, false),
            new("ТехноМаркет", "Logitech M185", "Аксесуари", 399m, true),
            new("ТехноМаркет", "JBL Tune 510BT", "Аксесуари", 1599m, true)
        };
    }

    static async Task<List<Offer>> LoadCyfraPlusAsync(CancellationToken ct = default)
    {
        await Task.Delay(1500, ct);
        return new List<Offer>
        {
            new("ЦифраПлюс", "Lenovo IdeaPad 3", "Ноутбуки", 24499m, true),
            new("ЦифраПлюс", "Acer Aspire 5", "Ноутбуки", 27200m, true),
            new("ЦифраПлюс", "ASUS VivoBook 15", "Ноутбуки", 24500m, true),
            new("ЦифраПлюс", "Samsung Galaxy A55", "Смартфони", 19299m, true),
            new("ЦифраПлюс", "Apple iPhone 13", "Смартфони", 22499m, false),
            new("ЦифраПлюс", "Logitech M185", "Аксесуари", 429m, true),
            new("ЦифраПлюс", "JBL Tune 510BT", "Аксесуари", 1499m, false),
            new("ЦифраПлюс", "Baseus Powerbank 20000", "Аксесуари", 1399m, true)
        };
    }

    static async Task<List<Offer>> LoadElektrosvitAsync(CancellationToken ct = default)
    {
        await Task.Delay(1200, ct);
        return new List<Offer>
        {
            new("Електросвіт", "Lenovo IdeaPad 3", "Ноутбуки", 25199m, false),
            new("Електросвіт", "Acer Aspire 5", "Ноутбуки", 26999m, false),
            new("Електросвіт", "ASUS VivoBook 15", "Ноутбуки", 23499m, true),
            new("Електросвіт", "Samsung Galaxy A55", "Смартфони", 18499m, true),
            new("Електросвіт", "Xiaomi Redmi Note 13", "Смартфони", 8299m, true),
            new("Електросвіт", "Apple iPhone 13", "Смартфони", 21499m, false),
            new("Електросвіт", "Logitech M185", "Аксесуари", 379m, true),
            new("Електросвіт", "JBL Tune 510BT", "Аксесуари", 1649m, true),
            new("Електросвіт", "Baseus Powerbank 20000", "Аксесуари", 1299m, true)
        };
    }

    static async Task LoadConcurrentAsync()
    {
        Console.WriteLine("Паралельне завантаження...");
        var sw = Stopwatch.StartNew();

        Task<List<Offer>> t1 = LoadTehnoMarketAsync();
        Task<List<Offer>> t2 = LoadCyfraPlusAsync();
        Task<List<Offer>> t3 = LoadElektrosvitAsync();

        List<Offer>[] results = await Task.WhenAll(t1, t2, t3);
        _offers = results.SelectMany(r => r).ToList();

        sw.Stop();
        Console.WriteLine($"Завантажено пропозицій: {_offers.Count}. Час: {sw.ElapsedMilliseconds} мс.");
    }

    static async Task LoadSequentialAsync()
    {
        Console.WriteLine("Послідовне завантаження...");
        var sw = Stopwatch.StartNew();

        var all = new List<Offer>();
        all.AddRange(await LoadTehnoMarketAsync());
        all.AddRange(await LoadCyfraPlusAsync());
        all.AddRange(await LoadElektrosvitAsync());
        _offers = all;

        sw.Stop();
        Console.WriteLine($"Завантажено пропозицій: {_offers.Count}. Час: {sw.ElapsedMilliseconds} мс.");
    }

    // ---------- LINQ-запити ----------

    static bool EnsureLoaded()
    {
        if (_offers.Count == 0)
        {
            Console.WriteLine("Дані не завантажено. Спочатку виберіть пункт 2 або 3.");
            return false;
        }
        return true;
    }

    static List<ReportItem> BuildCheapestReport()
    {
        return _offers
            .GroupBy(o => o.Product)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                if (!g.Any(o => o.InStock))
                {
                    return new ReportItem(g.Key, null, null, "немає в наявності");
                }

                Offer best = g.Where(o => o.InStock).MinBy(o => o.Price)!;
                return new ReportItem(g.Key, best.Shop, best.Price, "в наявності");
            })
            .ToList();
    }

    static void ShowCheapest()
    {
        if (!EnsureLoaded()) return;

        Console.WriteLine("Найдешевша пропозиція (лише в наявності):");
        foreach (ReportItem item in BuildCheapestReport())
        {
            if (item.Price is null)
            {
                Console.WriteLine($"- {item.Product}: {item.Status}");
            }
            else
            {
                Console.WriteLine($"- {item.Product}: {item.Price:0.##} грн ({item.Shop})");
            }
        }
    }

    static void ShowCategoryStats()
    {
        if (!EnsureLoaded()) return;

        var stats = _offers
            .GroupBy(o => o.Category)
            .Select(g => new
            {
                Category = g.Key,
                Count = g.Count(),
                Min = g.Min(o => o.Price),
                Avg = g.Average(o => o.Price),
                Max = g.Max(o => o.Price)
            })
            .OrderBy(s => s.Category);

        Console.WriteLine("Статистика по категоріях:");
        foreach (var s in stats)
        {
            Console.WriteLine($"- {s.Category}: {s.Count} пропозицій, мін. {s.Min:0.##}, сер. {s.Avg:0.##}, макс. {s.Max:0.##} грн");
            if (s.Min > s.Max)
            {
                Console.WriteLine("  Увага: мінімум більший за максимум, дані некоректні.");
            }
        }
    }

    static void ShowPriceRange()
    {
        if (!EnsureLoaded()) return;

        decimal min = ReadDecimal("Мінімальна ціна: ");
        decimal max = ReadDecimal("Максимальна ціна: ");

        if (min > max)
        {
            Console.WriteLine("Мінімальна ціна більша за максимальну. Значення поміняно місцями.");
            (min, max) = (max, min);
        }

        var query = from o in _offers
                    where o.Price >= min && o.Price <= max
                    orderby o.Price, o.Shop
                    select o;

        var list = query.ToList();
        if (list.Count == 0)
        {
            Console.WriteLine("Нічого не знайдено.");
            return;
        }

        foreach (Offer o in list)
        {
            string stock = o.InStock ? "в наявності" : "немає";
            Console.WriteLine($"- {o.Price:0.##} грн | {o.Shop} | {o.Product} ({stock})");
        }
    }

    static void ShowWishList()
    {
        if (!EnsureLoaded()) return;

        var matches = from w in WishList
                      join o in _offers.Where(x => x.InStock)
                          on w.Product equals o.Product
                      where o.Price <= w.MaxPrice
                      orderby w.Product, o.Price
                      select new { w.Product, w.MaxPrice, o.Shop, o.Price };

        var list = matches.ToList();

        foreach (WishItem w in WishList)
        {
            Console.WriteLine($"{w.Product} (до {w.MaxPrice:0.##} грн):");
            var found = list.Where(m => m.Product == w.Product).ToList();
            if (!found.Any())
            {
                Console.WriteLine("  немає підходящих пропозицій");
                continue;
            }
            foreach (var m in found)
            {
                Console.WriteLine($"  {m.Shop}: {m.Price:0.##} грн");
            }
        }
    }

    // ---------- Збереження у JSON ----------

    static async Task SaveReportAsync(string path)
    {
        if (!EnsureLoaded()) return;

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        try
        {
            await using FileStream stream = File.Create(path);
            await JsonSerializer.SerializeAsync(stream, BuildCheapestReport(), options);
            Console.WriteLine($"Звіт збережено у файл {path}.");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Помилка збереження: {ex.Message}");
        }
    }

    // ---------- Допоміжні методи введення ----------

    static decimal ReadDecimal(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (decimal.TryParse(input, out decimal value) && value >= 0)
            {
                return value;
            }

            Console.WriteLine("Некоректне значення. Введіть невід'ємне число.");
        }
    }

    static int ReadInt(string prompt, int min, int max)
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
