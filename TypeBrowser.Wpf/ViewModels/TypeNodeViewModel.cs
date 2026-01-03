using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using TypeBrowser.Wpf.Models;

namespace TypeBrowser.Wpf.ViewModels
{
    public sealed class TypeNodeViewModel : INotifyPropertyChanged
    {
        private bool _isExpanded;
        public string Name { get; }
        public string DisplayName { get; private set; }
        public string? FullName { get; }
        public bool IsType { get; }
        public ObservableCollection<TypeNodeViewModel> Children { get; } = new();
        public TypeNodeViewModel? Parent { get; }

        public bool IsExpanded
        {
            get => _isExpanded;
            set { if (_isExpanded != value) { _isExpanded = value; OnPropertyChanged(); } }
        }

        public TypeNodeViewModel(TypeNode node, TypeNodeViewModel? parent = null)
        {
            Name = node.Name;
            DisplayName = node.DisplayName;
            FullName = node.FullName;
            IsType = node.IsType;
            Parent = parent;
            foreach (var c in node.Children) Children.Add(new TypeNodeViewModel(c, this));
        }

        public void SetPretty(bool pretty)
        {
            DisplayName = pretty ? Pretty(DisplayName) : Raw(DisplayName);
            OnPropertyChanged(nameof(DisplayName));
            foreach (var c in Children) c.SetPretty(pretty);
        }

        private static string Pretty(string s)
        {
            // Convert Foo`3 -> Foo<T1,T2,T3>
            var idx = s.IndexOf('`');
            if (idx > 0 && int.TryParse(s[(idx+1)..], out var n) && n > 0)
            {
                return s[..idx] + "<" + string.Join(',', System.Linq.Enumerable.Range(1, n).Select(i => $"T{i}")) + ">";
            }
            return s;
        }
        private static string Raw(string s) => s; // no-op, we don't keep original separate in this simple impl

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}