using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;


namespace Lab1
{
    interface IPowerControllable
    {
        bool IsOn { get; }
        void TurnOn();
        void TurnOff();
        void Reset();            
    }

    interface IDiagnosable
    {
        string GetReport();
        void Reset();            
    }

    abstract class ComputerDevice : IPowerControllable, IDiagnosable
    {
        private static int _counter;
        private int _temperature = 25;
        private int _errorCount;

        protected readonly string Name;

        public int Id { get; }
        public bool IsOn { get; private set; }  

        public int ErrorCount => _errorCount;

        public int Temperature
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

        public abstract int PowerWatts { get; }

        static ComputerDevice()
        {
            _counter = 0;
            Console.WriteLine("ComputerDevice: лічильник Id ініціалізовано");
        }

        protected ComputerDevice()
        {
            Id = ++_counter;
            Name = "Невідомий пристрій";
            Console.WriteLine("ComputerDevice()");
        }

        protected ComputerDevice(string name)
        {
            Id = ++_counter;
            Name = name;
            Console.WriteLine($"ComputerDevice(\"{name}\"), Id={Id}");
        }
           
        public abstract string Work();              

        public virtual void TurnOn()
        {
            IsOn = true;
            Console.WriteLine($"{Name}: увімкнено");
        }

        public void TurnOff()
        {
            IsOn = false;
            Console.WriteLine($"{Name}: вимкнено");
        }

        public virtual string GetReport()
        {
            string report = $"#{Id} {Name}: ";
            if (IsOn)
            {
                report += "ON";
            }
            else
            {
                report += "OFF";
            }

            report += $", T={_temperature}°C, помилок={_errorCount}";
            return report;
        }


        protected void RegisterError() => _errorCount++;

        void IPowerControllable.Reset()
        {
            Console.WriteLine($"{Name}: перезавантаження");
            TurnOff();
            TurnOn();
        }

        void IDiagnosable.Reset()
        {
            _errorCount = 0;
            _temperature = 25;
            Console.WriteLine($"{Name}: діагностику скинуто");
        }
    }

    class Computer : ComputerDevice
    {
        private readonly int _cores;
        public int RamGb { get; }

        public Computer() : base()
        {
            _cores = 4;
            RamGb = 8;
            Console.WriteLine("Computer()");
        }

        public Computer(string name, int cores, int ramGb) : base(name)
        {
            _cores = cores;
            RamGb = ramGb;
            Console.WriteLine($"Computer(\"{name}\", {cores}, {ramGb})");
        }

        public override int PowerWatts => 50 + _cores * 15;
        public override string Work() => $"{Name}: виконує обчислення на {_cores} ядрах";
    }

    sealed class Server : Computer
    {
        public int Raid { get; set; }

        public Server() : base("Сервер", 16, 128)
        {
            Raid = 0;
            Console.WriteLine("Server()");
        }

        public Server(string name, int cores, int ramGb, int raid) : base(name, cores, ramGb)
        {
            Raid = raid;
            Console.WriteLine($"Server(\"{name}\")");
        }

        public override void TurnOn()
        {
            base.TurnOn();
            Console.WriteLine($"{Name}: запуск служб...");
        }

        public override string Work() => $"{Name}: обслуговує запити клієнтів";

        public override string GetReport()
        {
            string report = base.GetReport() + $", RAID={Raid}";
            return report;
        }
    }

    class Printer : ComputerDevice
    {
        private int _ink = 100;
        public bool IsColored { get; }

        public int InkPercent
        {
            get => _ink;
            set
            {
                if (value < 0) _ink = 0;
                else if (value > 100) _ink = 100;
                else _ink = value;
            }
        }

        public Printer() : base("Принтер")
        {
            IsColored = false;
            Console.WriteLine("Printer()");
        }

        public Printer(string name, bool isColored) : base(name)
        {
            IsColored = isColored;
            Console.WriteLine($"Printer(\"{name}\", \"{isColored}\")");
        }

        public override int PowerWatts => 30;
        public override string Work()
        {
            if (InkPercent > 0)
                return $"{Name}: друкує";
            else
                return $"{Name}: немає чорнила!";
        }

        public override string GetReport()
        {
            string colorText;
            if (IsColored) colorText = "кольоровий";
            else colorText = "чорно-білий";

            string report = base.GetReport() + $", чорнило={InkPercent}%, {colorText}";
            return report;
        }
    }

    class Router : ComputerDevice
    {
        public string IpAddress { get; }

        public Router(string name, string ip) : base(name)
        {
            IpAddress = ip;
            Console.WriteLine($"Router(\"{name}\", {ip})");
        }

        public override int PowerWatts => 12;
        public override string Work() => $"{Name} ({IpAddress}): маршрутизує трафік";
    }

    sealed class DeviceManager
    {
        private static DeviceManager _instance;
        private readonly List<ComputerDevice> _devices = new List<ComputerDevice>();

        public static DeviceManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new DeviceManager();
                }
                return _instance;
            }
        }

        private DeviceManager()
        {
            Console.WriteLine("[private] DeviceManager створено");
        }

        public void Add(ComputerDevice device)
        {
            _devices.Add(device);
        }

        public IEnumerable<ComputerDevice> Devices => _devices;

        public void RunAll(DeviceLogger log)
        {
            foreach (ComputerDevice device in _devices)
            {
                device.TurnOn();
                Console.WriteLine(device.Work());   
                log.Log(device.GetReport());
            }
        }
    }

    static class DeviceExtensions
    {
        public static string ToShortInfo(this ComputerDevice device)
        {
            string state;
            if (device.IsOn)
            {
                state = "ON";
            }
            else
            {
                state = "OFF";
            }

            string typeName = device.GetType().Name;

            return typeName + "#" + device.Id + " [" + state + "] " + device.PowerWatts + " Вт";
        }
    }

    sealed class DeviceLogger : IDisposable
    {
        private StreamWriter _writer;
        private IntPtr _buffer;
        private readonly string _path;
        private bool _disposed;
        private const int BufferSize = 1024;   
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

            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(message);
            int count = Math.Min(bytes.Length, BufferSize);
            Marshal.Copy(bytes, 0, _buffer, count);

            _writer.WriteLine(message);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);  
        }

        private void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                _writer?.Dispose();
                File.Delete(_path);
            }

            if (_buffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_buffer);
                _buffer = IntPtr.Zero;
            }

            _disposed = true;
            Console.WriteLine($"[Dispose({disposing})] логер \"{Tag}\"");
        }

        ~DeviceLogger()
        {
            Dispose(false);
        }
    }

    static class GcDemo
    {
        public static void Generations()
        {
            DeviceLogger logger = new DeviceLogger("gen");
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
            Console.WriteLine($"Пам'ять до створення сміття: {GC.GetTotalMemory(false):N0} байт");
            MakeGarbage();
            Console.WriteLine($"Пам'ять після створення: {GC.GetTotalMemory(false):N0} байт");

            int before = GC.CollectionCount(0);
            GC.Collect();                        
            GC.WaitForPendingFinalizers();       
            GC.Collect();                        
            Console.WriteLine($"Пам'ять після GC.Collect():   {GC.GetTotalMemory(true):N0} байт");
            Console.WriteLine($"Збирань gen0 виконано: {GC.CollectionCount(0) - before}");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void MakeGarbage()
        {
            List<byte[]> list = new List<byte[]>();
            for (int i = 0; i < 1000; i++)
            {
                list.Add(new byte[1000]);
            }              
        }

        public static void LargeObjects()
        {
            byte[] small = new byte[1_000];
            byte[] large = new byte[100_000];  
            Console.WriteLine($"Малий масив (1 КБ): gen {GC.GetGeneration(small)}");
            Console.WriteLine($"Великий масив (100 КБ): gen {GC.GetGeneration(large)}");

            int g0 = GC.CollectionCount(0); 
            int g2 = GC.CollectionCount(2);
            for (int i = 0; i < 500; i++) 
            { 
                byte[] temporaryArray = new byte[100_000]; 
                GC.KeepAlive(temporaryArray); 
            }
            Console.WriteLine($"Після 500 великих масивів: збирань gen0 +{GC.CollectionCount(0) - g0}, gen2 +{GC.CollectionCount(2) - g2}");

            g0 = GC.CollectionCount(0); 
            g2 = GC.CollectionCount(2);
            for (int i = 0; i < 500; i++) 
            { 
                byte[] temporaryArray = new byte[1_000]; 
                GC.KeepAlive(temporaryArray); 
            }
            Console.WriteLine($"Після 500 малих масивів:   збирань gen0 +{GC.CollectionCount(0) - g0}, gen2 +{GC.CollectionCount(2) - g2}");
        }

        public static void FinalizationQueue()
        {
            Abandon("suppressed", false);
            Abandon("returned", true);

            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Abandon(string tag, bool returnToQueue)
        {
            DeviceLogger logger = new DeviceLogger(tag);
            GC.SuppressFinalize(logger);                  
            if (returnToQueue) GC.ReRegisterForFinalize(logger);  
        }

        public static void WeakReferences()
        {
            MakeWeak(out WeakReference weakRef, out DeviceLogger strong);
            Print("1. Об'єкт створено, є сильне посилання", weakRef);

            GC.Collect();
            Print("2. GC.Collect(), сильне посилання ще є", weakRef);

            strong = null;
            GC.Collect();
            Print("3. Посилання прибрано, GC.Collect()", weakRef);

            GC.WaitForPendingFinalizers();
            GC.Collect();
            Print("4. Фіналізатор виконано, ще один GC.Collect()", weakRef);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void MakeWeak(out WeakReference weakRef, out DeviceLogger strong)
        {
            strong = new DeviceLogger("weak");
            weakRef = new WeakReference(strong);
        }

        private static void Print(string stage, WeakReference weakRef)
        {
            Console.WriteLine(stage);
            Console.WriteLine("IsAlive=" + weakRef.IsAlive);
        }
    }

    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            Console.WriteLine($"\n===== Виклик конструкторів (база -> похідний) =====");
            Server server = new Server();

            Console.WriteLine($"\n===== Інші пристрої =====");
            Computer pc = new Computer("Офісний ПК", 8, 16);
            Printer printer = new Printer();
            Router router = new Router("Роутер", "192.168.0.1");
            Server fileServer = new Server("Файловий сервер", 8, 64, 5);
            Printer colorPrinter = new Printer("Кольоровий принтер", true);

            Console.WriteLine($"\n===== Singleton з приватним конструктором =====");
            DeviceManager manager = DeviceManager.Instance;

            Console.WriteLine($"Той самий екземпляр: {ReferenceEquals(manager, DeviceManager.Instance)}");
            foreach (ComputerDevice device in new ComputerDevice[] { server, pc, printer, router, fileServer, colorPrinter })
            {
                manager.Add(device);
            }

            Console.WriteLine($"\n===== Поліморфізм, virtual/override, логер (using) =====");
            using (DeviceLogger logger = new DeviceLogger("main"))
            {
                manager.RunAll(logger);
            }

            Console.WriteLine($"\n===== Метод-розширення =====");
            foreach (ComputerDevice device in manager.Devices)
            {
                Console.WriteLine("  " + device.ToShortInfo());
            }
                

            Console.WriteLine($"\n===== Explicit implementation інтерфейсів =====");

            ((IPowerControllable)pc).Reset();      
            IDiagnosable diagnosable = pc;
            diagnosable.Reset();

            Console.WriteLine($"\n===== Властивість Temperature =====");
            server.Temperature = 60;               
            try 
            { 
                server.Temperature = 500; 
            }     
            catch (ArgumentOutOfRangeException exception) 
            { 
                Console.WriteLine("Помилка: " + exception.Message); 
            }
            Console.WriteLine(server.GetReport());  
            printer.InkPercent = 250;             
            Console.WriteLine(printer.GetReport());

            Console.WriteLine($"\n===== GC: покоління =====");
            GcDemo.Generations();

            Console.WriteLine($"\n===== GC: примусове збирання =====");
            GcDemo.ForcedCollection();

            Console.WriteLine($"\n===== GC: великі об'єкти (LOH) =====");
            GcDemo.LargeObjects();

            Console.WriteLine($"\n===== GC: черга фіналізації (Suppress/ReRegister) =====");
            GcDemo.FinalizationQueue();

            Console.WriteLine($"\n===== GC: WeakReference =====");
            GcDemo.WeakReferences();
        }
    }
}