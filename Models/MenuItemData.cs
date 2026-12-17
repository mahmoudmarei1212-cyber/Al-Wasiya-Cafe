namespace Windows_Programming_project
{
    public class MenuItemData
    {
        public string Name { get; }
        public decimal BasePrice { get; }
        public string Category { get; }
        public string ImagePath { get; }

        public MenuItemData(string name, decimal price, string category, string imagePath)
        {
            Name = name; BasePrice = price; Category = category; ImagePath = imagePath;
        }
    }
}