using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ARM.Models
{
    public class MenuItemModel
    {
        public string Header { get; set; }
        public string? TagName { get; set; } // Добавляем свойство TagName
        public ICommand Command { get; set; }
        public ObservableCollection<MenuItemModel> Items { get; set; }

        public MenuItemModel()
        {
            Items = new ObservableCollection<MenuItemModel>();
        }
    }
}