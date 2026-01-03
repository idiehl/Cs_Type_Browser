
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TypeBrowser.Wpf.ViewModels;

namespace TypeBrowser.Wpf
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }

        private Point _dragStart;
        private void Tree_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStart = e.GetPosition(null);
        }

        private void Tree_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            var pos = e.GetPosition(null);
            if (SystemParameters.MinimumHorizontalDragDistance < System.Math.Abs(pos.X - _dragStart.X) ||
                SystemParameters.MinimumVerticalDragDistance < System.Math.Abs(pos.Y - _dragStart.Y))
            {
                if (Tree.SelectedItem is TypeNodeViewModel vm && vm.IsType)
                {
                    var data = new DataObject(DataFormats.StringFormat, vm.FullName);
                    DragDrop.DoDragDrop(Tree, data, DragDropEffects.Copy);
                }
            }
        }

        private void Tree_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (Tree.SelectedItem is TypeNodeViewModel vm && vm.IsType)
            {
                Clipboard.SetText(vm.FullName);
                MessageBox.Show($"Copied: {vm.FullName}", "Type Browser", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}
