using Smec.Models;
using Smec.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace Smec
{
    public partial class NodePropertiesWindow : Window
    {
        private readonly NodeVm _nodeVm;

        public NodePropertiesWindow(NodeVm nodeVm)
        {
            InitializeComponent();
            _nodeVm = nodeVm;
            DataContext = nodeVm;

            // Показываем выбор цвета только для светодиода
            if (_nodeVm.Model is LED)
            {
                LedColorSection.Visibility = Visibility.Visible;
            }

            // Показываем блок номинала только для компонентов, у которых есть Value (Resistor, Capacitor, Inductor, L_Gen)
            bool hasEditableValue = _nodeVm.Model is Resistor or Capacitor or Inductor or L_Gen;
            ValueSection.Visibility = hasEditableValue ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OnPresetColorClick(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: string hex } && _nodeVm.Model is LED led)
            {
                led.ActiveColor = (Color)ColorConverter.ConvertFromString(hex);
            }
        }

        private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

        protected override void OnClosed(EventArgs e)
        {
            _nodeVm.RefreshGeometry();
            base.OnClosed(e);
        }
    }
}

