using System;
using System.Collections.Generic;
using System.Threading.Tasks;

// =======================
// 1) STRATEGY: Travel Booking
// =======================

public interface ICostCalculationStrategy
{
    double CalculateCost(double distanceKm, int passengers, string serviceClass, bool hasBaggage, bool hasInsurance);
}

public class PlaneStrategy : ICostCalculationStrategy
{
    public double CalculateCost(double distanceKm, int passengers, string serviceClass, bool hasBaggage, bool hasInsurance)
    {
        double pricePerKm = 0.50;         // базовый тариф
        double fuelTaxPerKm = 0.05;       // сборы

        double basePart = distanceKm * pricePerKm;
        double taxPart = distanceKm * fuelTaxPerKm;

        if (serviceClass == "business") basePart *= 2.0;

        double extras = 0;
        if (hasBaggage) extras += 25;     // фикс. багаж
        if (hasInsurance) extras += 10;   // фикс. страховка

        return (basePart + taxPart + extras) * passengers;
    }
}

public class TrainStrategy : ICostCalculationStrategy
{
    public double CalculateCost(double distanceKm, int passengers, string serviceClass, bool hasBaggage, bool hasInsurance)
    {
        double pricePerKm = 0.30;
        double basePart = distanceKm * pricePerKm;

        if (serviceClass == "business") basePart *= 1.5;

        double extras = 5;                // вокзальный сбор
        if (hasBaggage) extras += 10;
        if (hasInsurance) extras += 7;

        return (basePart + extras) * passengers;
    }
}

public class BusStrategy : ICostCalculationStrategy
{
    public double CalculateCost(double distanceKm, int passengers, string serviceClass, bool hasBaggage, bool hasInsurance)
    {
        double pricePerKm = 0.20;
        double basePart = distanceKm * pricePerKm;

        if (serviceClass == "business") basePart *= 1.2; // условный “комфорт+”

        double extras = 0;
        if (hasBaggage) extras += 5;
        if (hasInsurance) extras += 3;

        return (basePart + extras) * passengers;
    }
}

public class TravelBookingContext
{
    private ICostCalculationStrategy _strategy; // C# 7.3: без ?

    public void SetStrategy(ICostCalculationStrategy strategy)
    {
        _strategy = strategy;
    }

    public double GetCost(
        double distanceKm,
        int passengers,
        string serviceClass,
        bool hasBaggage,
        bool hasInsurance,
        int childrenCount,
        int pensionersCount,
        double promoDiscount // 0.10 = 10%
    )
    {
        if (_strategy == null) throw new Exception("Стратегия не выбрана!");
        Validate(distanceKm, passengers, serviceClass, childrenCount, pensionersCount, promoDiscount);

        double fullCost = _strategy.CalculateCost(distanceKm, passengers, serviceClass, hasBaggage, hasInsurance);

        // Скидки по пассажирам:
        // дети 30%, пенсионеры 20% (от средней цены за пассажира)
        double perPassenger = fullCost / passengers;

        double privilegeDiscount = 0;
        privilegeDiscount += perPassenger * childrenCount * 0.30;
        privilegeDiscount += perPassenger * pensionersCount * 0.20;

        double afterPrivileges = fullCost - privilegeDiscount;

        // промокод применяем к итоговой сумме
        double afterPromo = afterPrivileges - (afterPrivileges * promoDiscount);

        return Math.Round(afterPromo, 2);
    }

    private void Validate(double distanceKm, int passengers, string serviceClass, int children, int pensioners, double promoDiscount)
    {
        if (distanceKm <= 0) throw new ArgumentException("Расстояние должно быть > 0");
        if (passengers <= 0) throw new ArgumentException("Пассажиры должны быть > 0");

        if (serviceClass == null) serviceClass = "";
        serviceClass = serviceClass.Trim().ToLower();

        if (serviceClass != "econom" && serviceClass != "business")
            throw new ArgumentException("Класс должен быть econom или business");

        if (children < 0 || pensioners < 0)
            throw new ArgumentException("Количество льготников не может быть отрицательным");

        if (children + pensioners > passengers)
            throw new ArgumentException("Льготников не может быть больше, чем пассажиров");

        if (promoDiscount < 0 || promoDiscount > 0.9)
            throw new ArgumentException("Скидка должна быть в диапазоне 0..0.9");
    }
}

// =======================
// 2) OBSERVER: Stock Exchange
// =======================

public interface IObserver
{
    void Update(string stock, double price);
}

public interface ISubject
{
    void Subscribe(string stock, IObserver observer);
    void Unsubscribe(string stock, IObserver observer);
}

public class StockExchange : ISubject
{
    private readonly Dictionary<string, List<IObserver>> _observers = new Dictionary<string, List<IObserver>>();
    private readonly Dictionary<string, double> _prices = new Dictionary<string, double>();

    public void Subscribe(string stock, IObserver observer)
    {
        if (string.IsNullOrWhiteSpace(stock)) throw new ArgumentException("Тикер пустой");
        if (observer == null) throw new ArgumentException("Наблюдатель null");

        if (!_observers.ContainsKey(stock))
            _observers[stock] = new List<IObserver>();

        if (!_observers[stock].Contains(observer))
            _observers[stock].Add(observer);

        Console.WriteLine("[LOG] Подписка: " + observer.GetType().Name + " -> " + stock);
    }

    public void Unsubscribe(string stock, IObserver observer)
    {
        if (string.IsNullOrWhiteSpace(stock)) return;
        if (observer == null) return;

        if (_observers.ContainsKey(stock))
        {
            _observers[stock].Remove(observer);
            Console.WriteLine("[LOG] Отписка: " + observer.GetType().Name + " -> " + stock);
        }
    }

    public void SetPrice(string stock, double price)
    {
        if (string.IsNullOrWhiteSpace(stock)) throw new ArgumentException("Тикер пустой");
        if (price <= 0) throw new ArgumentException("Цена должна быть > 0");

        _prices[stock] = price;
        Notify(stock);
    }

    private void Notify(string stock)
    {
        if (!_observers.ContainsKey(stock)) return;
        if (!_prices.ContainsKey(stock)) return;

        double price = _prices[stock];

        for (int i = 0; i < _observers[stock].Count; i++)
        {
            _observers[stock][i].Update(stock, price);
        }
    }

    public string Report()
    {
        List<string> lines = new List<string>();
        foreach (var kv in _observers)
        {
            lines.Add("Акция " + kv.Key + ": подписчиков = " + kv.Value.Count);
            for (int i = 0; i < kv.Value.Count; i++)
                lines.Add("  - " + kv.Value[i].GetType().Name);
        }
        return string.Join(Environment.NewLine, lines.ToArray());
    }
}

public class Trader : IObserver
{
    public string Name { get; private set; }

    public Trader(string name)
    {
        Name = name;
    }

    public void Update(string stock, double price)
    {
        Console.WriteLine(Name + ": " + stock + " новая цена = " + price);
    }
}

public class TradingRobot : IObserver
{
    public string RobotName { get; private set; }
    public double BuyBelow { get; private set; }
    public double SellAbove { get; private set; }

    public TradingRobot(string robotName, double buyBelow, double sellAbove)
    {
        RobotName = robotName;
        BuyBelow = buyBelow;
        SellAbove = sellAbove;
    }

    public void Update(string stock, double price)
    {
        if (price <= BuyBelow)
            Console.WriteLine(RobotName + ": BUY " + stock + " (цена " + price + " <= " + BuyBelow + ")");
        else if (price >= SellAbove)
            Console.WriteLine(RobotName + ": SELL " + stock + " (цена " + price + " >= " + SellAbove + ")");
        else
            Console.WriteLine(RobotName + ": HOLD " + stock + " (цена " + price + ")");
    }
}

// асинхронный наблюдатель (имитация реального времени)
public class EmailNotifier : IObserver
{
    private readonly string _email;

    public EmailNotifier(string email)
    {
        _email = email;
    }

    public void Update(string stock, double price)
    {
        // fire-and-forget
        Task.Run(async () =>
        {
            await Task.Delay(250);
            Console.WriteLine("[EMAIL -> " + _email + "] " + stock + " = " + price);
        });
    }
}

// =======================
// MAIN
// =======================

public class Program
{
    public static void Main()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("Выберите часть:");
            Console.WriteLine("1 - Стратегия (Travel Booking)");
            Console.WriteLine("2 - Наблюдатель (Stock Exchange)");
            Console.WriteLine("0 - Выход");
            Console.Write(">> ");

            string menu = ReadNonNull();
            menu = menu.Trim();

            if (menu == "0") return;

            try
            {
                if (menu == "1") RunStrategyDemo();
                else if (menu == "2") RunObserverDemo();
                else Console.WriteLine("Неверный выбор.");
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ОШИБКА] " + ex.Message);
            }
        }
    }

    private static void RunStrategyDemo()
    {
        Console.WriteLine("\n=== Travel Booking (Strategy) ===");

        TravelBookingContext context = new TravelBookingContext();

        Console.WriteLine("Выберите транспорт: 1-самолет, 2-поезд, 3-автобус");
        Console.Write(">> ");
        int choice = ReadInt();

        if (choice == 1) context.SetStrategy(new PlaneStrategy());
        else if (choice == 2) context.SetStrategy(new TrainStrategy());
        else if (choice == 3) context.SetStrategy(new BusStrategy());
        else throw new Exception("Нет такой стратегии транспорта.");

        Console.Write("Расстояние (км): ");
        double distance = ReadDouble();

        Console.Write("Пассажиры: ");
        int passengers = ReadInt();

        Console.Write("Класс (econom/business): ");
        string serviceClass = ReadNonNull().Trim().ToLower();

        Console.Write("Есть багаж? (y/n): ");
        bool baggage = ReadYesNo();

        Console.Write("Страховка? (y/n): ");
        bool insurance = ReadYesNo();

        Console.Write("Дети (кол-во): ");
        int children = ReadInt();

        Console.Write("Пенсионеры (кол-во): ");
        int pensioners = ReadInt();

        Console.Write("Промо-скидка (например 0.1 = 10%): ");
        double promoDiscount = ReadDouble();

        double cost = context.GetCost(distance, passengers, serviceClass, baggage, insurance, children, pensioners, promoDiscount);
        Console.WriteLine("ИТОГО стоимость поездки: " + cost);
    }

    private static void RunObserverDemo()
    {
        Console.WriteLine("\n=== Stock Exchange (Observer) ===");

        StockExchange exchange = new StockExchange();

        Trader trader1 = new Trader("Mansur");
        Trader trader2 = new Trader("Aruzhan");
        TradingRobot robot = new TradingRobot("Bot-X", 95, 120);
        EmailNotifier email = new EmailNotifier("notify@example.com");

        exchange.Subscribe("AAPL", trader1);
        exchange.Subscribe("AAPL", robot);
        exchange.Subscribe("AAPL", email);

        exchange.Subscribe("TSLA", trader2);
        exchange.Subscribe("TSLA", robot);

        exchange.SetPrice("AAPL", 110);
        exchange.SetPrice("TSLA", 90);
        exchange.SetPrice("AAPL", 94);
        exchange.SetPrice("TSLA", 130);

        exchange.Unsubscribe("AAPL", trader1);
        exchange.SetPrice("AAPL", 140);

        Console.WriteLine("\n--- REPORT ---");
        Console.WriteLine(exchange.Report());

        // чтобы успели async уведомления “письма”
        Task.Delay(800).Wait();
    }

    // ===== Helpers (C# 7.3 safe) =====

    private static string ReadNonNull()
    {
        string s = Console.ReadLine();
        return s ?? "";
    }

    private static int ReadInt()
    {
        while (true)
        {
            string s = ReadNonNull().Trim();
            int value;
            if (int.TryParse(s, out value)) return value;
            Console.Write("Введите целое число: ");
        }
    }

    private static double ReadDouble()
    {
        while (true)
        {
            string s = ReadNonNull().Trim().Replace(',', '.');
            double value;
            if (double.TryParse(s, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out value))
                return value;

            Console.Write("Введите число: ");
        }
    }

    private static bool ReadYesNo()
    {
        while (true)
        {
            string s = ReadNonNull().Trim().ToLower();
            if (s == "y" || s == "yes" || s == "да" || s == "d") return true;
            if (s == "n" || s == "no" || s == "нет" || s == "nеt") return false;
            Console.Write("Введите y/n: ");
        }
    }
}