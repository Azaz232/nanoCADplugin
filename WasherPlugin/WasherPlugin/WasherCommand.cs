namespace WasherPlugin
{
    using HostMgd.ApplicationServices;
    using Teigha.Runtime;

    /// <summary>
    /// Связывает команду nanoCAD с окном плагина.
    /// </summary>
    public sealed class WasherCommand
    {
        /// <summary>
        /// Открывает форму шайбы как модальное окно nanoCAD.
        /// </summary>
        [CommandMethod("ECCWASHER")]
        public void Execute()
        {
            using (var form = new WasherForm())
            {
                form.ShowDialog(Application.MainWindow);
            }
        }
    }
}
