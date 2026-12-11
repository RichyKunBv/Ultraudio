using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Ultraudio.Core;
using Ultraudio.Models;
using Ultraudio.Services;

namespace Ultraudio.Views.Windows;

public partial class LibraryWindow : Window
{
    private readonly LibraryService _libraryService;
    private readonly Action<List<TrackModel>, bool>? _loadTracksAction;
    private List<TrackModel> _allLibraryTracks = new();
    private List<TrackModel> _currentTracks = new();
    private bool _onlyFavorites = false;

    // Required by Avalonia XAML loader
    public LibraryWindow() : this(new LibraryService(new PreferencesManager()), null) { }

    public LibraryWindow(LibraryService libraryService, Action<List<TrackModel>, bool>? loadTracksAction)
    {
        InitializeComponent();
        _libraryService = libraryService;
        _loadTracksAction = loadTracksAction;

        bool hasPlaybackAction = _loadTracksAction != null;
        BtnPlayAll.IsEnabled = hasPlaybackAction;
        BtnQueueAll.IsEnabled = hasPlaybackAction;

        _libraryService.ScanStarted += OnScanStarted;
        _libraryService.ProgressChanged += OnProgressChanged;
        _libraryService.ScanCompleted += OnScanCompleted;

        if (!hasPlaybackAction)
        {
            TxtTrackCount.Text = "Abre esta biblioteca desde la ventana principal para cargar la cola.";
            TxtDbInfo.Text = "Modo vista: sin reproductor asociado";
        }

        RefreshFoldersList();
        _ = LoadTracksAsync();
    }

    private void RefreshFoldersList()
    {
        ListFolders.ItemsSource = null;
        ListFolders.ItemsSource = _libraryService.GetLibraryFolders().ToList();
    }

    private async Task LoadTracksAsync()
    {
        try
        {
            _allLibraryTracks = await _libraryService.Database.GetAllTracksAsync();
            var favs = _libraryService.Preferences.Settings.Favorites;
            foreach (var track in _allLibraryTracks)
            {
                track.IsFavorite = favs.Contains(track.PersistentId) ||
                                   (!track.IsCueTrack && favs.Contains(track.FilePath));
            }
            PopulateFilters();
            ApplyFilters();
        }
        catch (Exception ex)
        {
            Log.Error("LibraryWindow", "Error loading library tracks", ex);
        }
    }

    private void ApplyFilters()
    {
        string query = TxtSearch.Text?.Trim() ?? string.Empty;
        string? artist = CmbArtist.SelectedItem as string;
        string? album = CmbAlbum.SelectedItem as string;
        string? genre = CmbGenre.SelectedItem as string;

        var tracks = _allLibraryTracks.Where(track =>
            (!_onlyFavorites || track.IsFavorite) &&
            (string.IsNullOrWhiteSpace(query) ||
                track.DisplayTitle.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                track.Artist.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                track.Album.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                track.Genre.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                track.FilePath.Contains(query, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrEmpty(artist) || track.Artist == artist) &&
            (string.IsNullOrEmpty(album) || track.Album == album) &&
            (string.IsNullOrEmpty(genre) || track.Genre == genre))
            .ToList();

        _currentTracks = tracks;

        Dispatcher.UIThread.Post(() =>
        {
            ListTracks.ItemsSource = tracks;
            TxtTrackCount.Text = _onlyFavorites
                ? $"{tracks.Count} favorita{(tracks.Count == 1 ? "" : "s")} ({_allLibraryTracks.Count} total)"
                : $"{tracks.Count} canción{(tracks.Count == 1 ? "" : "es")}";
            TxtDbInfo.Text = $"SQLite DB: {System.IO.Path.GetFileName(_libraryService.Database.DatabasePath)} ({_allLibraryTracks.Count} indexadas)";
        });
    }

    private void PopulateFilters()
    {
        SetFilterItems(CmbArtist, _allLibraryTracks.Select(track => track.Artist));
        SetFilterItems(CmbAlbum, _allLibraryTracks.Select(track => track.Album));
        SetFilterItems(CmbGenre, _allLibraryTracks.Select(track => track.Genre));
    }

    private static void SetFilterItems(ComboBox comboBox, IEnumerable<string> values)
    {
        comboBox.ItemsSource = values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private void OnScanStarted()
    {
        Dispatcher.UIThread.Post(() =>
        {
            PanelScanning.IsVisible = true;
            ProgressScan.IsIndeterminate = true;
            TxtScanStatus.Text = "Buscando archivos...";
        });
    }

    private void OnProgressChanged(int current, int total)
    {
        Dispatcher.UIThread.Post(() =>
        {
            PanelScanning.IsVisible = true;
            ProgressScan.IsIndeterminate = false;
            ProgressScan.Maximum = total > 0 ? total : 100;
            ProgressScan.Value = current;
            TxtScanStatus.Text = $"Indexando {current} de {total}...";
        });
    }

    private void OnScanCompleted(int totalIndexed)
    {
        Dispatcher.UIThread.Post(() =>
        {
            PanelScanning.IsVisible = false;
            TxtScanStatus.Text = "Completado";
            _ = LoadTracksAsync();
        });
    }

    private async void TxtSearch_TextChanged(object? sender, TextChangedEventArgs e)
    {
        ApplyFilters();
        await Task.CompletedTask;
    }

    private void Filter_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        ApplyFilters();
    }

    private void BtnFilterFavorites_IsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        _onlyFavorites = BtnFilterFavorites.IsChecked == true;
        ApplyFilters();
    }

    private void FavButton_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TrackModel track)
        {
            track.IsFavorite = !track.IsFavorite;
            string key = track.PersistentId;
            if (track.IsFavorite)
            {
                _libraryService.Preferences.Settings.Favorites.Add(key);
            }
            else
            {
                _libraryService.Preferences.Settings.Favorites.Remove(key);
                _libraryService.Preferences.Settings.Favorites.Remove(track.FilePath);
            }
            _libraryService.Preferences.Save();

            if (_onlyFavorites && !track.IsFavorite)
            {
                ApplyFilters();
            }
        }
    }

    private void BtnClearFilters_Click(object? sender, RoutedEventArgs e)
    {
        TxtSearch.Clear();
        CmbArtist.SelectedItem = null;
        CmbAlbum.SelectedItem = null;
        CmbGenre.SelectedItem = null;
        BtnFilterFavorites.IsChecked = false;
        _onlyFavorites = false;
        ApplyFilters();
    }

    private void BtnToggleFolders_Click(object? sender, RoutedEventArgs e)
    {
        PanelFolders.IsVisible = !PanelFolders.IsVisible;
        if (PanelFolders.IsVisible)
        {
            RefreshFoldersList();
        }
    }

    private async void BtnAddFolder_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Seleccionar carpeta para la biblioteca musical",
            AllowMultiple = false
        });

        if (folders.Count > 0)
        {
            string selectedPath = folders[0].Path.LocalPath;
            await _libraryService.AddFolderAsync(selectedPath);
            RefreshFoldersList();
        }
    }

    private async void BtnRemoveFolder_Click(object? sender, RoutedEventArgs e)
    {
        if (ListFolders.SelectedItem is string selectedFolder)
        {
            await _libraryService.RemoveFolderAsync(selectedFolder);
            RefreshFoldersList();
            await LoadTracksAsync();
        }
    }

    private async void BtnSync_Click(object? sender, RoutedEventArgs e)
    {
        await _libraryService.ScanLibraryAsync(forceRescan: false);
    }

    private void BtnPlayAll_Click(object? sender, RoutedEventArgs e)
    {
        if (_loadTracksAction == null)
        {
            TxtTrackCount.Text = "Esta biblioteca se abrió en modo de vista. Abre desde la ventana principal para reproducir.";
            return;
        }

        if (_currentTracks.Count > 0)
        {
            _loadTracksAction.Invoke(_currentTracks.ToList(), false);
            Close();
        }
    }

    private void BtnQueueAll_Click(object? sender, RoutedEventArgs e)
    {
        if (_loadTracksAction == null)
        {
            TxtTrackCount.Text = "Esta biblioteca se abrió en modo de vista. Abre desde la ventana principal para añadir a la lista.";
            return;
        }

        if (_currentTracks.Count > 0)
        {
            _loadTracksAction.Invoke(_currentTracks.ToList(), true);
            Close();
        }
    }

    private void ListTracks_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (_loadTracksAction == null)
        {
            TxtTrackCount.Text = "No hay reproductor asociado. Abre la biblioteca desde la ventana principal.";
            return;
        }

        if (ListTracks.SelectedItem is TrackModel selectedTrack)
        {
            // Play this track and queue rest
            int index = _currentTracks.IndexOf(selectedTrack);
            var queue = _currentTracks.Skip(index).Concat(_currentTracks.Take(index)).ToList();
            _loadTracksAction.Invoke(queue, false);
            Close();
        }
    }

    private void BtnCerrar_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        _libraryService.ScanStarted -= OnScanStarted;
        _libraryService.ProgressChanged -= OnProgressChanged;
        _libraryService.ScanCompleted -= OnScanCompleted;
        base.OnClosed(e);
    }
}
