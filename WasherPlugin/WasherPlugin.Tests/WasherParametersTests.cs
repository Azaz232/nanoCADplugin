namespace WasherPlugin.Tests
{
    using System;
    using System.Linq;
    using WasherPlugin.Model;

    /// <summary>
    /// Проверяет расчёт размеров и правила валидации без запуска nanoCAD.
    /// </summary>
    internal static class WasherParametersTests
    {
        /// <summary>
        /// Запускает все сценарии модульной проверки параметров.
        /// </summary>
        public static void Main()
        {
            DefaultParameters_ReturnExpectedDimensions();
            DependentRanges_RecalculateAfterChanges();
            InvalidInputs_ClampAndReportFiveErrors();
            UpperLimits_AcceptBoundaryAndRejectThinWall();
            RoundedRange_ShowsAndAcceptsSingleAllowedValue();
            ImpossibleRange_SuggestsChangingOtherDimensions();
            NonFiniteInput_RequiresNumber(double.NaN);
            NonFiniteInput_RequiresNumber(double.PositiveInfinity);
            Console.WriteLine("Проверки WasherParameters пройдены.");
        }

        /// <summary>
        /// Проверяет диапазоны, толщину стенки и валидность начальных
        /// размеров.
        /// </summary>
        private static void DefaultParameters_ReturnExpectedDimensions()
        {
            var parameters = new WasherParameters();

            Require(
                parameters.WallThickness == 15,
                "Толщина стенки по умолчанию.");
            Require(
                parameters.GetRange(ParameterType.Eccentricity) == (0, 15),
                "Диапазон e по умолчанию.");
            Require(
                parameters.GetRange(ParameterType.InnerDiameter) == (5, 40),
                "Диапазон d по умолчанию.");
            Require(
                parameters.GetErrorMessages().Count == 0,
                "Начальные параметры допустимы.");
        }

        /// <summary>
        /// Проверяет пересчёт зависимых границ при изменении диаметра и
        /// смещения отверстия.
        /// </summary>
        private static void DependentRanges_RecalculateAfterChanges()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.Eccentricity, 10);
            Require(
                parameters.GetRange(ParameterType.InnerDiameter) == (5, 30),
                "Изменение e пересчитывает диапазон d.");

            parameters.SetValue(ParameterType.InnerDiameter, 32);
            Require(
                parameters.GetRange(ParameterType.Eccentricity) == (0, 9),
                "Изменение d пересчитывает диапазон e.");
            var errors = parameters.GetErrorMessages();
            Require(
                errors.ContainsKey(ParameterType.InnerDiameter)
                    && errors.ContainsKey(ParameterType.Eccentricity),
                "Валидация учитывает обе пересчитанные границы.");
        }

        /// <summary>
        /// Проверяет пять ошибок одновременно и ограничение чисел при расчёте
        /// диапазонов.
        /// </summary>
        private static void InvalidInputs_ClampAndReportFiveErrors()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.OuterDiameter, 210);
            parameters.SetValue(ParameterType.Thickness, 0.5);
            parameters.SetValue(ParameterType.InnerDiameter, 4);
            parameters.SetValue(ParameterType.Eccentricity, -1);
            parameters.SetValue(ParameterType.MinWall, 12);

            Require(
                parameters.GetRange(ParameterType.InnerDiameter) == (5, 180),
                "Диапазон d при ошибочном вводе.");
            Require(
                parameters.GetRange(ParameterType.Eccentricity) == (0, 87.5),
                "Диапазон e при ошибочном вводе.");
            Require(
                parameters.GetValue(ParameterType.OuterDiameter) == 210
                    && parameters.GetValue(ParameterType.MinWall) == 12,
                "Введённые значения сохранены.");
            var errors = parameters.GetErrorMessages();
            Require(
                Enum.GetValues<ParameterType>().All(errors.ContainsKey),
                "Пять ошибочных полей из макета.");
        }

        /// <summary>
        /// Проверяет допустимость граничного значения и отклонение слишком
        /// тонкой стенки.
        /// </summary>
        private static void UpperLimits_AcceptBoundaryAndRejectThinWall()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.InnerDiameter, 40);

            Require(
                parameters.WallThickness
                    == parameters.GetValue(ParameterType.MinWall),
                "Граничная стенка.");
            Require(
                parameters.GetErrorMessages().Count == 0,
                "Граничные параметры допустимы.");

            parameters.SetValue(ParameterType.InnerDiameter, 40.01);
            var errors = parameters.GetErrorMessages();
            Require(
                errors.ContainsKey(ParameterType.InnerDiameter)
                    && errors.ContainsKey(ParameterType.Eccentricity),
                "Стенка меньше S.");
        }

        /// <summary>
        /// Проверяет диапазон с единственным значением при погрешности
        /// округления.
        /// </summary>
        private static void RoundedRange_ShowsAndAcceptsSingleAllowedValue()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.OuterDiameter, 20.4);
            parameters.SetValue(ParameterType.InnerDiameter, 5);
            parameters.SetValue(ParameterType.Eccentricity, 0);
            parameters.SetValue(ParameterType.MinWall, 7.7);

            Require(
                parameters.GetRange(ParameterType.Eccentricity) == (0, 0),
                "Из-за округления не пропадает допустимое значение e = 0.");
            Require(
                parameters.GetRange(ParameterType.InnerDiameter) == (5, 5),
                "Из-за округления не пропадает допустимое значение d = 5.");
            Require(
                parameters.GetErrorMessages().Count == 0,
                "Граничное значение допустимо.");
        }

        /// <summary>
        /// Проверяет подсказки для случая, когда допустимый диапазон
        /// отсутствует.
        /// </summary>
        private static void ImpossibleRange_SuggestsChangingOtherDimensions()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.OuterDiameter, 20);
            parameters.SetValue(ParameterType.InnerDiameter, 5);
            parameters.SetValue(ParameterType.Eccentricity, 0);
            parameters.SetValue(ParameterType.MinWall, 10);

            var errors = parameters.GetErrorMessages();
            Require(
                errors[ParameterType.InnerDiameter].Contains("увеличьте D")
                    && errors[ParameterType.Eccentricity]
                        .Contains("увеличьте D"),
                "Подсказка при отсутствии допустимого диапазона.");
        }

        /// <summary>
        /// Проверяет сообщение об ошибке при значении, которое не является
        /// конечным числом.
        /// </summary>
        /// <param name="value">Проверяемое неконечное значение.</param>
        private static void NonFiniteInput_RequiresNumber(double value)
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.Thickness, value);

            Require(
                parameters.GetErrorMessages()[ParameterType.Thickness]
                    == "H: введите число.",
                "Сообщение при нечисловом вводе.");
        }

        /// <summary>
        /// Прерывает сценарий проверки, если его условие не выполнено.
        /// </summary>
        /// <param name="condition">Проверяемое условие.</param>
        /// <param name="message">Описание причины провала проверки.</param>
        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
