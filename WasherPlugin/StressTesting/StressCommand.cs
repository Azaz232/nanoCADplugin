namespace StressTesting
{
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.IO.Pipes;
    using System.Text;
    using System.Threading.Tasks;
    using HostMgd.ApplicationServices;
    using Teigha.DatabaseServices;
    using Teigha.Runtime;
    using WasherPlugin.Model;
    using WasherPlugin.Wrapper;
    using Timer = System.Windows.Forms.Timer;

    /// <summary>
    /// Принимает запросы консоли в потоке интерфейса nanoCAD.
    /// </summary>
    public sealed class StressCommand
    {
        /// <summary>
        /// Создаёт отдельный документ для каждой шайбы.
        /// </summary>
        [CommandMethod("ECCWASHERSTRESS")]
        public void Start()
        {
            var document = Application.DocumentManager.MdiActiveDocument;
            if (document == null)
            {
                return;
            }

            if (document.IsReadOnly || !document.Database.TileMode
                || !IsEmpty(document.Database))
            {
                document.Editor.WriteMessage(
                    "\nНужен новый пустой чертёж на вкладке Модель.");
                return;
            }

            var pipe = new NamedPipeClientStream(
                ".",
                Program.PipeName,
                PipeDirection.InOut,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try
            {
                pipe.Connect(300);
                StartBuilding(document, pipe);
            }
            catch (System.Exception error)
            {
                pipe.Dispose();
                document.Editor.WriteMessage(
                    "\nЗапустите StressTesting.exe. " + error.Message);
            }
        }

        /// <summary>
        /// Проверяет отсутствие объектов в пространстве модели.
        /// </summary>
        /// <param name="database">База открытого чертежа.</param>
        /// <returns>Истина, если модель пуста.</returns>
        private static bool IsEmpty(Database database)
        {
            using var transaction = database.TransactionManager
                .StartOpenCloseTransaction();
            var space = (BlockTableRecord)transaction.GetObject(
                database.CurrentSpaceId, OpenMode.ForRead);
            foreach (ObjectId id in space)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Создаёт набор из середин допустимых диапазонов без фаски.
        /// </summary>
        /// <returns>Размеры в миллиметрах для всей серии.</returns>
        private static WasherParameters CreateParameters()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.OuterDiameter, 110);
            parameters.SetValue(ParameterType.Thickness, 25.5);
            parameters.SetValue(ParameterType.MinWall, 5.25);
            parameters.SetValue(ParameterType.InnerDiameter, 36.5);
            parameters.SetValue(ParameterType.Eccentricity, 15.75);
            return parameters;
        }

        /// <summary>
        /// Открывает отдельный пустой документ из штатного шаблона nanoCAD.
        /// </summary>
        /// <param name="previous">Активный документ перед созданием.</param>
        /// <returns>Новый активный чертёж.</returns>
        private static Document CreateDrawing(Document previous)
        {
            var documents = Application.DocumentManager;
            string bin = Path.GetDirectoryName(
                typeof(Application).Assembly.Location)!;
            string template = Path.GetFullPath(Path.Combine(
                bin, "..", "UserDataCache", "Templates", "Default.dwt"));
            if (!File.Exists(template))
            {
                throw new FileNotFoundException(
                    $"Не найден шаблон nanoCAD — {template}.");
            }

            int before = documents.Count;
            var drawing = documents.Add(template);
            if (drawing == null || drawing == previous
                || documents.Count != before + 1)
            {
                throw new InvalidOperationException(
                    "Не удалось создать отдельный документ.");
            }

            if (documents.MdiActiveDocument != drawing)
            {
                documents.MdiActiveDocument = drawing;
            }

            if (documents.MdiActiveDocument != drawing || drawing.IsReadOnly
                || !drawing.Database.TileMode || !IsEmpty(drawing.Database))
            {
                throw new InvalidOperationException(
                    "Новый чертёж недоступен или его модель не пуста.");
            }

            return drawing;
        }

        /// <summary>
        /// Строит по одной шайбе между обработками сообщений nanoCAD.
        /// </summary>
        /// <param name="document">Исходный документ испытания.</param>
        /// <param name="pipe">Канал запросов консоли.</param>
        private static void StartBuilding(
            Document document,
            NamedPipeClientStream pipe)
        {
            var builder = new WasherBuilder();
            var parameters = CreateParameters();
            int expectedCount = Application.DocumentManager.Count;
            var request = new byte[1];
            Task<int> pending = pipe.ReadAsync(request, 0, 1);
            var timer = new Timer { Interval = 50 };
            timer.Tick += OnTick;
            timer.Start();

            void Reply(string message)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(message + "\n");
                pipe.Write(bytes, 0, bytes.Length);
            }

            void OnTick(object? sender, EventArgs args)
            {
                if (!pending.IsCompleted)
                {
                    return;
                }

                // Не допускаем повторного входа во время операции САПР.
                timer.Stop();
                try
                {
                    if (pending.GetAwaiter().GetResult() == 0)
                    {
                        return;
                    }

                    if (request[0] != 1)
                    {
                        Reply("Неизвестный запрос на построение.");
                        return;
                    }

                    var documents = Application.DocumentManager;
                    if (documents.Count != expectedCount
                        || documents.MdiActiveDocument != document
                        || !document.Database.TileMode
                        || !string.IsNullOrEmpty(document.CommandInProgress))
                    {
                        Reply(
                            "Сменился документ, лист или активная команда.");
                        return;
                    }

                    var iteration = Stopwatch.StartNew();
                    document = CreateDrawing(document);
                    expectedCount++;
                    var clock = Stopwatch.StartNew();
                    builder.Build(parameters);
                    clock.Stop();
                    iteration.Stop();
                    double ms = clock.Elapsed.TotalMilliseconds;
                    double total = iteration.Elapsed.TotalMilliseconds;
                    Reply(FormattableString.Invariant($"{ms};{total}"));
                    pending = pipe.ReadAsync(request, 0, 1);
                    timer.Start();
                }
                catch (System.Exception error)
                {
                    try
                    {
                        Reply("Тест остановлен. " + error.Message);
                    }
                    catch (System.Exception failure) when (
                        failure is IOException or InvalidOperationException)
                    {
                        // Консоль уже закрыла канал.
                    }
                }
                finally
                {
                    if (!timer.Enabled)
                    {
                        timer.Dispose();
                        pipe.Dispose();
                    }
                }
            }
        }
    }
}
