using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using TypeBrowser.Wpf.Models;

namespace TypeBrowser.Wpf.Services
{
    public sealed class TypeLibraryService
    {
        private readonly string _filePath;
        private FileSystemWatcher? _watcher;
        public event Action<IReadOnlyList<TypeNode>>? LibraryChanged;

        public TypeLibraryService(string filePath) => _filePath = filePath;

        public async Task LoadAsync()
        {
            var nodes = await Task.Run(() => TypeTreeParser.ParseFromFile(_filePath));
            LibraryChanged?.Invoke(nodes);
        }

        public void StartWatching()
        {
            var dir = Path.GetDirectoryName(_filePath)!;
            var file = Path.GetFileName(_filePath);
            _watcher = new FileSystemWatcher(dir, file)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
            };
            _watcher.Changed += (_,__) => DebouncedReload();
            _watcher.Created += (_,__) => DebouncedReload();
            _watcher.Renamed += (_,__) => DebouncedReload();
            _watcher.EnableRaisingEvents = true;
        }

        private readonly object _reloadLock = new();
        private System.Threading.CancellationTokenSource? _debounceCts;

        private void DebouncedReload()
        {
            lock (_reloadLock)
            {
                _debounceCts?.Cancel();
                _debounceCts = new System.Threading.CancellationTokenSource();
                var token = _debounceCts.Token;
                _ = Task.Delay(250, token).ContinueWith(async t => { if (!t.IsCanceled) await LoadAsync(); });
            }
        }
    }
}