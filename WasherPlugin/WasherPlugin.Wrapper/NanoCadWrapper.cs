namespace WasherPlugin.Wrapper
{
    using System;
    using HostMgd.ApplicationServices;
    using Teigha.DatabaseServices;
    using Teigha.Geometry;

    /// <summary>
    /// Предоставляет операции API nanoCAD для построения и записи модели.
    /// </summary>
    public sealed class NanoCadWrapper
    {
        /// <summary>
        /// Активный документ, полученный при подключении.
        /// </summary>
        private Document? _document;

        /// <summary>
        /// База данных чертежа, полученная при подключении.
        /// </summary>
        private Database? _database;

        /// <summary>
        /// Получает активный документ nanoCAD и его базу данных.
        /// </summary>
        public void Connect()
        {
            _document = Application.DocumentManager.MdiActiveDocument;
            _database = _document?.Database
                ?? throw new InvalidOperationException(
                    "Откройте чертёж в nanoCAD.");
        }

        /// <summary>
        /// Создаёт цилиндр с одинаковыми радиусами оснований.
        /// </summary>
        /// <param name="radius">Радиус цилиндра в миллиметрах.</param>
        /// <param name="height">Высота цилиндра в миллиметрах.</param>
        /// <returns>Созданное трёхмерное тело.</returns>
        public Solid3d CreateCylinder(double radius, double height)
        {
            var solid = new Solid3d();
            try
            {
                solid.CreateFrustum(height, radius, radius, radius);
                return solid;
            }
            catch
            {
                solid.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Создаёт круглый усечённый конус по нижнему и верхнему радиусам.
        /// </summary>
        /// <param name="height">Высота тела в миллиметрах.</param>
        /// <param name="bottomRadius">Радиус нижнего основания.</param>
        /// <param name="topRadius">Радиус верхнего основания.</param>
        /// <returns>Созданное тело.</returns>
        public Solid3d CreateFrustum(
            double height,
            double bottomRadius,
            double topRadius)
        {
            var solid = new Solid3d();
            try
            {
                solid.CreateFrustum(
                    height,
                    bottomRadius,
                    bottomRadius,
                    topRadius);
                return solid;
            }
            catch
            {
                solid.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Создаёт окружность в плоскости XY.
        /// </summary>
        /// <param name="centerX">Координата центра по X.</param>
        /// <param name="centerY">Координата центра по Y.</param>
        /// <param name="radius">Радиус окружности.</param>
        /// <returns>Созданная окружность.</returns>
        public Circle CreateCircle(
            double centerX,
            double centerY,
            double radius)
        {
            return new Circle(
                new Point3d(centerX, centerY, 0),
                Vector3d.ZAxis,
                radius);
        }

        /// <summary>
        /// Создаёт диаметральный размер окружности.
        /// </summary>
        /// <param name="centerX">Координата центра по X.</param>
        /// <param name="centerY">Координата центра по Y.</param>
        /// <param name="radius">Радиус окружности.</param>
        /// <param name="angle">Угол линии размера в радианах.</param>
        /// <param name="leaderLength">Длина выноса размерной линии.</param>
        /// <param name="symbol">Обозначение диаметра на чертеже.</param>
        /// <param name="showFarSide">
        /// Показывать ли вторую половину размерной линии и её стрелку.
        /// </param>
        /// <returns>Размерный объект диаметра.</returns>
        public DiametricDimension CreateDiameterDimension(
            double centerX,
            double centerY,
            double radius,
            double angle,
            double leaderLength,
            string symbol,
            bool showFarSide = true)
        {
            if (_database == null)
            {
                throw new InvalidOperationException(
                    "Подключитесь к активному чертежу.");
            }

            var direction = new Vector3d(Math.Cos(angle), Math.Sin(angle), 0);
            var center = new Point3d(centerX, centerY, 0);
            Point3d chordPoint = center + (direction * radius);
            Point3d farChordPoint = center - (direction * radius);
            var dimension = new DiametricDimension(
                chordPoint,
                farChordPoint,
                leaderLength,
                $"{symbol} = %%c<>",
                _database.Dimstyle);

            if (!showFarSide)
            {
                // Для измерения диаметра нужны обе точки окружности.
                dimension.Dimsd2 = true;
            }

            return dimension;
        }

        /// <summary>
        /// Создаёт линейный размер между двумя точками.
        /// </summary>
        /// <param name="firstPoint">Первая измеряемая точка.</param>
        /// <param name="secondPoint">Вторая измеряемая точка.</param>
        /// <param name="dimensionLinePoint">Положение размерной линии.</param>
        /// <param name="symbol">Обозначение расстояния на чертеже.</param>
        /// <param name="suffix">Дополнение после измеренного значения.</param>
        /// <returns>Размерный объект расстояния.</returns>
        public AlignedDimension CreateAlignedDimension(
            Point3d firstPoint,
            Point3d secondPoint,
            Point3d dimensionLinePoint,
            string symbol,
            string suffix = "")
        {
            if (_database == null)
            {
                throw new InvalidOperationException(
                    "Подключитесь к активному чертежу.");
            }

            return new AlignedDimension(
                firstPoint,
                secondPoint,
                dimensionLinePoint,
                $"{symbol} = <>{suffix}",
                _database.Dimstyle);
        }

        /// <summary>
        /// Смещает тело вдоль осей X и Z.
        /// </summary>
        /// <param name="solid">Тело, которое нужно переместить.</param>
        /// <param name="offsetX">Смещение по X в миллиметрах.</param>
        /// <param name="offsetZ">Смещение по Z в миллиметрах.</param>
        public void Move(Solid3d solid, double offsetX, double offsetZ = 0)
        {
            var offset = new Vector3d(offsetX, 0, offsetZ);
            solid.TransformBy(Matrix3d.Displacement(offset));
        }

        /// <summary>
        /// Вычитает объём одного тела из другого.
        /// </summary>
        /// <param name="target">
        /// Тело, которое изменяется при вычитании.
        /// </param>
        /// <param name="tool">Тело, задающее вычитаемый объём.</param>
        public void Subtract(Solid3d target, Solid3d tool)
        {
            target.BooleanOperation(BooleanOperationType.BoolSubtract, tool);
        }

        /// <summary>
        /// Записывает объекты в текущее пространство чертежа и фиксирует
        /// транзакцию.
        /// </summary>
        /// <param name="entities">
        /// Готовые объекты, которые нужно добавить в чертёж.
        /// </param>
        public void AddToDocument(params Entity[] entities)
        {
            if (_document == null || _database == null)
            {
                throw new InvalidOperationException(
                    "Подключитесь к активному чертежу.");
            }

            ValidateEntities(entities);
            using (var documentLock = _document.LockDocument())
            using (var transaction =
                _database.TransactionManager.StartTransaction())
            {
                var space = (BlockTableRecord)transaction.GetObject(
                    _database.CurrentSpaceId, OpenMode.ForWrite);
                foreach (Entity entity in entities)
                {
                    ArgumentNullException.ThrowIfNull(entity);
                    entity.SetDatabaseDefaults(_database);
                    space.AppendEntity(entity);
                    transaction.AddNewlyCreatedDBObject(entity, true);
                }

                transaction.Commit();
            }
        }

        /// <summary>
        /// Создаёт лист и совмещает начало координат вида с центром
        /// области печати.
        /// </summary>
        /// <param name="layoutName">Желаемое имя листа.</param>
        /// <param name="entities">Объекты для размещения на листе.</param>
        public void AddToNewLayout(string layoutName, params Entity[] entities)
        {
            if (string.IsNullOrWhiteSpace(layoutName))
            {
                throw new ArgumentException(
                    "Укажите имя листа.",
                    nameof(layoutName));
            }

            if (_document == null || _database == null)
            {
                throw new InvalidOperationException(
                    "Подключитесь к активному чертежу.");
            }

            ValidateEntities(entities);
            using (var documentLock = _document.LockDocument())
            {
                LayoutManager layoutManager = LayoutManager.Current;
                string uniqueLayoutName = GetUniqueLayoutName(
                    _database,
                    layoutName);
                ObjectId layoutId =
                    layoutManager.CreateLayout(uniqueLayoutName);
                layoutManager.CurrentLayout = uniqueLayoutName;

                using (var transaction =
                    _database.TransactionManager.StartTransaction())
                {
                    var layout = (Layout)transaction.GetObject(
                        layoutId,
                        OpenMode.ForRead);
                    var paperSpace = (BlockTableRecord)transaction.GetObject(
                        layout.BlockTableRecordId,
                        OpenMode.ForWrite);
                    Matrix3d placement = GetLayoutPlacement(layout);
                    foreach (Entity entity in entities)
                    {
                        if (entity is Dimension dimension)
                        {
                            ConfigureLayoutDimension(dimension, _database);
                        }
                        else
                        {
                            entity.SetDatabaseDefaults(_database);
                        }

                        entity.TransformBy(placement);
                        paperSpace.AppendEntity(entity);
                        transaction.AddNewlyCreatedDBObject(entity, true);
                    }

                    transaction.Commit();
                }
            }
        }

        /// <summary>
        /// Задаёт оформление размера в миллиметрах на листе масштаба 1:1.
        /// </summary>
        /// <param name="dimension">Размер вида сверху.</param>
        /// <param name="database">База чертежа с активным листом.</param>
        private static void ConfigureLayoutDimension(
            Dimension dimension,
            Database database)
        {
            // Размер создан в модели. После перехода на лист применяем
            // его настройки, сохраняя подпись и направление стрелки.
            string text = dimension.DimensionText;
            bool hideFarSide = dimension.Dimsd2;
            dimension.SetDatabaseDefaults(database);
            dimension.DimensionStyle = database.Dimstyle;
            dimension.DimensionText = text;
            dimension.Dimsd2 = hideFarSide;

            // Переопределения действуют только на размеры этого вида.
            dimension.Dimscale = 1;
            dimension.Dimlfac = 1;
            dimension.Dimasz = 2.5;
            dimension.Dimtxt = 2.5;
            dimension.Dimgap = 0.625;
            dimension.Dimexo = 0.625;
            dimension.Dimexe = 1.25;
            dimension.Dimdle = 0;

            if (dimension is AlignedDimension)
            {
                // Если между кромками мало места, выносим стрелки наружу.
                dimension.Dimtsz = 0;
                dimension.Dimsah = false;
                dimension.Dimblk = ObjectId.Null;
                dimension.Dimsoxd = false;
                dimension.Dimatfit = 1;
                dimension.Dimtix = false;
                dimension.Dimjust = 0;
                dimension.Dimtad = 1;
            }
        }

        /// <summary>
        /// Вычисляет общий перенос контуров и размеров на лист.
        /// </summary>
        /// <param name="layout">Созданный лист.</param>
        /// <returns>Перенос из точки (0, 0) в центр области печати.</returns>
        private static Matrix3d GetLayoutPlacement(Layout layout)
        {
            Point2d paper = layout.PlotPaperSize;
            Extents2d margins = layout.PlotPaperMargins;
            double width = paper.X - margins.MinPoint.X - margins.MaxPoint.X;
            double height = paper.Y - margins.MinPoint.Y - margins.MaxPoint.Y;

            // Размер бумаги и поля заданы до поворота листа.
            if (layout.PlotRotation == PlotRotation.Degrees090
                || layout.PlotRotation == PlotRotation.Degrees270)
            {
                (width, height) = (height, width);
            }

            // API возвращает размеры бумаги и смещение печати в миллиметрах.
            Point2d origin = layout.PlotOrigin;
            CustomScale scale = layout.CustomPrintScale;
            double unitsPerMillimeter = scale.Denominator / scale.Numerator;
            if (layout.PlotPaperUnits == PlotPaperUnit.Inches)
            {
                unitsPerMillimeter /= 25.4;
            }

            var offset = new Vector3d(
                ((width / 2) - origin.X) * unitsPerMillimeter,
                ((height / 2) - origin.Y) * unitsPerMillimeter,
                0);
            return Matrix3d.Displacement(offset);
        }

        /// <summary>
        /// Возвращает имя листа, которого ещё нет в текущем документе.
        /// </summary>
        /// <param name="database">База данных документа.</param>
        /// <param name="baseName">Предпочтительное имя листа.</param>
        /// <returns>Свободное имя листа.</returns>
        private static string GetUniqueLayoutName(
            Database database,
            string baseName)
        {
            using (var transaction =
                database.TransactionManager.StartTransaction())
            {
                var layouts = (DBDictionary)transaction.GetObject(
                    database.LayoutDictionaryId,
                    OpenMode.ForRead);
                string candidate = baseName;
                int suffix = 2;
                while (layouts.Contains(candidate))
                {
                    candidate = $"{baseName} {suffix}";
                    suffix++;
                }

                return candidate;
            }
        }

        /// <summary>
        /// Проверяет, что для записи передан хотя бы один объект.
        /// </summary>
        /// <param name="entities">Проверяемые объекты.</param>
        private static void ValidateEntities(Entity[] entities)
        {
            ArgumentNullException.ThrowIfNull(entities);
            if (entities.Length == 0)
            {
                throw new ArgumentException(
                    "Добавьте хотя бы один объект.",
                    nameof(entities));
            }

            foreach (Entity entity in entities)
            {
                ArgumentNullException.ThrowIfNull(entity);
            }
        }
    }
}
