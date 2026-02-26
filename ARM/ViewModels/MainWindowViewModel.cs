using ARM.Services;
using System.Linq;

namespace ARM.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        public MainViewModel MainViewModel { get; set; }

        public MainWindowViewModel(MainViewModel mainViewModel)
        {
            MainViewModel = mainViewModel;
        }
    }
}
