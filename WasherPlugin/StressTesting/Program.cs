namespace StressTesting
{
    using System;
    using System.Globalization;
    using System.IO;
    using System.IO.Pipes;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.VisualBasic.Devices;

    /// <summary>
    /// Запрашивает по одному построению и записывает показатели всей системы.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Имя локального канала между консолью и командой nanoCAD.
        /// </summary>
        internal const string PipeName = "WasherPlugin.StressTesting.Documents";

        /// <summary>
        /// Доля свободной физической памяти для остановки серии.
        /// </summary>
        private const double FreeMemoryLimit = 0.05;

        /// <summary>
        /// Число байтов в гигабайте по методике лабораторной работы.
        /// </summary>
        private const double BytesPerGb = 1073741824.0;

        /// <summary>
        /// Запускает пробную серию либо цикл до остановки пользователем.
        /// </summary>
        /// <param name="args">Количество моделей или --continuous.</param>
        /// <returns>Ноль при штатном завершении.</returns>
        private static async Task<int> Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            int limit = 20;
            bool continuous = args.Length == 1 && args[0] == "--continuous";
            if (args.Length > 1 || (args.Length == 1 && !continuous
                && (!int.TryParse(args[0], out limit) || limit <= 0)))
            {
                Console.WriteLine("StressTesting.exe [число | --continuous]");
                return 2;
            }

            using var stop = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                stop.Cancel();
            };

            try
            {
                using var pipe = new NamedPipeServerStream(
                    PipeName,
                    PipeDirection.InOut,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                Console.WriteLine(continuous
                    ? "Непрерывная серия до Ctrl+C."
                    : $"Планируется построить моделей — {limit}.");
                Console.WriteLine("Нужен пустой чертёж на вкладке Модель.");
                Console.WriteLine(
                    $"Порог остановки — {FreeMemoryLimit:P0} свободной ОЗУ.");
                Console.WriteLine("NETLOAD → StressTesting.dll.");
                Console.WriteLine("ECCWASHERSTRESS — каждая шайба в новом чертеже.");
                Console.WriteLine("Остановка по Ctrl+C в консоли.");
                await pipe.WaitForConnectionAsync(stop.Token);
                await MeasureAsync(
                    pipe, continuous ? null : limit, stop.Token);
                return 0;
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Остановлено пользователем.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        /// <summary>
        /// Сохраняет строку после каждого подтверждённого построения.
        /// </summary>
        /// <param name="pipe">Канал связи с nanoCAD.</param>
        /// <param name="limit">Число моделей или null для цикла.</param>
        /// <param name="token">Сигнал остановки из консоли.</param>
        private static async Task MeasureAsync(
            Stream pipe,
            int? limit,
            CancellationToken token)
        {
            using var reader = new StreamReader(pipe);
            var computer = new ComputerInfo();
            double total = computer.TotalPhysicalMemory / BytesPerGb;
            string folder = Path.Combine(AppContext.BaseDirectory, "results");
            Directory.CreateDirectory(folder);
            string file = Path.Combine(
                folder, $"washers-{DateTime.Now:yyyyMMdd-HHmmss-fff}.csv");
            using var log = new StreamWriter(file) { AutoFlush = true };
            Console.WriteLine(file);
            double initial = total
                - (computer.AvailablePhysicalMemory / BytesPerGb);
            Console.WriteLine($"До начала занято ОЗУ — {initial:F3} ГБ.");
            log.WriteLine(
                "iteration;elapsed_ms;ram_gb;cpu_percent;iteration_ms");

            var cpu = new CpuMeter();
            int count = 0;
            while (!token.IsCancellationRequested
                && (!limit.HasValue || count < limit.Value))
            {
                double free = computer.AvailablePhysicalMemory / BytesPerGb;
                if (free <= total * FreeMemoryLimit)
                {
                    Console.WriteLine(
                        $"Остановка. Свободно ОЗУ — {free:F3} ГБ.");
                    break;
                }

                // При Ctrl+C дожидаемся ответа на уже отправленный запрос.
                pipe.WriteByte(1);
                string? reply = await reader.ReadLineAsync().WaitAsync(
                    TimeSpan.FromSeconds(60));
                string[]? times = reply?.Split(';');
                if (times?.Length != 2
                    || !TryReadTime(times[0], out double ms)
                    || !TryReadTime(times[1], out double iteration)
                    || iteration < ms)
                {
                    throw new IOException(
                        reply ?? "Связь с nanoCAD прервана.");
                }

                double load = cpu.ReadPercent();
                double used = total
                    - (computer.AvailablePhysicalMemory / BytesPerGb);
                count++;
                log.WriteLine(FormattableString.Invariant(
                    $"{count};{ms:F4};{used:F6};{load:F3};{iteration:F4}"));
                Console.WriteLine(
                    $"{count,5}  тело {ms:F2} мс  всего {iteration:F2} мс  " +
                    $"{used:F3} ГБ  {load:F1} %");
            }

            if (token.IsCancellationRequested)
            {
                Console.WriteLine("Остановлено пользователем.");
            }

            Console.WriteLine($"Сохранено измерений — {count}.");
        }

        /// <summary>
        /// Проверяет время в миллисекундах, полученное от команды nanoCAD.
        /// </summary>
        /// <param name="value">Поле ответа.</param>
        /// <param name="ms">Длительность операции.</param>
        /// <returns>Признак корректного измерения.</returns>
        private static bool TryReadTime(string value, out double ms)
        {
            return double.TryParse(
                value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out ms) && double.IsFinite(ms) && ms >= 0;
        }
    }
}
