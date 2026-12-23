namespace StressTesting
{
    using System;
    using System.ComponentModel;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Измеряет среднюю занятость процессора между двумя отсчётами Windows.
    /// </summary>
    internal sealed class CpuMeter
    {
        /// <summary>
        /// Предыдущие суммарные показания по логическим процессорам.
        /// </summary>
        private (long Idle, long Total) _previous = ReadTimes();

        /// <summary>
        /// Получает долю занятого времени за интервал очередного построения.
        /// </summary>
        /// <returns>Загрузка процессора в процентах.</returns>
        public double ReadPercent()
        {
            var current = ReadTimes();
            long idle = current.Idle - _previous.Idle;
            long total = current.Total - _previous.Total;
            _previous = current;
            if (total <= 0)
            {
                throw new InvalidOperationException(
                    "Не удалось измерить время процессора.");
            }

            return Math.Clamp(100.0 * (total - idle) / total, 0, 100);
        }

        /// <summary>
        /// Читает счётчики простоя и общего времени с момента запуска ОС.
        /// </summary>
        /// <returns>Время простоя и полное время в единицах 100 нс.</returns>
        private static (long Idle, long Total) ReadTimes()
        {
            if (!GetSystemTimes(
                out long idle, out long kernel, out long user))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            // Windows уже включает время простоя в счётчик ядра.
            return (idle, kernel + user);
        }

        /// <summary>
        /// Запрашивает системные счётчики времени у Windows.
        /// </summary>
        /// <param name="idle">Время простоя.</param>
        /// <param name="kernel">Время в режиме ядра с учётом простоя.</param>
        /// <param name="user">Время в пользовательском режиме.</param>
        /// <returns>Признак успешного чтения.</returns>
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(
            out long idle,
            out long kernel,
            out long user);
    }
}
