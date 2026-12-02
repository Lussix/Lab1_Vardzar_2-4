using Lab1_Vardzar_2_4.ViewModels;

namespace Lab1_Vardzar_2_4.Views
{
    public partial class LogsPage : ContentPage
    {
        private readonly LogsViewModel _vm;

        public LogsPage(LogsViewModel vm)
        {
            InitializeComponent();
            BindingContext = _vm = vm;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _vm.LoadAsync();   // щоразу при відкритті екрана читаємо свіжі логи
        }
    }
}