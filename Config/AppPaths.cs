using System.IO;

namespace Windows_Programming_project
{
    public static class AppPaths
    {
        private static readonly string AssetsDir =
            Path.Combine(AppContext.BaseDirectory, "Assets");

        public static string Logo => Path.Combine(AssetsDir, "333.png");
        public static string FullMenu => Path.Combine(AssetsDir, "new المنيو .png");

        // اسم الصورة = اسم المشروب + .png، ماعدا الاسبريسو صورته 1.png
        public static string GetDrinkImage(string drinkName)
        {
            string file = drinkName == "اسبريسو" ? "1.png" : drinkName + ".png";
            return Path.Combine(AssetsDir, file);
        }
    }
}