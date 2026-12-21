namespace WasherPlugin.Model
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Хранит параметры шайбы, вычисляет их диапазоны и проверяет введённые
    /// значения.
    /// </summary>
    public sealed class WasherParameters
    {
        /// <summary>
        /// Допуск в миллиметрах для компенсации округления при расчёте
        /// зависимой границы.
        /// </summary>
        private const double ComparisonTolerance = 1e-12;

        /// <summary>
        /// Параметры шайбы с начальными значениями, сгруппированные по типу.
        /// </summary>
        private readonly Dictionary<ParameterType, Parameter> _parameters =
            new Dictionary<ParameterType, Parameter>
            {
                {
                    ParameterType.OuterDiameter,
                    new Parameter("D", 60, 20, 200)
                },
                { ParameterType.Thickness, new Parameter("H", 5, 1, 50) },
                {
                    ParameterType.InnerDiameter,
                    new Parameter("d", 20, 5, null)
                },
                {
                    ParameterType.Eccentricity,
                    new Parameter("e", 5, 0, null)
                },
                { ParameterType.MinWall, new Parameter("S", 5, 0.5, 10) },
            };

        /// <summary>
        /// Возвращает фактическую толщину стенки в самом узком месте.
        /// </summary>
        public double WallThickness
        {
            get
            {
                double outerDiameter = GetValue(ParameterType.OuterDiameter);
                double innerDiameter = GetValue(ParameterType.InnerDiameter);
                double eccentricity = GetValue(ParameterType.Eccentricity);

                return ((outerDiameter - innerDiameter) / 2) - eccentricity;
            }
        }

        /// <summary>
        /// Возвращает введённое значение параметра.
        /// </summary>
        /// <param name="type">Тип параметра.</param>
        /// <returns>Текущее значение в миллиметрах.</returns>
        public double GetValue(ParameterType type)
        {
            return _parameters[type].Value;
        }

        /// <summary>
        /// Сохраняет введённое значение для последующей проверки.
        /// </summary>
        /// <param name="type">Тип параметра.</param>
        /// <param name="value">Введённое значение в миллиметрах.</param>
        public void SetValue(ParameterType type, double value)
        {
            _parameters[type].Value = value;
        }

        /// <summary>
        /// Возвращает допустимые границы с учётом связанных размеров шайбы.
        /// </summary>
        /// <param name="type">Тип параметра.</param>
        /// <returns>Нижняя и верхняя границы в миллиметрах.</returns>
        public (double Minimum, double Maximum) GetRange(ParameterType type)
        {
            Parameter parameter = _parameters[type];
            double maximum = type switch
            {
                ParameterType.InnerDiameter => CalculateMaxInnerDiameter(),
                ParameterType.Eccentricity => CalculateMaxEccentricity(),

                // У остальных параметров верхняя граница задана в словаре.
                _ => parameter.FixedMaximum!.Value,
            };

            if (!parameter.FixedMaximum.HasValue
                && maximum < parameter.Minimum
                && maximum + ComparisonTolerance >= parameter.Minimum)
            {
                maximum = parameter.Minimum;
            }

            return (parameter.Minimum, maximum);
        }

        /// <summary>
        /// Проверяет параметры по допустимым диапазонам.
        /// </summary>
        /// <returns>
        /// Словарь сообщений по типам параметров. Если ошибок нет, словарь
        /// пуст.
        /// </returns>
        public Dictionary<ParameterType, string> GetErrorMessages()
        {
            var errors = new Dictionary<ParameterType, string>();
            foreach (var entry in _parameters)
            {
                Parameter parameter = entry.Value;
                var (minimum, maximum) = GetRange(entry.Key);
                double tolerance = parameter.FixedMaximum.HasValue
                    ? 0
                    : ComparisonTolerance;
                string? error = GetRangeError(
                    parameter,
                    minimum,
                    maximum,
                    tolerance);
                if (error != null)
                {
                    errors.Add(entry.Key, error);
                }
            }

            return errors;
        }

        /// <summary>
        /// Проверяет значение одного параметра и подбирает сообщение для
        /// первой найденной ошибки.
        /// </summary>
        /// <param name="parameter">Проверяемый параметр.</param>
        /// <param name="minimum">
        /// Допустимая нижняя граница в миллиметрах.
        /// </param>
        /// <param name="maximum">
        /// Допустимая верхняя граница в миллиметрах.
        /// </param>
        /// <param name="tolerance">
        /// Допуск сравнения с верхней границей в миллиметрах.
        /// </param>
        /// <returns>Текст ошибки или null, если значение допустимо.</returns>
        private static string? GetRangeError(
            Parameter parameter,
            double minimum,
            double maximum,
            double tolerance)
        {
            string symbol = parameter.Symbol;
            if (!double.IsFinite(parameter.Value))
            {
                return $"{symbol}: введите число.";
            }

            if (maximum < minimum)
            {
                return $"{symbol}: увеличьте D "
                    + "или уменьшите другие параметры.";
            }

            if (parameter.Value < minimum)
            {
                return $"{symbol}: увеличьте значение "
                    + $"до {minimum.ToString(FormatConstants.NumberFormat)} "
                    + "мм или выше.";
            }

            if (parameter.Value > maximum + tolerance)
            {
                return $"{symbol}: уменьшите значение до "
                    + $"{maximum.ToString(FormatConstants.NumberFormat)} мм.";
            }

            return null;
        }

        /// <summary>
        /// Вычисляет наибольший диаметр отверстия при заданном смещении.
        /// </summary>
        /// <returns>
        /// Верхняя граница диаметра отверстия в миллиметрах.
        /// </returns>
        private double CalculateMaxInnerDiameter()
        {
            double outerDiameter =
                GetValueForCalculation(ParameterType.OuterDiameter);
            double eccentricity =
                GetValueForCalculation(ParameterType.Eccentricity);
            double minWall = GetValueForCalculation(ParameterType.MinWall);

            return outerDiameter - (2 * (eccentricity + minWall));
        }

        /// <summary>
        /// Вычисляет наибольшее смещение отверстия при заданном диаметре.
        /// </summary>
        /// <returns>Верхняя граница эксцентриситета в миллиметрах.</returns>
        private double CalculateMaxEccentricity()
        {
            double outerDiameter =
                GetValueForCalculation(ParameterType.OuterDiameter);
            double innerDiameter =
                GetValueForCalculation(ParameterType.InnerDiameter);
            double minWall = GetValueForCalculation(ParameterType.MinWall);

            return ((outerDiameter - innerDiameter) / 2) - minWall;
        }

        /// <summary>
        /// Ограничивает значение постоянными границами перед расчётом
        /// диапазона другого параметра.
        /// </summary>
        /// <param name="type">
        /// Тип параметра, значение которого нужно для расчёта.
        /// </param>
        /// <returns>
        /// Значение для подстановки в формулу в миллиметрах.
        /// </returns>
        private double GetValueForCalculation(ParameterType type)
        {
            Parameter parameter = _parameters[type];
            return Math.Clamp(
                parameter.Value,
                parameter.Minimum,
                parameter.FixedMaximum ?? double.PositiveInfinity);
        }
    }
}
