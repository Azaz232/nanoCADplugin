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
        /// Записывает тело в текущее пространство чертежа и фиксирует
        /// транзакцию.
        /// </summary>
        /// <param name="solid">
        /// Готовое тело, которое нужно добавить в чертёж.
        /// </param>
        public void AddToDocument(Solid3d solid)
        {
            if (_document == null || _database == null)
            {
                throw new InvalidOperationException(
                    "Подключитесь к активному чертежу.");
            }

            using (var documentLock = _document.LockDocument())
            using (var transaction =
                _database.TransactionManager.StartTransaction())
            {
                var space = (BlockTableRecord)transaction.GetObject(
                    _database.CurrentSpaceId, OpenMode.ForWrite);
                solid.SetDatabaseDefaults(_database);
                space.AppendEntity(solid);
                transaction.AddNewlyCreatedDBObject(solid, true);
                transaction.Commit();
            }
        }
    }
}
