namespace SupremeVBE
{
    /// <summary>
    /// Stable COM identity. scripts/Register-SupremeVBE.ps1 reads these fields by reflection.
    /// </summary>
    public static class AddInIds
    {
        public const string ConnectProgId = "SupremeVBE.Connect";
        public const string ConnectClsid = "38460F14-278F-4ACB-9361-19FF3D6CE44F";
        public const string ToolWindowProgId = "SupremeVBE.ToolWindowHost";
        public const string ToolWindowClsid = "06AEB389-C744-4688-8B0F-5AF4E45CBA11";

        /// <summary>
        /// Identifies dock layout in the VBE. This is not a COM CLSID and is not registered.
        /// </summary>
        public const string ToolWindowPosition = "95F5C669-79E9-47D5-A8D4-5C7CD7B381F4";

        public const string FriendlyName = "SupremeVBE";
        public const string Description = "VBE の中で動くコードエディター拡張です。";

        public static string Version
        {
            get
            {
                System.Version? version = typeof(AddInIds).Assembly.GetName().Version;
                return version == null ? "0.0.0.0" : version.ToString();
            }
        }
    }
}
