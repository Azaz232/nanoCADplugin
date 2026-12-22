namespace WasherPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Globalization;
    using System.Windows.Forms;
    using WasherPlugin.Model;
    using WasherPlugin.Wrapper;
    using CadException = Teigha.Runtime.Exception;

    /// <summary>
    /// Принимает размеры шайбы и показывает результаты проверки.
    /// </summary>
    public sealed class WasherForm : Form
    {
        /// <summary>
        /// Модель размеров и ограничений шайбы.
        /// </summary>
        private readonly WasherParameters _parameters =
            new WasherParameters();

        /// <summary>
        /// Построитель трёхмерной модели шайбы.
        /// </summary>
        private readonly WasherBuilder _builder = new WasherBuilder();

        /// <summary>
        /// Поля ввода, сгруппированные по типу параметра.
        /// </summary>
        private readonly Dictionary<ParameterType, TextBox> _textBoxes =
            new Dictionary<ParameterType, TextBox>();

        /// <summary>
        /// Подписи допустимых диапазонов, сгруппированные по типу параметра.
        /// </summary>
        private readonly Dictionary<ParameterType, Label> _rangeLabels =
            new Dictionary<ParameterType, Label>();

        /// <summary>
        /// Подпись для вывода сообщений проверки.
        /// </summary>
        private readonly FlowLayoutPanel _errorMessages =
            new FlowLayoutPanel();

        /// <summary>
        /// Кнопка построения, доступная после успешной проверки размеров.
        /// </summary>
        private readonly Button _buildButton = new Button();

        /// <summary>
        /// Включает фаску на верхней кромке отверстия.
        /// </summary>
        private readonly CheckBox _chamferCheckBox = new CheckBox();

        /// <summary>
        /// Запрашивает построение вида сверху на отдельном листе.
        /// </summary>
        private readonly CheckBox _topViewCheckBox = new CheckBox();

        /// <summary>
        /// Создаёт элементы окна и отображает начальные диапазоны и сообщения
        /// проверки.
        /// </summary>
        public WasherForm()
        {
            InitializeLayout();
            ReadParameters();
            UpdateLimits();
            ShowErrors(_parameters.GetErrorMessages());
        }

        /// <summary>
        /// Подбирает подпись строки по типу параметра.
        /// </summary>
        /// <param name="parameter">Тип параметра.</param>
        /// <returns>Название параметра с его обозначением.</returns>
        private static (string Name, string Symbol) GetParameterCaption(
            ParameterType parameter)
        {
            return parameter switch
            {
                ParameterType.OuterDiameter => ("Внешний диаметр", "D"),
                ParameterType.Thickness => ("Толщина шайбы", "H"),
                ParameterType.InnerDiameter => ("Диаметр отверстия", "d"),
                ParameterType.Eccentricity => ("Эксцентриситет", "e"),
                ParameterType.MinWall => ("Мин. толщина стенки", "S"),
                ParameterType.ChamferWidth => ("Ширина фаски", "c"),
                _ => throw new ArgumentOutOfRangeException(nameof(parameter)),
            };
        }

        /// <summary>
        /// Преобразует текст в число, принимая запятую или точку как
        /// десятичный разделитель.
        /// </summary>
        /// <param name="text">Текст из поля ввода.</param>
        /// <returns>
        /// Конечное число или double.NaN, если число прочитать не удалось.
        /// </returns>
        private static double ReadValue(string text)
        {
            text = text.Replace(',', '.');
            bool parsed = double.TryParse(
                text,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out double value);
            return parsed && double.IsFinite(value) ? value : double.NaN;
        }

        /// <summary>
        /// Готовит текст диапазона для подписи рядом с полем ввода.
        /// </summary>
        /// <param name="minimum">Нижняя граница в миллиметрах.</param>
        /// <param name="maximum">Верхняя граница в миллиметрах.</param>
        /// <returns>
        /// Текст с границами или пояснение, почему диапазон недоступен.
        /// </returns>
        private static string FormatRange(double minimum, double maximum)
        {
            if (!double.IsFinite(maximum))
            {
                return "Диапазон не рассчитан";
            }

            if (maximum < minimum)
            {
                return "Нет допустимых значений";
            }

            return $"{minimum.ToString(FormatConstants.NumberFormat)}"
                + $"–{maximum.ToString(FormatConstants.NumberFormat)} мм";
        }

        /// <summary>
        /// Добавляет подписи параметров к сообщениям проверки.
        /// </summary>
        /// <param name="errors">Сообщения по типам параметров.</param>
        /// <returns>Список сообщений с подписями полей.</returns>
        private static List<string> FormatErrorMessages(
            IReadOnlyDictionary<ParameterType, string> errors)
        {
            var messages = new List<string>(errors.Count);
            foreach (var error in errors)
            {
                var caption = GetParameterCaption(error.Key);
                messages.Add(
                    $"{caption.Name} {caption.Symbol}: {error.Value}");
            }

            return messages;
        }

        /// <summary>
        /// Создаёт строки параметров, область сообщений и кнопку построения.
        /// </summary>
        private void InitializeLayout()
        {
            Text = "Эксцентриковая шайба";
            AutoScaleMode = AutoScaleMode.Font;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            var layout = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            int row = 0;
            foreach (var parameter in Enum.GetValues<ParameterType>())
            {
                if (parameter == ParameterType.ChamferWidth)
                {
                    continue;
                }

                AddParameterRow(layout, parameter, row++);
            }

            _chamferCheckBox.Text = "Добавить фаску 45°";
            _chamferCheckBox.AutoSize = true;
            _chamferCheckBox.Margin = new Padding(3, 8, 3, 3);
            _chamferCheckBox.CheckedChanged += ChamferCheckBox_CheckedChanged;
            layout.Controls.Add(_chamferCheckBox, 0, row);
            layout.SetColumnSpan(_chamferCheckBox, layout.ColumnCount);
            row++;

            AddParameterRow(layout, ParameterType.ChamferWidth, row++);
            _textBoxes[ParameterType.ChamferWidth].Enabled = false;

            _topViewCheckBox.Text = "Построить вид сверху";
            _topViewCheckBox.AutoSize = true;
            _topViewCheckBox.Margin = new Padding(3, 8, 3, 3);
            layout.Controls.Add(_topViewCheckBox, 0, row);
            layout.SetColumnSpan(_topViewCheckBox, layout.ColumnCount);
            row++;

            int errorsRow = row;
            _errorMessages.AutoSize = true;
            _errorMessages.MaximumSize = new Size(480, 0);
            _errorMessages.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _errorMessages.FlowDirection = FlowDirection.TopDown;
            _errorMessages.WrapContents = false;
            _errorMessages.Margin = Padding.Empty;
            var errorsGroup = new GroupBox
            {
                Text = "Ошибки ввода",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                Margin = new Padding(3, 8, 3, 8),
                Padding = new Padding(8),
            };
            _errorMessages.Dock = DockStyle.Top;
            errorsGroup.Controls.Add(_errorMessages);
            layout.Controls.Add(errorsGroup, 0, errorsRow);
            layout.SetColumnSpan(errorsGroup, layout.ColumnCount);

            _buildButton.Text = "Построить";
            _buildButton.AutoSize = true;
            _buildButton.Anchor = AnchorStyles.Right;
            _buildButton.Click += BuildButton_Click;
            layout.Controls.Add(_buildButton, 2, errorsRow + 1);
            AcceptButton = _buildButton;

            Controls.Add(layout);
        }

        /// <summary>
        /// Считывает введённые размеры, пересчитывает диапазоны и обновляет
        /// сообщения проверки.
        /// </summary>
        /// <param name="sender">Поле ввода, вызвавшее событие.</param>
        /// <param name="e">Данные события изменения текста.</param>
        private void TextBox_TextChanged(object? sender, EventArgs e)
        {
            ReadParameters();
            UpdateLimits();
            ShowErrors(_parameters.GetErrorMessages());
        }

        /// <summary>
        /// Включает или выключает ввод ширины фаски и её проверку.
        /// </summary>
        /// <param name="sender">Флажок, вызвавший событие.</param>
        /// <param name="e">Данные события изменения состояния.</param>
        private void ChamferCheckBox_CheckedChanged(
            object? sender,
            EventArgs e)
        {
            _textBoxes[ParameterType.ChamferWidth].Enabled =
                _chamferCheckBox.Checked;
            ReadParameters();
            UpdateLimits();
            ShowErrors(_parameters.GetErrorMessages());
        }

        /// <summary>
        /// Запускает построение и закрывает форму после успеха либо
        /// показывает причину ошибки.
        /// </summary>
        /// <param name="sender">Кнопка, вызвавшая событие.</param>
        /// <param name="e">Данные события нажатия.</param>
        private void BuildButton_Click(object? sender, EventArgs e)
        {
            try
            {
                _builder.Build(_parameters);
                if (_topViewCheckBox.Checked)
                {
                    _builder.BuildTopView(_parameters);
                }

                DialogResult = DialogResult.OK;
            }
            catch (CadException exception)
            {
                ShowBuildError(exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                ShowBuildError(exception.Message);
            }
            catch (ArgumentException exception)
            {
                ShowBuildError(exception.Message);
            }
        }

        /// <summary>
        /// Преобразует текст всех полей ввода в числа и передаёт значения в
        /// модель.
        /// </summary>
        private void ReadParameters()
        {
            _parameters.ChamferEnabled = _chamferCheckBox.Checked;
            foreach (var input in _textBoxes)
            {
                _parameters.SetValue(input.Key, ReadValue(input.Value.Text));
            }
        }

        /// <summary>
        /// Запрашивает у модели диапазоны и обновляет подписи рядом с полями.
        /// </summary>
        private void UpdateLimits()
        {
            foreach (var rangeLabel in _rangeLabels)
            {
                var (minimum, maximum) = _parameters.GetRange(rangeLabel.Key);
                rangeLabel.Value.Text = FormatRange(minimum, maximum);
            }
        }

        /// <summary>
        /// Подсвечивает ошибочные поля, показывает сообщения и обновляет
        /// доступность кнопки.
        /// </summary>
        /// <param name="errors">
        /// Сообщения проверки, сгруппированные по типу параметра.
        /// </param>
        private void ShowErrors(
            IReadOnlyDictionary<ParameterType, string> errors)
        {
            foreach (var input in _textBoxes)
            {
                input.Value.BackColor = errors.ContainsKey(input.Key)
                    ? Color.MistyRose
                    : SystemColors.Window;
            }

            bool hasErrors = errors.Count != 0;
            _buildButton.Enabled = !hasErrors;
            while (_errorMessages.Controls.Count > 0)
            {
                Control message = _errorMessages.Controls[0];
                _errorMessages.Controls.RemoveAt(0);
                message.Dispose();
            }

            if (hasErrors)
            {
                foreach (string message in FormatErrorMessages(errors))
                {
                    AddErrorMessage(message, Color.DarkRed);
                }
            }
            else
            {
                AddErrorMessage(
                    "Ошибок нет, модель может быть построена",
                    Color.DarkGreen);
            }
        }

        /// <summary>
        /// Добавляет одну строку в область сообщений проверки.
        /// </summary>
        /// <param name="text">Текст сообщения.</param>
        /// <param name="color">Цвет текста.</param>
        private void AddErrorMessage(string text, Color color)
        {
            var message = new Label
            {
                Text = text,
                AutoSize = true,
                MaximumSize = new Size(464, 0),
                ForeColor = color,
                Margin = new Padding(0, 0, 0, 2),
            };
            _errorMessages.Controls.Add(message);
        }

        /// <summary>
        /// Создаёт строку с названием параметра, начальным значением и
        /// подписью диапазона.
        /// </summary>
        /// <param name="layout">Панель, в которую добавляется строка.</param>
        /// <param name="parameter">
        /// Тип параметра, для которого создаётся строка.
        /// </param>
        /// <param name="row">Номер строки таблицы.</param>
        private void AddParameterRow(
            TableLayoutPanel layout,
            ParameterType parameter,
            int row)
        {
            var caption = GetParameterCaption(parameter);
            double initialValue = _parameters.GetValue(parameter);
            var captionPanel = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3),
                AccessibleName = $"{caption.Name} {caption.Symbol}",
            };
            var nameLabel = new Label
            {
                Text = caption.Name,
                AutoSize = true,
                Margin = Padding.Empty,
            };
            var symbolLabel = new Label
            {
                Text = caption.Symbol,
                AutoSize = true,
                Font = new Font(Font, FontStyle.Bold),
                Margin = new Padding(3, 0, 0, 0),
            };
            var input = new TextBox
            {
                Text = initialValue.ToString(CultureInfo.CurrentCulture),
                AccessibleName = $"{caption.Name} {caption.Symbol}",
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Font = new Font(Font, FontStyle.Bold),
                Margin = new Padding(3),
            };
            var range = new Label
            {
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3),
            };
            captionPanel.Controls.Add(nameLabel);
            captionPanel.Controls.Add(symbolLabel);
            _textBoxes.Add(parameter, input);
            _rangeLabels.Add(parameter, range);
            input.TextChanged += TextBox_TextChanged;

            layout.Controls.Add(captionPanel, 0, row);
            layout.Controls.Add(input, 1, row);
            layout.Controls.Add(range, 2, row);
        }

        /// <summary>
        /// Показывает сообщение о сбое при построении шайбы.
        /// </summary>
        /// <param name="message">Текст ошибки построения.</param>
        private void ShowBuildError(string message)
        {
            MessageBox.Show(
                this,
                message,
                "Не удалось построить шайбу",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
