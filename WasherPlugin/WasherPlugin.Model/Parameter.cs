namespace WasherPlugin.Model
{
    /// <summary>
    /// Хранит размерное обозначение, значение и границы параметра шайбы.
    /// </summary>
    internal sealed class Parameter
    {
        /// <summary>
        /// Создаёт параметр с начальным значением и заданными границами.
        /// </summary>
        /// <param name="symbol">Обозначение параметра для чертежа.</param>
        /// <param name="value">Начальное значение в миллиметрах.</param>
        /// <param name="minimum">Нижняя граница в миллиметрах.</param>
        /// <param name="fixedMaximum">
        /// Постоянная верхняя граница в миллиметрах, если она задана.
        /// </param>
        public Parameter(
            string symbol,
            double value,
            double minimum,
            double? fixedMaximum)
        {
            //TODO: почему тут нет валидаций на зависимости и значение символа?
            Symbol = symbol;
            Value = value;
            Minimum = minimum;
            FixedMaximum = fixedMaximum;
        }

        /// <summary>
        /// Возвращает размерное обозначение параметра для чертежа.
        /// </summary>
        public string Symbol { get; }

        /// <summary>
        /// Получает или задаёт текущее значение параметра в миллиметрах.
        /// </summary>
        public double Value { get; set; }

        /// <summary>
        /// Возвращает постоянную нижнюю границу в миллиметрах.
        /// </summary>
        public double Minimum { get; }

        /// <summary>
        /// Возвращает постоянную верхнюю границу в миллиметрах или null для
        /// зависимого параметра.
        /// </summary>
        public double? FixedMaximum { get; }
    }
}
