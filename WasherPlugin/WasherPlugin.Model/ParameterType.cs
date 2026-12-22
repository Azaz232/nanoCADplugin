namespace WasherPlugin.Model
{
    /// <summary>
    /// Определяет виды размеров и ограничений эксцентриковой шайбы.
    /// </summary>
    public enum ParameterType
    {
        /// <summary>
        /// Внешний диаметр шайбы D.
        /// </summary>
        OuterDiameter,

        /// <summary>
        /// Толщина шайбы H.
        /// </summary>
        Thickness,

        /// <summary>
        /// Диаметр отверстия d.
        /// </summary>
        InnerDiameter,

        /// <summary>
        /// Смещение центра отверстия e вдоль оси X.
        /// </summary>
        Eccentricity,

        /// <summary>
        /// Минимальная допустимая толщина стенки S.
        /// </summary>
        MinWall,

        /// <summary>
        /// Ширина фаски на отверстии c.
        /// </summary>
        ChamferWidth,
    }
}
