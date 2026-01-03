using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Threading;
using TypeBrowser.Wpf.Models;
using TypeBrowser.Wpf.Services;

namespace TypeBrowser.Wpf.ViewModels
{
    public sealed class MainViewModel : INotifyPropertyChanged
    {
        private readonly TypeLibraryService _service;
        private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
        private string _searchText = string.Empty;
        private bool _prettyGenerics = true;
        private int _visibleCount;

        public ObservableCollection<TypeNodeViewModel> TypeRoots { get; } = new();
        public int VisibleCount { get => _visibleCount; private set { _visibleCount = value; OnPropertyChanged(); } }

        public string SearchText
        {
            get => _searchText;
            set { if (_searchText != value) { _searchText = value; DebounceSearch(); OnPropertyChanged(); } }
        }

        public bool PrettyGenerics
        {
            get => _prettyGenerics;
            set { if (_prettyGenerics != value) { _prettyGenerics = value; foreach (var r in TypeRoots) r.SetPretty(value); OnPropertyChanged(); } }
        }

        private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(250) };

        private List<TypeNode> _fullModel = new();

        public MainViewModel()
        {
            _service = new TypeLibraryService(Path.Combine(AppContext.BaseDirectory, "cscls.txt"));
            _service.LibraryChanged += OnLibraryChanged;
            _debounce.Tick += (_, __) => { _debounce.Stop(); ApplyFilter(); };
            _ = _service.LoadAsync();
            _service.StartWatching();
        }

        private void DebounceSearch()
        {
            _debounce.Stop();
            _debounce.Start();
        }

        private void OnLibraryChanged(IReadOnlyList<TypeNode> roots)
        {
            _fullModel = roots.ToList();
            _ui.Invoke(ApplyFilter);
        }

        private void ApplyFilter()
        {
            var search = _searchText?.Trim() ?? string.Empty;
            IEnumerable<TypeNode> modelToUse = _fullModel;
            if (!string.IsNullOrEmpty(search))
            {
                modelToUse = FilterTree(_fullModel, search);
            }
            var vms = modelToUse.Select(n => new TypeNodeViewModel(n));
            TypeRoots.Clear();
            foreach (var vm in vms) TypeRoots.Add(vm);
            foreach (var r in TypeRoots) r.SetPretty(_prettyGenerics);
            VisibleCount = CountNodes(modelToUse);
        }

        private static int CountNodes(IEnumerable<TypeNode> nodes)
        {
            int c = 0; foreach (var n in nodes) { c++; if (n.Children.Count > 0) c += CountNodes(n.Children); }
            return c;
        }

        private static IEnumerable<TypeNode> FilterTree(IEnumerable<TypeNode> roots, string term)
        {
            term = term.ToLowerInvariant();
            bool Match(TypeNode n) => (n.FullName ?? n.Name).ToLowerInvariant().Contains(term);
            TypeNode? CopyIfMatch(TypeNode n)
            {
                var matchedChildren = n.Children.Select(CopyIfMatch).Where(c => c != null).Cast<TypeNode>().ToList();
                if (Match(n) || matchedChildren.Count > 0)
                {
                    var copy = new TypeNode(n.Name, n.DisplayName) { FullName = n.FullName, IsType = n.IsType };
                    copy.Children.AddRange(matchedChildren);
                    return copy;
                }
                return null;
            }
            return roots.Select(CopyIfMatch).Where(x => x != null).Cast<TypeNode>().ToList();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}