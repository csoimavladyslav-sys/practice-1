using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Структура, що описує товар (Вимога: використання struct).
/// </summary>
struct Product
{
    public int Id;
    public string Name;
    public double Price;

    public Product(int id, string name, double price)
    {
        Id = id;
        Name = name;
        Price = price;
    }

    /// <summary>
    /// Форматування даних для запису у CSV.
    /// </summary>
    public override string ToString() => $"{Id},{Name},{Price}";
}

/// <summary>
/// Структура, що описує користувача.
/// </summary>
struct User
{
    public int Id;
    public string Email;
    public string PasswordHash;

    public User(int id, string email, string passwordHash)
    {
        Id = id;
        Email = email;
        PasswordHash = passwordHash;
    }
}

class Program
{
    // Шляхи до файлів
    const string MenuFile = "menu.csv";
    const string UsersFile = "users.csv";
    const string MenuHeader = "Id,Name,Price";
    const string UsersHeader = "Id,Email,PasswordHash";

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        // Ініціалізація файлів та перевірка шапок (Вимога: System.IO)
        EnsureFileExists(MenuFile, MenuHeader);
        EnsureFileExists(UsersFile, UsersHeader);

        // Спроба входу
        if (!LoginSystem())
        {
            Console.WriteLine("Доступ заборонено. Програма завершується.");
            return;
        }

        // Початкове наповнення, якщо файл меню порожній
        if (GetProducts().Count == 0) InitMenu();

        int choice;
        do
        {
            Console.Clear();
            Console.WriteLine("=== Кафе-бар Vafelka (File System) ===\n");
            Console.WriteLine("1. Меню та оформлення замовлення");
            Console.WriteLine("2. Вивести меню (Read)");
            Console.WriteLine("3. Додати елемент (Create)");
            Console.WriteLine("4. Редагувати елемент (Update)"); // Додано для CRUD
            Console.WriteLine("5. Пошук (Read/Search)");
            Console.WriteLine("6. Видалення (Delete)");
            Console.WriteLine("7. Сортування");
            Console.WriteLine("8. Статистика");
            Console.WriteLine("0. Вихід");

            Console.Write("\nВаш вибір: ");
            int.TryParse(Console.ReadLine(), out choice);

            switch (choice)
            {
                case 1: MakeOrder(); break;
                case 2: ShowTable(); break;
                case 3: AddProduct(); break;
                case 4: EditProduct(); break; // Новий функціонал
                case 5: Search(); break;
                case 6: Delete(); break;
                case 7: SortMenu(); break;
                case 8: Statistics(); break;
            }

            if (choice != 0) Pause();
        }
        while (choice != 0);
    }

    // ===== РОБОТА З ФАЙЛАМИ ТА ДОПОМІЖНІ МЕТОДИ =====

    /// <summary>
    /// Перевіряє наявність файлу. Якщо немає — створює з заголовком.
    /// </summary>
    static void EnsureFileExists(string path, string header)
    {
        if (!File.Exists(path) || new FileInfo(path).Length == 0)
            File.WriteAllText(path, header + Environment.NewLine);
    }

    /// <summary>
    /// Зчитує список продуктів з файлу (Вимога: Динамічність).
    /// </summary>
    /// <returns>Список структур Product.</returns>
    static List<Product> GetProducts()
    {
        var list = new List<Product>(); // Використання колекції List<T>
        try
        {
            var lines = File.ReadAllLines(MenuFile).Skip(1);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split(',');
                if (p.Length == 3 && int.TryParse(p[0], out int id) && double.TryParse(p[2], out double price))
                    list.Add(new Product(id, p[1], price));
            }
        }
        catch { /* Ігноруємо пошкоджені дані */ }
        return list;
    }

    /// <summary>
    /// Зчитує користувачів з файлу у список структур.
    /// </summary>
    static List<User> GetUsers()
    {
        var list = new List<User>();
        try
        {
            var lines = File.ReadAllLines(UsersFile).Skip(1);
            foreach (var line in lines)
            {
                var p = line.Split(',');
                if (p.Length == 3 && int.TryParse(p[0], out int id))
                {
                    list.Add(new User(id, p[1].Trim().ToLower(), p[2].Trim()));
                }
            }
        }
        catch { }
        return list;
    }

    /// <summary>
    /// Генерує новий унікальний ID на основі останнього запису у файлі.
    /// </summary>
    static int GenerateId(string path)
    {
        int max = 0;
        if (!File.Exists(path)) return 1;

        var lines = File.ReadAllLines(path).Skip(1);
        foreach (var line in lines)
        {
            var parts = line.Split(',');
            if (parts.Length > 0 && int.TryParse(parts[0], out int id))
                if (id > max) max = id;
        }
        return max + 1;
    }

    // ===== АВТОРИЗАЦІЯ ТА РЕЄСТРАЦІЯ =====

    static bool LoginSystem()
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine("=== Вхід у систему ===");
            Console.WriteLine("1. Вхід");
            Console.WriteLine("2. Реєстрація");
            Console.WriteLine("0. Вихід з програми");
            Console.Write("Ваш вибір: ");
            
            string mode = Console.ReadLine();

            if (mode == "0") return false;

            if (mode == "2")
            {
                RegisterUser();
                continue;
            }

            if (mode == "1")
            {
                Console.Write("Email: ");
                string email = Console.ReadLine()?.Trim().ToLower(); 
                Console.Write("Пароль: ");
                string pass = Console.ReadLine();

                string inputHash = GetHash(pass);
                
                // Використовуємо структуру User для перевірки
                List<User> users = GetUsers();
                bool isFound = users.Any(u => u.Email == email && u.PasswordHash == inputHash);

                if (isFound)
                {
                    Console.WriteLine("Успішний вхід!");
                    Pause();
                    return true;
                }
                else
                {
                    Console.WriteLine("Невірний логін або пароль!");
                    Pause();
                }
            }
        }
    }

    static void RegisterUser()
    {
        Console.Clear();
        Console.WriteLine("=== Реєстрація ===");
        Console.Write("Введіть Email: ");
        string email = Console.ReadLine()?.Trim().ToLower();

        if (string.IsNullOrEmpty(email)) return;

        // Перевірка унікальності через список структур
        List<User> users = GetUsers();
        if (users.Any(u => u.Email == email))
        {
            Console.WriteLine("Цей Email вже зареєстрований!");
            Pause();
            return;
        }

        Console.Write("Введіть Пароль: ");
        string passRaw = Console.ReadLine();
        if (string.IsNullOrEmpty(passRaw)) return;

        string passHash = GetHash(passRaw);
        int id = GenerateId(UsersFile);
        
        File.AppendAllText(UsersFile, $"{id},{email},{passHash}" + Environment.NewLine);
        Console.WriteLine("Реєстрація успішна! Тепер увійдіть (пункт 1).");
        Pause();
    }

    /// <summary>
    /// Хешування пароля (SHA256).
    /// </summary>
    static string GetHash(string input)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            return Convert.ToBase64String(bytes);
        }
    }

    // ===== МЕТОДИ CRUD (Create, Read, Update, Delete) =====

    /// <summary>
    /// Ініціалізація початкового меню.
    /// </summary>
    static void InitMenu()
    {
        var initial = new List<Product>
        {
            new Product(1, "Бургер", 120),
            new Product(2, "Картопля фрі", 55),
            new Product(3, "Піцца", 180),
            new Product(4, "Кока-кола", 35),
            new Product(5, "Кава", 45),
            new Product(6, "Коньяк", 75)
        };
        File.WriteAllLines(MenuFile, new[] { MenuHeader }.Concat(initial.Select(p => p.ToString())));
    }

    /// <summary>
    /// Оформлення замовлення (логіка бізнесу).
    /// </summary>
    static void MakeOrder()
    {
        Console.Clear();
        var menu = GetProducts();
        if (menu.Count == 0) { Console.WriteLine("Меню порожнє."); return; }

        for (int i = 0; i < menu.Count; i++)
            Console.WriteLine($"{i}. {menu[i].Name} - {menu[i].Price} грн");

        double total = 0;
        for (int i = 0; i < menu.Count; i++)
        {
            Console.Write($"Кількість \"{menu[i].Name}\": ");
            int.TryParse(Console.ReadLine(), out int qty);
            if (qty > 0) total += qty * menu[i].Price;
        }

        if (total == 0) return;

        double discount = new Random().Next(5, 16);
        double finalSum = total * (1 - discount / 100);
        Console.WriteLine($"\nСума: {total} грн | Знижка: {discount}% | Разом: {finalSum:F2} грн");
    }

    /// <summary>
    /// Виведення таблиці (Read).
    /// </summary>
    static void ShowTable()
    {
        var menu = GetProducts();
        Console.WriteLine("\nID  Назва             Ціна");
        Console.WriteLine("----------------------------");
        foreach (var p in menu)
            Console.WriteLine($"{p.Id,-3} {p.Name,-15} {p.Price,6} грн");
    }

    /// <summary>
    /// Додавання нового товару (Create).
    /// </summary>
    static void AddProduct()
    {
        try
        {
            int id = GenerateId(MenuFile);
            Console.Write("Назва: ");
            string name = Console.ReadLine();
            Console.Write("Ціна: ");
            if (double.TryParse(Console.ReadLine(), out double price))
            {
                // Запис безпосередньо у файл
                File.AppendAllText(MenuFile, $"{id},{name},{price}" + Environment.NewLine);
                Console.WriteLine("Товар додано у файл!");
            }
        }
        catch { Console.WriteLine("Помилка запису."); }
    }

    /// <summary>
    /// Редагування товару (Update).
    /// </summary>
    static void EditProduct()
    {
        Console.Write("Введіть ID товару для редагування: ");
        if (int.TryParse(Console.ReadLine(), out int idToEdit))
        {
            var menu = GetProducts();
            int index = menu.FindIndex(p => p.Id == idToEdit);

            if (index != -1)
            {
                Product p = menu[index]; // Копіюємо структуру
                Console.WriteLine($"Редагуємо: {p.Name} ({p.Price} грн)");
                
                Console.Write("Нова назва (Enter - залишити стару): ");
                string newName = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(newName)) p.Name = newName;

                Console.Write("Нова ціна (Enter - залишити стару): ");
                string newPriceStr = Console.ReadLine();
                if (double.TryParse(newPriceStr, out double newPrice)) p.Price = newPrice;

                menu[index] = p; // Оновлюємо структуру в списку

                // Повний перезапис файлу
                File.WriteAllLines(MenuFile, new[] { MenuHeader }.Concat(menu.Select(x => x.ToString())));
                Console.WriteLine("Товар оновлено!");
            }
            else
            {
                Console.WriteLine("Товар з таким ID не знайдено.");
            }
        }
    }

    /// <summary>
    /// Пошук товару (Search).
    /// </summary>
    static void Search()
    {
        Console.Write("Пошук за назвою: ");
        string key = Console.ReadLine().ToLower();
        var results = GetProducts().Where(p => p.Name.ToLower().Contains(key));

        foreach (var p in results)
            Console.WriteLine($"{p.Id} | {p.Name} | {p.Price} грн");
    }

    /// <summary>
    /// Видалення товару (Delete).
    /// </summary>
    static void Delete()
    {
        Console.Write("Введіть ID для видалення: ");
        if (int.TryParse(Console.ReadLine(), out int idToDelete))
        {
            var menu = GetProducts();
            int initialCount = menu.Count;
            menu.RemoveAll(p => p.Id == idToDelete);

            if (menu.Count < initialCount)
            {
                File.WriteAllLines(MenuFile, new[] { MenuHeader }.Concat(menu.Select(p => p.ToString())));
                Console.WriteLine("Видалено успішно.");
            }
            else Console.WriteLine("ID не знайдено.");
        }
    }

    /// <summary>
    /// Сортування списку товарів.
    /// </summary>
    static void SortMenu()
    {
        var menu = GetProducts();
        Console.WriteLine("1 - За ціною (вбудоване)\n2 - Бульбашкове");
        string c = Console.ReadLine();

        if (c == "1") menu = menu.OrderBy(p => p.Price).ToList();
        else menu = BubbleSortList(menu);

        File.WriteAllLines(MenuFile, new[] { MenuHeader }.Concat(menu.Select(p => p.ToString())));
        Console.WriteLine("Файл меню відсортовано.");
    }

    /// <summary>
    /// Алгоритм сортування бульбашкою для структур.
    /// </summary>
    static List<Product> BubbleSortList(List<Product> list)
    {
        for (int i = 0; i < list.Count - 1; i++)
            for (int j = 0; j < list.Count - i - 1; j++)
                if (list[j].Price > list[j + 1].Price)
                {
                    var temp = list[j];
                    list[j] = list[j + 1];
                    list[j + 1] = temp;
                }
        return list;
    }

    /// <summary>
    /// Виведення статистики.
    /// </summary>
    static void Statistics()
    {
        var menu = GetProducts();
        if (menu.Count == 0) return;

        double min = menu.Min(p => p.Price);
        double max = menu.Max(p => p.Price);
        double sum = menu.Sum(p => p.Price);

        Console.WriteLine($"Кількість товарів: {menu.Count}");
        Console.WriteLine($"Найдешевший: {min} грн");
        Console.WriteLine($"Найдорожчий: {max} грн");
        Console.WriteLine($"Загальна вартість: {sum} грн");
        Console.WriteLine($"Середній чек: {sum / menu.Count:F2} грн");
    }

    static void Pause()
    {
        Console.WriteLine("\nНатисніть Enter для продовження...");
        Console.ReadLine();
    }
}
