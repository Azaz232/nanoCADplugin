namespace WasherPlugin.Tests
{
    using System;
    using NUnit.Framework;
    using WasherPlugin.Model;

    [TestFixture]
    internal sealed class WasherParametersTests
    {
        [TestCase(
            TestName = "Начальные параметры соответствуют проекту системы")]
        public void DefaultParameters_ReturnExpectedDimensions()
        {
            var parameters = new WasherParameters();

            Assert.That(
                parameters.GetValue(ParameterType.OuterDiameter),
                Is.EqualTo(60));
            Assert.That(
                parameters.GetValue(ParameterType.Thickness),
                Is.EqualTo(5));
            Assert.That(
                parameters.GetValue(ParameterType.InnerDiameter),
                Is.EqualTo(20));
            Assert.That(
                parameters.GetValue(ParameterType.Eccentricity),
                Is.EqualTo(5));
            Assert.That(
                parameters.GetValue(ParameterType.MinWall),
                Is.EqualTo(5));
            Assert.That(parameters.WallThickness, Is.EqualTo(15));
            Assert.That(
                parameters.GetRange(ParameterType.Eccentricity),
                Is.EqualTo((0.0, 15.0)));
            Assert.That(
                parameters.GetRange(ParameterType.InnerDiameter),
                Is.EqualTo((5.0, 40.0)));
            Assert.That(parameters.ChamferEnabled, Is.False);
            Assert.That(parameters.GetErrorMessages(), Is.Empty);
        }

        [TestCase(TestName = "Обозначения параметров соответствуют чертежу")]
        public void GetSymbol_ReturnsExpectedSymbols()
        {
            var parameters = new WasherParameters();

            Assert.That(
                parameters.GetSymbol(ParameterType.OuterDiameter),
                Is.EqualTo("D"));
            Assert.That(
                parameters.GetSymbol(ParameterType.InnerDiameter),
                Is.EqualTo("d"));
            Assert.That(
                parameters.GetSymbol(ParameterType.Thickness),
                Is.EqualTo("H"));
            Assert.That(
                parameters.GetSymbol(ParameterType.Eccentricity),
                Is.EqualTo("e"));
            Assert.That(
                parameters.GetSymbol(ParameterType.MinWall),
                Is.EqualTo("S"));
            Assert.That(
                parameters.GetSymbol(ParameterType.ChamferWidth),
                Is.EqualTo("c"));
        }

        [TestCase(TestName = "При пустом D нельзя вычислить границы d и e")]
        public void MissingOuterDiameter_ReportsUnavailableRanges()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.OuterDiameter, double.NaN);

            var errors = parameters.GetErrorMessages();
            Assert.That(
                errors[ParameterType.OuterDiameter],
                Is.EqualTo("введите число."));
            Assert.That(
                errors[ParameterType.InnerDiameter],
                Is.EqualTo("невозможно рассчитать допустимый диапазон."));
            Assert.That(
                errors[ParameterType.Eccentricity],
                Is.EqualTo("невозможно рассчитать допустимый диапазон."));
        }

        [TestCase(TestName = "Диапазоны d и e пересчитываются по формулам")]
        public void DependentRanges_RecalculateAfterChanges()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.Eccentricity, 10);

            Assert.That(
                parameters.GetRange(ParameterType.InnerDiameter),
                Is.EqualTo((5.0, 30.0)));

            parameters.SetValue(ParameterType.InnerDiameter, 32);
            Assert.That(
                parameters.GetRange(ParameterType.Eccentricity),
                Is.EqualTo((0.0, 9.0)));
            Assert.That(
                parameters.GetErrorMessages().Keys,
                Is.EquivalentTo(new[]
                {
                    ParameterType.InnerDiameter,
                    ParameterType.Eccentricity,
                }));
        }

        [TestCase(
            TestName = "Ошибки всех пяти параметров возвращаются вместе")]
        public void InvalidInputs_ReportErrorsForAllParameters()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.OuterDiameter, 210);
            parameters.SetValue(ParameterType.Thickness, 0.5);
            parameters.SetValue(ParameterType.InnerDiameter, 4);
            parameters.SetValue(ParameterType.Eccentricity, -1);
            parameters.SetValue(ParameterType.MinWall, 12);

            Assert.That(
                parameters.GetRange(ParameterType.InnerDiameter),
                Is.EqualTo((5.0, 180.0)));
            Assert.That(
                parameters.GetRange(ParameterType.Eccentricity),
                Is.EqualTo((0.0, 87.5)));
            Assert.That(
                parameters.GetValue(ParameterType.OuterDiameter),
                Is.EqualTo(210));
            Assert.That(
                parameters.GetValue(ParameterType.MinWall),
                Is.EqualTo(12));
            Assert.That(
                parameters.GetErrorMessages().Keys,
                Is.EquivalentTo(new[]
                {
                    ParameterType.OuterDiameter,
                    ParameterType.Thickness,
                    ParameterType.InnerDiameter,
                    ParameterType.Eccentricity,
                    ParameterType.MinWall,
                }));
        }

        [TestCase(TestName = "Минимальная стенка принимается на границе")]
        public void MinimumWallBoundary_IsAccepted()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.InnerDiameter, 40);

            Assert.That(
                parameters.WallThickness,
                Is.EqualTo(parameters.GetValue(ParameterType.MinWall)));
            Assert.That(parameters.GetErrorMessages(), Is.Empty);
        }

        [TestCase(TestName = "Нарушение ограничения стенки помечает d и e")]
        public void InsufficientWall_ReportsDependentParameters()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.InnerDiameter, 40.01);

            Assert.That(
                parameters.GetErrorMessages().Keys,
                Is.EquivalentTo(new[]
                {
                    ParameterType.InnerDiameter,
                    ParameterType.Eccentricity,
                }));
        }

        [TestCase(
            TestName = "Округление сохраняет одно допустимое значение")]
        public void RoundedRange_ShowsAndAcceptsSingleAllowedValue()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.OuterDiameter, 20.4);
            parameters.SetValue(ParameterType.InnerDiameter, 5);
            parameters.SetValue(ParameterType.Eccentricity, 0);
            parameters.SetValue(ParameterType.MinWall, 7.7);

            Assert.That(
                parameters.GetRange(ParameterType.Eccentricity),
                Is.EqualTo((0.0, 0.0)));
            Assert.That(
                parameters.GetRange(ParameterType.InnerDiameter),
                Is.EqualTo((5.0, 5.0)));
            Assert.That(parameters.GetErrorMessages(), Is.Empty);
        }

        [TestCase(
            TestName = "Недопустимый диапазон предлагает изменить размеры")]
        public void ImpossibleRange_SuggestsChangingOtherDimensions()
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.OuterDiameter, 20);
            parameters.SetValue(ParameterType.InnerDiameter, 5);
            parameters.SetValue(ParameterType.Eccentricity, 0);
            parameters.SetValue(ParameterType.MinWall, 10);

            var errors = parameters.GetErrorMessages();
            Assert.That(
                errors[ParameterType.InnerDiameter],
                Does.Contain("увеличьте D"));
            Assert.That(
                errors[ParameterType.Eccentricity],
                Does.Contain("увеличьте D"));
        }

        [TestCase(
            ParameterType.OuterDiameter,
            20,
            200,
            TestName = "D принимает границы 20 и 200 мм")]
        [TestCase(
            ParameterType.Thickness,
            1,
            50,
            TestName = "H принимает границы 1 и 50 мм")]
        [TestCase(
            ParameterType.MinWall,
            0.5,
            10,
            TestName = "S принимает границы 0,5 и 10 мм")]
        public void FixedParameterLimits_AcceptBoundaries(
            ParameterType type,
            double minimum,
            double maximum)
        {
            var parameters = new WasherParameters();
            parameters.SetValue(type, minimum);
            Assert.That(
                parameters.GetErrorMessages().ContainsKey(type),
                Is.False);

            parameters.SetValue(type, maximum);
            Assert.That(
                parameters.GetErrorMessages().ContainsKey(type),
                Is.False);
        }

        [TestCase(
            ParameterType.OuterDiameter,
            19,
            TestName = "D отклоняется ниже 20 мм")]
        [TestCase(
            ParameterType.OuterDiameter,
            201,
            TestName = "D отклоняется выше 200 мм")]
        [TestCase(
            ParameterType.Thickness,
            0.9,
            TestName = "H отклоняется ниже 1 мм")]
        [TestCase(
            ParameterType.Thickness,
            51,
            TestName = "H отклоняется выше 50 мм")]
        [TestCase(
            ParameterType.MinWall,
            0.4,
            TestName = "S отклоняется ниже 0,5 мм")]
        [TestCase(
            ParameterType.MinWall,
            11,
            TestName = "S отклоняется выше 10 мм")]
        public void FixedParameterLimits_RejectValuesOutsideBoundaries(
            ParameterType type,
            double value)
        {
            var parameters = new WasherParameters();
            parameters.SetValue(type, value);

            Assert.That(
                parameters.GetErrorMessages().ContainsKey(type),
                Is.True);
        }

        [TestCase(
            double.NaN,
            TestName = "NaN отклоняется как нечисловой ввод")]
        [TestCase(
            double.PositiveInfinity,
            TestName = "Положительная бесконечность отклоняется")]
        [TestCase(
            double.NegativeInfinity,
            TestName = "Отрицательная бесконечность отклоняется")]
        public void NonFiniteInput_RequiresNumber(double value)
        {
            var parameters = new WasherParameters();
            parameters.SetValue(ParameterType.Thickness, value);

            Assert.That(
                parameters.GetErrorMessages()[ParameterType.Thickness],
                Is.EqualTo("введите число."));
        }

        [TestCase(TestName = "Фаска уменьшает допустимые диапазоны d и e")]
        public void ChamferWidth_ReducesDependentRanges()
        {
            var parameters = new WasherParameters
            {
                ChamferEnabled = true,
            };

            Assert.That(
                parameters.GetRange(ParameterType.InnerDiameter),
                Is.EqualTo((5.0, 38.0)));
            Assert.That(
                parameters.GetRange(ParameterType.Eccentricity),
                Is.EqualTo((0.0, 14.0)));
            Assert.That(parameters.GetErrorMessages(), Is.Empty);
        }

        [TestCase(TestName = "Фаска помещается по толщине шайбы")]
        public void ChamferWidth_IsLimitedByThickness()
        {
            var parameters = new WasherParameters
            {
                ChamferEnabled = true,
            };
            parameters.SetValue(ParameterType.Thickness, 2);
            parameters.SetValue(ParameterType.ChamferWidth, 2);

            Assert.That(
                parameters.GetRange(ParameterType.ChamferWidth),
                Is.EqualTo((0.0, 2.0)));
            Assert.That(parameters.GetErrorMessages(), Is.Empty);

            parameters.SetValue(ParameterType.ChamferWidth, 2.1);
            Assert.That(
                parameters.GetErrorMessages().ContainsKey(
                    ParameterType.ChamferWidth),
                Is.True);
        }

        [TestCase(TestName = "Фаска сохраняет минимальную толщину стенки")]
        public void ChamferWidth_IsLimitedByRemainingWall()
        {
            var parameters = new WasherParameters
            {
                ChamferEnabled = true,
            };
            parameters.SetValue(ParameterType.InnerDiameter, 40);
            parameters.SetValue(ParameterType.Eccentricity, 0);
            parameters.SetValue(ParameterType.ChamferWidth, 5);

            Assert.That(
                parameters.GetRange(ParameterType.ChamferWidth),
                Is.EqualTo((0.0, 5.0)));
            Assert.That(parameters.GetErrorMessages(), Is.Empty);

            parameters.SetValue(ParameterType.ChamferWidth, 5.1);
            Assert.That(
                parameters.GetErrorMessages().ContainsKey(
                    ParameterType.ChamferWidth),
                Is.True);
        }

        [TestCase(TestName = "Нулевая ширина фаски отклоняется")]
        public void EnabledChamfer_RequiresPositiveWidth()
        {
            var parameters = new WasherParameters
            {
                ChamferEnabled = true,
            };
            parameters.SetValue(ParameterType.ChamferWidth, 0);

            Assert.That(
                parameters.GetErrorMessages()[ParameterType.ChamferWidth],
                Is.EqualTo("задайте ширину больше 0 мм."));
        }
    }
}
