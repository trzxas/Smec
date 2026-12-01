using Smec.ViewModels;
using System.Windows;

namespace Smec
{
    public partial class LinkPropertiesWindow : Window
    {
        private readonly LinkVm _linkVm;

        public LinkPropertiesWindow(LinkVm linkVm)
        {
            InitializeComponent();
            _linkVm = linkVm;
            DataContext = linkVm;

            string from = $"{linkVm.Model.PortA.Owner?.Designator ?? "?"} (пин {linkVm.Model.PortA.PinNumber})";
            string to = $"{linkVm.Model.PortB.Owner?.Designator ?? "?"} (пин {linkVm.Model.PortB.PinNumber})";
            ConnectionInfoText.Text = $"{from}  →  {to}";
        }

        private void OnResetOffsetsClick(object sender, RoutedEventArgs e)
        {
            _linkVm.ResetSegmentOffsets();
        }

        private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
    }
}

