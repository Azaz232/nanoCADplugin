namespace WasherPlugin.Wrapper
{
    using System;
    using System.Collections.Generic;
    using Teigha.DatabaseServices;
    using Teigha.Geometry;
    using WasherPlugin.Model;

    /// <summary>
    /// Определяет порядок построения шайбы через операции API nanoCAD.
    /// </summary>
    public sealed class WasherBuilder
    {
        /// <summary>
        /// Обёртка для работы с трёхмерными телами и активным чертежом.
        /// </summary>
        private readonly NanoCadWrapper _wrapper = new NanoCadWrapper();

        /// <summary>
        /// Проверяет размеры, строит тело шайбы и добавляет его в активный
        /// чертёж.
        /// </summary>
        /// <param name="parameters">
        /// Модель с введёнными размерами шайбы.
        /// </param>
        public void Build(WasherParameters parameters)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            if (parameters.GetErrorMessages().Count != 0)
            {
                throw new ArgumentException(
                    "Исправьте параметры шайбы.",
                    nameof(parameters));
            }

            double outerDiameter =
                parameters.GetValue(ParameterType.OuterDiameter);
            double thickness = parameters.GetValue(ParameterType.Thickness);
            double innerDiameter =
                parameters.GetValue(ParameterType.InnerDiameter);
            double eccentricity =
                parameters.GetValue(ParameterType.Eccentricity);
            double chamferWidth =
                parameters.GetValue(ParameterType.ChamferWidth);

            _wrapper.Connect();
            using (var body = CreateBody(outerDiameter, thickness))
            using (var hole = CreateHole(
                innerDiameter,
                thickness,
                eccentricity))
            {
                CutHole(body, hole);
                if (parameters.ChamferEnabled)
                {
                    using (var chamfer = CreateChamfer(
                        innerDiameter,
                        chamferWidth,
                        eccentricity,
                        thickness))
                    {
                        CutHole(body, chamfer);
                    }
                }

                _wrapper.AddToDocument(body);
            }
        }

        /// <summary>
        /// Создаёт вид сверху с размерами шайбы, отверстия и фаски.
        /// </summary>
        /// <param name="parameters">Проверяемые параметры шайбы.</param>
        public void BuildTopView(WasherParameters parameters)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            if (parameters.GetErrorMessages().Count != 0)
            {
                throw new ArgumentException(
                    "Исправьте параметры шайбы.",
                    nameof(parameters));
            }

            double outerDiameter =
                parameters.GetValue(ParameterType.OuterDiameter);
            double innerDiameter =
                parameters.GetValue(ParameterType.InnerDiameter);
            double eccentricity =
                parameters.GetValue(ParameterType.Eccentricity);
            double outerRadius = outerDiameter / 2;
            double innerRadius = innerDiameter / 2;
            double outerDimensionAngle = Math.PI / 4;

            // От правого края отверстия до наружного контура и ещё 8 мм.
            //TODO: use consts
            double innerLeaderLength = parameters.WallThickness + 8;

            _wrapper.Connect();
            using (var outerCircle = _wrapper.CreateCircle(
                0,
                0,
                outerRadius))
            using (var holeCircle = _wrapper.CreateCircle(
                eccentricity,
                0,
                innerRadius))
            using (var outerDiameterDimension =
                _wrapper.CreateDiameterDimension(
                    0,
                    0,
                    outerRadius,
                    outerDimensionAngle,
                    10,
                    parameters.GetSymbol(ParameterType.OuterDiameter)))
            using (var innerDiameterDimension =
                _wrapper.CreateDiameterDimension(
                    eccentricity,
                    0,
                    innerRadius,
                    angle: 0,
                    leaderLength: innerLeaderLength,
                    symbol: parameters.GetSymbol(ParameterType.InnerDiameter),
                    showFarSide: false))
            using (var eccentricityDimension =
                _wrapper.CreateAlignedDimension(
                    new Point3d(0, 0, 0),
                    new Point3d(eccentricity, 0, 0),
                    //TODO: use consts
                    new Point3d(eccentricity / 2, -outerRadius - 12, 0),
                    parameters.GetSymbol(ParameterType.Eccentricity)))
            {
                var entities = new List<Entity>
                {
                    outerCircle,
                    holeCircle,
                    outerDiameterDimension,
                    innerDiameterDimension,
                    eccentricityDimension,
                };

                if (!parameters.ChamferEnabled)
                {
                    _wrapper.AddToNewLayout("Вид сверху", entities.ToArray());
                    return;
                }

                double width = parameters.GetValue(ParameterType.ChamferWidth);
                double holeLeft = eccentricity - innerRadius;

                // Измеряем ширину фаски между левыми кромками двух окружностей.
                using (var chamferCircle = _wrapper.CreateCircle(
                    eccentricity,
                    0,
                    innerRadius + width))
                using (var chamferDimension = _wrapper.CreateAlignedDimension(
                    new Point3d(holeLeft - width, 0, 0),
                    new Point3d(holeLeft, 0, 0),
                    //TODO: use consts
                    new Point3d(holeLeft - (width / 2), outerRadius + 12, 0),
                    parameters.GetSymbol(ParameterType.ChamferWidth),
                    suffix: "×45°"))
                {
                    entities.Add(chamferCircle);
                    entities.Add(chamferDimension);
                    _wrapper.AddToNewLayout("Вид сверху", entities.ToArray());
                }
            }
        }

        /// <summary>
        /// Создаёт внешний цилиндр шайбы.
        /// </summary>
        /// <param name="outerDiameter">
        /// Внешний диаметр шайбы в миллиметрах.
        /// </param>
        /// <param name="thickness">Высота цилиндра в миллиметрах.</param>
        /// <returns>Внешний цилиндр до вычитания отверстия.</returns>
        private Solid3d CreateBody(double outerDiameter, double thickness)
        {
            return _wrapper.CreateCylinder(outerDiameter / 2, thickness);
        }

        /// <summary>
        /// Создаёт цилиндр отверстия и смещает его вдоль оси X.
        /// </summary>
        /// <param name="innerDiameter">
        /// Диаметр отверстия в миллиметрах.
        /// </param>
        /// <param name="thickness">Высота цилиндра в миллиметрах.</param>
        /// <param name="eccentricity">
        /// Смещение центра отверстия в миллиметрах.
        /// </param>
        /// <returns>Смещённый цилиндр для булева вычитания.</returns>
        private Solid3d CreateHole(
            double innerDiameter,
            double thickness,
            double eccentricity)
        {
            var hole = _wrapper.CreateCylinder(innerDiameter / 2, thickness);
            try
            {
                _wrapper.Move(hole, eccentricity);
                return hole;
            }
            catch
            {
                hole.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Вычитает цилиндр отверстия из внешнего тела шайбы.
        /// </summary>
        /// <param name="body">
        /// Внешнее тело, которое изменяется при вычитании.
        /// </param>
        /// <param name="hole">Смещённый цилиндр отверстия.</param>
        private void CutHole(Solid3d body, Solid3d hole)
        {
            _wrapper.Subtract(body, hole);
        }

        /// <summary>
        /// Создаёт инструмент для фаски на верхней кромке отверстия.
        /// </summary>
        /// <param name="innerDiameter">Диаметр отверстия.</param>
        /// <param name="chamferWidth">Ширина фаски в миллиметрах.</param>
        /// <param name="eccentricity">Смещение отверстия по X.</param>
        /// <param name="thickness">Толщина шайбы.</param>
        /// <returns>Конус для вычитания из тела шайбы.</returns>
        private Solid3d CreateChamfer(
            double innerDiameter,
            double chamferWidth,
            double eccentricity,
            double thickness)
        {
            var chamfer = _wrapper.CreateFrustum(
                chamferWidth,
                innerDiameter / 2,
                (innerDiameter / 2) + chamferWidth);
            try
            {
                _wrapper.Move(
                    chamfer,
                    eccentricity,
                    (thickness - chamferWidth) / 2);
                return chamfer;
            }
            catch
            {
                chamfer.Dispose();
                throw;
            }
        }
    }
}
