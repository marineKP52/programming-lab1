using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace DeviceManagement
{
    // ======================= ІНТЕРФЕЙСИ =======================
    interface IPowerControllable
    {
        bool IsOn { get; }
        void TurnOn();
        void TurnOff();
        void Reset();            // "м'яке" перезавантаження: вимкнути + увімкнути
    }

    interface IDiagnosable
    {
        string GetReport();
        void Reset();            // скидання лічильника помилок (інший зміст, те саме ім'я!)
    }

    // ======================= АБСТРАКТНИЙ КЛАС =======================
    // Реалізує ДВА інтерфейси одночасно.
    abstract class ComputerDevice : IPowerControllable, IDiagnosable
    {
        // private: деталі, які не повинні змінюватись ззовні
        private static int _counter;
        private double _temperature = 25;
        private int _errorCount;

        // protected: доступно нащадкам (вони використовують ім'я в Work/GetReport)
        protected readonly string Name;

        // public: частина публічного контракту
        public int Id { get; }
        public bool IsOn { get; private set; }   // читати може будь-хто, змінювати - лише сам пристрій

        // internal: лише для цієї збірки (наприклад, для менеджера)
        internal int ErrorCount => _errorCount;

        // ---- статичний конструктор: виконується один раз перед першим використанням класу ----
        static ComputerDevice()
        {
            _counter = 0;
            Console.WriteLine("[static ctor] ComputerDevice: лічильник Id ініціалізовано");
        }

        // ---- конструктор за замовчанням ----
        protected ComputerDevice() : this("Невідомий пристрій")
        {
            Console.WriteLine("  [ctor] ComputerDevice()");
        }

        // ---- конструктор з параметрами ----
        protected ComputerDevice(string name)
        {
            Id = ++_counter;
            Name = name;
            Console.WriteLine($"  [ctor] ComputerDevice(\"{name}\"), Id={Id}");
        }

        // ---- ВЛАСТИВІСТЬ з перевіркою значення ----
        // Не дає записати нереальну температуру (наприклад, при збої датчика),
        // а кожне некоректне значення враховується як помилка пристрою.
        public double Temperature
        {
            get => _temperature;
            set
            {
                if (value < -50 || value > 150)
                {
                    RegisterError();
                    throw new ArgumentOutOfRangeException(nameof(value), "Температура поза діапазоном -50..150 °C");
                }
                _temperature = value;
            }
        }

        public abstract int PowerWatts { get; }      // абстрактна властивість
        public abstract string Work();               // абстрактний метод

        // virtual: нащадки можуть розширити поведінку
        public virtual void TurnOn()
        {
            IsOn = true;
            Console.WriteLine($"  {Name}: увімкнено");
        }

        public void TurnOff()
        {
            IsOn = false;
            Console.WriteLine($"  {Name}: вимкнено");
        }

        public virtual string GetReport() =>
            $"#{Id} {Name}: {(IsOn ? "ON" : "OFF")}, T={_temperature}°C, помилок={_errorCount}";

        protected void RegisterError() => _errorCount++;

        // ---- EXPLICIT implementation: однакове ім'я Reset() у двох інтерфейсах ----
        void IPowerControllable.Reset()
        {
            Console.WriteLine($"  {Name}: перезавантаження");
            TurnOff();
            TurnOn();
        }

        void IDiagnosable.Reset()
        {
            _errorCount = 0;
            _temperature = 25;
            Console.WriteLine($"  {Name}: діагностику скинуто");
        }
    }

    // ======================= НАЩАДКИ =======================
    class Computer : ComputerDevice
    {
        private readonly int _cores;
        public int RamGb { get; }

        public Computer() : this("ПК", 4, 8)
        {
            Console.WriteLine("  [ctor] Computer()");
        }

        public Computer(string name, int cores, int ramGb) : base(name)
        {
            _cores = cores;
            RamGb = ramGb;
            Console.WriteLine($"  [ctor] Computer(\"{name}\", {cores}, {ramGb})");
        }

        public override int PowerWatts => 50 + _cores * 15;
        public override string Work() => $"{Name}: виконує обчислення на {_cores} ядрах";
    }

    sealed class Server : Computer
    {
        public Server() : this("Сервер", 16, 128)
        {
            Console.WriteLine("  [ctor] Server()");
        }

        public Server(string name, int cores, int ramGb) : base(name, cores, ramGb)
        {
            Console.WriteLine($"  [ctor] Server(\"{name}\")");
        }

        public override void TurnOn()
        {
            base.TurnOn();
            Console.WriteLine($"  {Name}: запуск служб...");
        }

        public override string Work() => $"{Name}: обслуговує запити клієнтів";
    }

    class Printer : ComputerDevice
    {
        private int _ink = 100;

        // Властивість з обмеженням 0..100
        public int InkPercent
        {
            get => _ink;
            set => _ink = Math.Clamp(value, 0, 100);
        }

        public Printer() : this("Принтер") { }
        public Printer(string name) : base(name)
        {
            Console.WriteLine($"  [ctor] Printer(\"{name}\")");
        }

        public override int PowerWatts => 30;
        public override string Work() => InkPercent > 0 ? $"{Name}: друкує" : $"{Name}: немає чорнила!";
        public override string GetReport() => base.GetReport() + $", чорнило={InkPercent}%";
    }

    class Router : ComputerDevice
    {
        public string IpAddress { get; }

        public Router(string name, string ip) : base(name)
        {
            IpAddress = ip;
            Console.WriteLine($"  [ctor] Router(\"{name}\", {ip})");
        }

        public override int PowerWatts => 12;
        public override string Work() => $"{Name} ({IpAddress}): маршрутизує трафік";
    }

    // ======================= ПРИВАТНИЙ КОНСТРУКТОР: одинак (Singleton) =======================
    sealed class DeviceManager
    {
        private static DeviceManager _instance;
        private readonly List<ComputerDevice> _devices = new List<ComputerDevice>();

        public static DeviceManager Instance => _instance ??= new DeviceManager();

        // Приватний: у системі має бути рівно один менеджер, створити другий ззовні не можна
        private DeviceManager()
        {
            Console.WriteLine("[private ctor] DeviceManager створено");
        }

        public void Add(ComputerDevice d) => _devices.Add(d);
        public IEnumerable<ComputerDevice> Devices => _devices;

        public void RunAll(DeviceLogger log)
        {
            foreach (var d in _devices)
            {
                d.TurnOn();
                Console.WriteLine("  " + d.Work());   // поліморфізм
                log.Log(d.GetReport());
            }
        }
    }

    // ======================= МЕТОД-РОЗШИРЕННЯ =======================
    static class DeviceExtensions
    {
        // Додає функціональність без зміни коду ієрархії
        public static string ToShortInfo(this ComputerDevice d) =>
            $"{d.GetType().Name}#{d.Id} [{(d.IsOn ? "ON" : "OFF")}] {d.PowerWatts} Вт";
    }

    // ======================= IDisposable + фіналізатор =======================
    // Володіє керованим (StreamWriter) і некерованим (AllocHGlobal) ресурсом.
    sealed class DeviceLogger : IDisposable
    {
        private StreamWriter _writer;
        private IntPtr _buffer;
        private readonly string _path;
        private bool _disposed;
        private const int BufferSize = 1024;   // розмір некерованого буфера в байтах
        public string Tag { get; }

        public DeviceLogger(string tag)
        {
            Tag = tag;
            _path = Path.GetTempFileName();
            _writer = new StreamWriter(_path);
            _buffer = Marshal.AllocHGlobal(BufferSize);
        }

        public void Log(string message)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(DeviceLogger));

            // копіюємо початок повідомлення в некерований буфер (не більше його розміру!)
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(message);
            int count = Math.Min(bytes.Length, BufferSize);
            Marshal.Copy(bytes, 0, _buffer, count);

            _writer.WriteLine(message);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);   // фіналізатор вже не потрібен
        }

        // sealed-клас, тому метод private; у незапечатаному був би protected virtual
        private void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                // тільки тут можна чіпати інші керовані об'єкти
                _writer?.Dispose();
                File.Delete(_path);
            }

            // некерований ресурс звільняємо в обох випадках
            if (_buffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_buffer);
                _buffer = IntPtr.Zero;
            }

            _disposed = true;
            Console.WriteLine($"    [Dispose({disposing})] логер \"{Tag}\"");
        }

        ~DeviceLogger()
        {
            Dispose(false);
        }
    }

    // ======================= ДЕМОНСТРАЦІЇ GC =======================
    static class GcDemo
    {
        public static void Generations()
        {
            var logger = new DeviceLogger("gen");
            Console.WriteLine($"Максимальне покоління: {GC.MaxGeneration}");
            Console.WriteLine($"Після створення:  gen {GC.GetGeneration(logger)}");
            GC.Collect();
            Console.WriteLine($"Після Collect #1: gen {GC.GetGeneration(logger)}");
            GC.Collect();
            Console.WriteLine($"Після Collect #2: gen {GC.GetGeneration(logger)}");
            GC.Collect();
            Console.WriteLine($"Після Collect #3: gen {GC.GetGeneration(logger)}");
            logger.Dispose();
        }

        public static void ForcedCollection()
        {
            Console.WriteLine($"Пам'ять до створення сміття:  {GC.GetTotalMemory(false):N0} байт");
            MakeGarbage();
            Console.WriteLine($"Пам'ять після створення:      {GC.GetTotalMemory(false):N0} байт");

            int before = GC.CollectionCount(0);
            GC.Collect();                        // примусове збирання
            GC.WaitForPendingFinalizers();       // чекаємо фіналізатори
            GC.Collect();                        // добираємо об'єкти, що чекали на фіналізацію
            Console.WriteLine($"Пам'ять після GC.Collect():   {GC.GetTotalMemory(true):N0} байт");
            Console.WriteLine($"Збирань gen0 виконано: {GC.CollectionCount(0) - before}");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void MakeGarbage()
        {
            var list = new List<byte[]>();
            for (int i = 0; i < 1000; i++) list.Add(new byte[1000]);
        }

        public static void LargeObjects()
        {
            var small = new byte[1_000];
            var large = new byte[100_000];   // понад 85 000 байт - Large Object Heap
            Console.WriteLine($"Малий масив (1 КБ):    gen {GC.GetGeneration(small)}");
            Console.WriteLine($"Великий масив (100 КБ): gen {GC.GetGeneration(large)} (LOH вважається gen2 одразу)");

            int g0 = GC.CollectionCount(0), g2 = GC.CollectionCount(2);
            for (int i = 0; i < 500; i++) { var tmp = new byte[100_000]; GC.KeepAlive(tmp); }
            Console.WriteLine($"Після 500 великих масивів: збирань gen0 +{GC.CollectionCount(0) - g0}, gen2 +{GC.CollectionCount(2) - g2}");

            g0 = GC.CollectionCount(0); g2 = GC.CollectionCount(2);
            for (int i = 0; i < 500; i++) { var tmp = new byte[1_000]; GC.KeepAlive(tmp); }
            Console.WriteLine($"Після 500 малих масивів:   збирань gen0 +{GC.CollectionCount(0) - g0}, gen2 +{GC.CollectionCount(2) - g2}");
        }

        public static void FinalizationQueue()
        {
            Abandon("suppressed", returnToQueue: false);
            Abandon("returned", returnToQueue: true);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            Console.WriteLine("(Фіналізатор мав спрацювати лише для \"returned\")");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Abandon(string tag, bool returnToQueue)
        {
            var logger = new DeviceLogger(tag);
            GC.SuppressFinalize(logger);                    // видалили з черги фіналізації
            if (returnToQueue) GC.ReRegisterForFinalize(logger);   // повернули назад
            // посилання втрачається при виході з методу
        }

        public static void WeakReferences()
        {
            MakeWeak(out WeakReference shortRef, out WeakReference longRef, out DeviceLogger strong);
            Print("1. Об'єкт створено, є сильне посилання", shortRef, longRef);

            GC.Collect();
            Print("2. GC.Collect(), сильне посилання ще є", shortRef, longRef);

            strong = null;
            GC.Collect();
            Print("3. Посилання прибрано, GC.Collect() (об'єкт у черзі фіналізації)", shortRef, longRef);

            GC.WaitForPendingFinalizers();
            GC.Collect();
            Print("4. Фіналізатор виконано, ще один GC.Collect()", shortRef, longRef);
        }

        // out-параметри замість кортежу: у Debug компілятор створює прихований тимчасовий
        // кортеж, який тримав би сильне посилання на об'єкт до кінця методу.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void MakeWeak(out WeakReference shortRef, out WeakReference longRef, out DeviceLogger strong)
        {
            strong = new DeviceLogger("weak");
            shortRef = new WeakReference(strong, false);   // коротке: очищається ДО фіналізації
            longRef = new WeakReference(strong, true);     // довге: тримається ПІСЛЯ фіналізації
        }

        private static void Print(string stage, WeakReference s, WeakReference l) =>
            Console.WriteLine($"{stage}\n    коротке IsAlive={s.IsAlive}, довге IsAlive={l.IsAlive}");
    }

    // ======================= ГОЛОВНА ПРОГРАМА =======================
    class Program
    {
        static void Header(string text) => Console.WriteLine($"\n===== {text} =====");

        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            Header("Виклик конструкторів (база -> похідний)");
            var server = new Server();

            Header("Інші пристрої");
            var pc = new Computer("Офісний ПК", 8, 16);
            var printer = new Printer();
            var router = new Router("Роутер", "192.168.0.1");

            Header("Singleton з приватним конструктором");
            var manager = DeviceManager.Instance;
            // var m2 = new DeviceManager();   // помилка компіляції
            Console.WriteLine($"Той самий екземпляр: {ReferenceEquals(manager, DeviceManager.Instance)}");
            foreach (var d in new ComputerDevice[] { server, pc, printer, router }) manager.Add(d);

            Header("Поліморфізм, virtual/override, логер (using)");
            using (var logger = new DeviceLogger("main"))
            {
                manager.RunAll(logger);
            }   // Dispose() викликається автоматично

            Header("Метод-розширення");
            foreach (var d in manager.Devices) Console.WriteLine("  " + d.ToShortInfo());

            Header("Explicit implementation інтерфейсів");
            // pc.Reset();                         // помилка компіляції: метод прихований
            ((IPowerControllable)pc).Reset();      // перезавантаження
            IDiagnosable diag = pc;
            diag.Reset();                          // скидання діагностики

            Header("Властивість Temperature");
            server.Temperature = 60;               // коректне значення
            try { server.Temperature = 500; }      // некоректне значення
            catch (ArgumentOutOfRangeException ex) { Console.WriteLine("  Помилка: " + ex.Message); }
            Console.WriteLine("  " + server.GetReport());   // температура 60, помилок 1
            printer.InkPercent = 250;              // буде обмежено до 100
            Console.WriteLine("  " + printer.GetReport());

            Header("GC: покоління");
            GcDemo.Generations();

            Header("GC: примусове збирання");
            GcDemo.ForcedCollection();

            Header("GC: великі об'єкти (LOH)");
            GcDemo.LargeObjects();

            Header("GC: черга фіналізації (Suppress/ReRegister)");
            GcDemo.FinalizationQueue();

            Header("GC: WeakReference");
            GcDemo.WeakReferences();

            Console.WriteLine("\nГотово.");
        }
    }
}