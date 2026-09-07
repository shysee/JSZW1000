namespace JSZW1000A
{
    internal static class RuntimeConfigPaths
    {
        public static string ConfigDirectory => Path.Combine(Application.StartupPath, "Config");

        public static string MainConfigFile => Path.Combine(ConfigDirectory, "Config.ini");

        public static string AngleAdditFile => Path.Combine(ConfigDirectory, "angleAddit.txt");

        public static string AngleMapWorkbook => Path.Combine(ConfigDirectory, "AngleMap.xlsx");

        public static string AdvancedParameterWorkbook => Path.Combine(ConfigDirectory, "Folder data values.xlsx");
    }
}
