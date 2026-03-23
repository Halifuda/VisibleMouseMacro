using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Win32;
using VisibleMouseMacro.Core.Models;
using VisibleMouseMacro.Core.Services;

namespace VisibleMouseMacro.App.ViewModels;

public sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly IInputHookService _inputHookService;
    private readonly IOverlayService _overlayService;
    private readonly IMacroRecorder _macroRecorder;
    private readonly IMacroRepository _macroRepository;
    private readonly IMacroPlayer _macroPlayer;
    private readonly IHotkeyService _hotkeyService;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private MouseMacro? _lastRecordedMacro;
    private MouseMacro? _selectedSavedMacro;
    private MouseEventItem? _selectedEditingEvent;

    private bool _isRecording;
    private bool _isEditorMode;
    private bool _showAnimation = true;
    private bool _isPlaying;

    private int _repeatCount = 1;

    private CancellationTokenSource? _playbackCts;
    private Guid? _playingMacroId;

    private string _hotkeyGestureInput = "Ctrl+Alt+1";
    private PlayMode _selectedHotkeyMode = PlayMode.Once;

    public MainViewModel(
        IInputHookService inputHookService,
        IOverlayService overlayService,
        IMacroRecorder macroRecorder,
        IMacroRepository macroRepository,
        IMacroPlayer macroPlayer,
        IHotkeyService hotkeyService)
    {
        _inputHookService = inputHookService;
        _overlayService = overlayService;
        _macroRecorder = macroRecorder;
        _macroRepository = macroRepository;
        _macroPlayer = macroPlayer;
        _hotkeyService = hotkeyService;

        CurrentRecordedEvents = new ObservableCollection<MouseEventItem>();
        EditingEvents = new ObservableCollection<MouseEventItem>();
        SavedMacros = new ObservableCollection<MouseMacro>();
        PlayModes = new[] { PlayMode.Once, PlayMode.Loop };

        StartRecordingCommand = new RelayCommand(StartRecording, () => !IsRecording);
        StopAndKeepCommand = new RelayCommand(StopAndKeep, () => IsRecording);
        StopAndDiscardCommand = new RelayCommand(StopAndDiscard, () => IsRecording);
        SaveLastMacroCommand = new RelayCommand(SaveLastMacro, () => _lastRecordedMacro is not null);

        EnterEditorModeCommand = new RelayCommand(EnterEditorMode);
        ExitEditorModeCommand = new RelayCommand(ExitEditorMode);
        AddEditingEventCommand = new RelayCommand(AddEditingEvent, () => IsEditorMode);
        DeleteSelectedEditingEventCommand = new RelayCommand(DeleteSelectedEditingEvent, () => IsEditorMode && SelectedEditingEvent is not null);
        RepeatSelectedEventCommand = new RelayCommand(RepeatSelectedEvent, () => IsEditorMode && SelectedEditingEvent is not null && RepeatCount > 1);
        ApplyEditingChangesCommand = new RelayCommand(ApplyEditingChanges, () => IsEditorMode);

        LoadSavedMacrosCommand = new RelayCommand(LoadSavedMacros);
        ImportMacroCommand = new RelayCommand(ImportMacro);
        ExportSelectedMacroCommand = new RelayCommand(ExportSelectedMacro, () => SelectedSavedMacro is not null);
        SaveSelectedMacroCommand = new RelayCommand(SaveSelectedMacro, () => SelectedSavedMacro is not null);
        DeleteSelectedMacroCommand = new RelayCommand(DeleteSelectedMacro, () => SelectedSavedMacro is not null);
        RegisterSelectedHotkeyCommand = new RelayCommand(RegisterSelectedHotkey, () => SelectedSavedMacro is not null);
        UnregisterSelectedHotkeyCommand = new RelayCommand(UnregisterSelectedHotkey, () => SelectedSavedMacro is not null);
        PlaySelectedOnceCommand = new RelayCommand(() => PlaySelectedMacro(PlayMode.Once), () => SelectedSavedMacro is not null && !IsPlaying);
        PlaySelectedLoopCommand = new RelayCommand(() => PlaySelectedMacro(PlayMode.Loop), () => SelectedSavedMacro is not null);
        StopPlaybackCommand = new RelayCommand(StopPlayback, () => IsPlaying);

        _inputHookService.MouseClicked += OnMouseClicked;
        _inputHookService.RKeyStateChanged += OnRKeyStateChanged;
        _inputHookService.EmergencyStopRequested += OnEmergencyStopRequested;
        _hotkeyService.HotkeyTriggered += OnHotkeyTriggered;
        _macroPlayer.EventPlayed += OnPlaybackEventPlayed;

        _overlayService.SetAnimationEnabled(true);
        StatusText = "Ready";
    }

    public ObservableCollection<MouseEventItem> CurrentRecordedEvents { get; }

    public ObservableCollection<MouseEventItem> EditingEvents { get; }

    public ObservableCollection<MouseMacro> SavedMacros { get; }

    public IReadOnlyList<PlayMode> PlayModes { get; }

    public RelayCommand StartRecordingCommand { get; }

    public RelayCommand StopAndKeepCommand { get; }

    public RelayCommand StopAndDiscardCommand { get; }

    public RelayCommand SaveLastMacroCommand { get; }

    public RelayCommand EnterEditorModeCommand { get; }

    public RelayCommand ExitEditorModeCommand { get; }

    public RelayCommand AddEditingEventCommand { get; }

    public RelayCommand DeleteSelectedEditingEventCommand { get; }

    public RelayCommand RepeatSelectedEventCommand { get; }

    public RelayCommand ApplyEditingChangesCommand { get; }

    public RelayCommand LoadSavedMacrosCommand { get; }

    public RelayCommand ImportMacroCommand { get; }

    public RelayCommand ExportSelectedMacroCommand { get; }

    public RelayCommand SaveSelectedMacroCommand { get; }

    public RelayCommand DeleteSelectedMacroCommand { get; }

    public RelayCommand RegisterSelectedHotkeyCommand { get; }

    public RelayCommand UnregisterSelectedHotkeyCommand { get; }

    public RelayCommand PlaySelectedOnceCommand { get; }

    public RelayCommand PlaySelectedLoopCommand { get; }

    public RelayCommand StopPlaybackCommand { get; }

    public bool IsRecording
    {
        get => _isRecording;
        private set
        {
            if (_isRecording == value)
            {
                return;
            }

            _isRecording = value;
            OnPropertyChanged();
            StartRecordingCommand.RaiseCanExecuteChanged();
            StopAndKeepCommand.RaiseCanExecuteChanged();
            StopAndDiscardCommand.RaiseCanExecuteChanged();
        }
    }

    public bool IsEditorMode
    {
        get => _isEditorMode;
        private set
        {
            if (_isEditorMode == value)
            {
                return;
            }

            _isEditorMode = value;
            OnPropertyChanged();
            AddEditingEventCommand.RaiseCanExecuteChanged();
            DeleteSelectedEditingEventCommand.RaiseCanExecuteChanged();
            RepeatSelectedEventCommand.RaiseCanExecuteChanged();
            ApplyEditingChangesCommand.RaiseCanExecuteChanged();
        }
    }

    public bool IsPlaying
    {
        get => _isPlaying;
        private set
        {
            if (_isPlaying == value)
            {
                return;
            }

            _isPlaying = value;
            OnPropertyChanged();
            PlaySelectedOnceCommand.RaiseCanExecuteChanged();
            PlaySelectedLoopCommand.RaiseCanExecuteChanged();
            StopPlaybackCommand.RaiseCanExecuteChanged();
        }
    }

    public MouseEventItem? SelectedEditingEvent
    {
        get => _selectedEditingEvent;
        set
        {
            if (_selectedEditingEvent == value)
            {
                return;
            }

            _selectedEditingEvent = value;
            OnPropertyChanged();
            DeleteSelectedEditingEventCommand.RaiseCanExecuteChanged();
            RepeatSelectedEventCommand.RaiseCanExecuteChanged();
        }
    }

    public MouseMacro? SelectedSavedMacro
    {
        get => _selectedSavedMacro;
        set
        {
            if (_selectedSavedMacro == value)
            {
                return;
            }

            _selectedSavedMacro = value;
            OnPropertyChanged();

            if (_selectedSavedMacro is not null)
            {
                HotkeyGestureInput = _selectedSavedMacro.HotkeyGesture ?? HotkeyGestureInput;
                SelectedHotkeyMode = _selectedSavedMacro.DefaultPlayMode;
                ReplaceEditingEvents(_selectedSavedMacro.Events);
                if (IsEditorMode)
                {
                    _overlayService.ShowRedMarkers(EditingEvents);
                }
                else
                {
                    _overlayService.ClearAllMarkers();
                }
            }

            ExportSelectedMacroCommand.RaiseCanExecuteChanged();
            SaveSelectedMacroCommand.RaiseCanExecuteChanged();
            DeleteSelectedMacroCommand.RaiseCanExecuteChanged();
            RegisterSelectedHotkeyCommand.RaiseCanExecuteChanged();
            UnregisterSelectedHotkeyCommand.RaiseCanExecuteChanged();
            PlaySelectedOnceCommand.RaiseCanExecuteChanged();
            PlaySelectedLoopCommand.RaiseCanExecuteChanged();
        }
    }

    public int RepeatCount
    {
        get => _repeatCount;
        set
        {
            var sanitized = value < 1 ? 1 : value;
            if (_repeatCount == sanitized)
            {
                return;
            }

            _repeatCount = sanitized;
            OnPropertyChanged();
            RepeatSelectedEventCommand.RaiseCanExecuteChanged();
        }
    }

    public bool ShowAnimation
    {
        get => _showAnimation;
        set
        {
            if (_showAnimation == value)
            {
                return;
            }

            _showAnimation = value;
            OnPropertyChanged();
        }
    }

    public string HotkeyGestureInput
    {
        get => _hotkeyGestureInput;
        set
        {
            if (_hotkeyGestureInput == value)
            {
                return;
            }

            _hotkeyGestureInput = value;
            OnPropertyChanged();
        }
    }

    public PlayMode SelectedHotkeyMode
    {
        get => _selectedHotkeyMode;
        set
        {
            if (_selectedHotkeyMode == value)
            {
                return;
            }

            _selectedHotkeyMode = value;
            OnPropertyChanged();
        }
    }

    private string _statusText = string.Empty;

    public string StatusText
    {
        get => _statusText;
        private set
        {
            if (_statusText == value)
            {
                return;
            }

            _statusText = value;
            OnPropertyChanged();
        }
    }

    public async Task InitializeAsync()
    {
        await LoadSavedMacrosAsync();
    }

    public void StartHooks()
    {
        _inputHookService.Start();
    }

    public void StopHooks()
    {
        _inputHookService.Stop();
    }

    public async Task CleanupAsync()
    {
        StopPlayback();
        await _macroRepository.DeleteUnsavedAsync();
    }

    private void StartRecording()
    {
        _macroRecorder.StartRecording();
        IsRecording = true;
        IsEditorMode = false;

        CurrentRecordedEvents.Clear();
        _overlayService.ClearAllMarkers();
        StatusText = "Recording started. Hold R + click to add red macro events. Press Esc for emergency stop.";
    }

    private void StopAndKeep()
    {
        var macro = _macroRecorder.StopRecording(keepResult: true);
        IsRecording = false;

        CurrentRecordedEvents.Clear();
        _overlayService.ClearAllMarkers();

        if (macro.Events.Count == 0)
        {
            _lastRecordedMacro = null;
            SaveLastMacroCommand.RaiseCanExecuteChanged();
            StatusText = "Recording stopped. No red events captured.";
            return;
        }

        _lastRecordedMacro = macro;
        SaveLastMacroCommand.RaiseCanExecuteChanged();

        ReplaceEditingEvents(macro.Events);
        StatusText = $"Recording stopped. Captured {macro.Events.Count} events. You can save or edit now.";
    }

    private void StopAndDiscard()
    {
        _macroRecorder.StopRecording(keepResult: false);
        IsRecording = false;

        CurrentRecordedEvents.Clear();
        _overlayService.ClearAllMarkers();
        StatusText = "Recording discarded.";
    }

    private async void SaveLastMacro()
    {
        if (_lastRecordedMacro is null)
        {
            return;
        }

        Reindex(EditingEvents);
        _lastRecordedMacro.Events = EditingEvents.Select(x => x.Clone()).ToList();
        await _macroRepository.SaveAsync(_lastRecordedMacro);

        StatusText = $"Saved macro: {_lastRecordedMacro.Name}";
        await LoadSavedMacrosAsync(_lastRecordedMacro.Id);
    }

    private void EnterEditorMode()
    {
        IsEditorMode = true;
        IsRecording = false;

                if (IsEditorMode)
                {
                    _overlayService.ShowRedMarkers(EditingEvents);
                }
                else
                {
                    _overlayService.ClearAllMarkers();
                }
        StatusText = "Editor mode enabled. Modify list and apply/save changes.";
    }

    private void ExitEditorMode()
    {
        IsEditorMode = false;
        _overlayService.ClearAllMarkers();
        StatusText = "Editor mode disabled.";
    }

    private void AddEditingEvent()
    {
        var nextOrder = EditingEvents.Count + 1;
        EditingEvents.Add(new MouseEventItem
        {
            Order = nextOrder,
            X = 0,
            Y = 0,
            DelayAfterMs = 200
        });

                if (IsEditorMode)
                {
                    _overlayService.ShowRedMarkers(EditingEvents);
                }
                else
                {
                    _overlayService.ClearAllMarkers();
                }
        StatusText = $"Added event #{nextOrder}.";
    }

    private void DeleteSelectedEditingEvent()
    {
        if (SelectedEditingEvent is null)
        {
            return;
        }

        EditingEvents.Remove(SelectedEditingEvent);
        Reindex(EditingEvents);
                if (IsEditorMode)
                {
                    _overlayService.ShowRedMarkers(EditingEvents);
                }
                else
                {
                    _overlayService.ClearAllMarkers();
                }

        StatusText = "Selected event deleted.";
    }

    private void RepeatSelectedEvent()
    {
        if (SelectedEditingEvent is null)
        {
            return;
        }

        var index = EditingEvents.IndexOf(SelectedEditingEvent);
        if (index < 0)
        {
            return;
        }

        for (var i = 1; i < RepeatCount; i++)
        {
            EditingEvents.Insert(index + i, SelectedEditingEvent.Clone());
        }

        Reindex(EditingEvents);
                if (IsEditorMode)
                {
                    _overlayService.ShowRedMarkers(EditingEvents);
                }
                else
                {
                    _overlayService.ClearAllMarkers();
                }

        StatusText = $"Repeated selected event {RepeatCount} times.";
    }

    private void ApplyEditingChanges()
    {
        Reindex(EditingEvents);
                if (IsEditorMode)
                {
                    _overlayService.ShowRedMarkers(EditingEvents);
                }
                else
                {
                    _overlayService.ClearAllMarkers();
                }

        if (_lastRecordedMacro is not null)
        {
            _lastRecordedMacro.Events = EditingEvents.Select(x => x.Clone()).ToList();
        }

        if (SelectedSavedMacro is not null)
        {
            SelectedSavedMacro.Events = EditingEvents.Select(x => x.Clone()).ToList();
        }

        StatusText = "Editing changes applied.";
    }

    private async void LoadSavedMacros()
    {
        await LoadSavedMacrosAsync();
    }

    private async void ImportMacro()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Macro JSON (*.json)|*.json|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            await using var stream = File.OpenRead(dialog.FileName);
            var imported = await JsonSerializer.DeserializeAsync<MouseMacro>(stream, _jsonOptions);
            if (imported is null)
            {
                StatusText = "Import failed: file is empty or invalid.";
                return;
            }

            imported.Id = Guid.NewGuid();
            imported.IsSaved = false;
            imported.Name = string.IsNullOrWhiteSpace(imported.Name)
                ? $"Imported {DateTime.Now:yyyy-MM-dd HH:mm:ss}"
                : $"{imported.Name} (Imported)";

            Reindex(imported.Events);
            await _macroRepository.SaveAsync(imported);

            StatusText = $"Imported macro: {imported.Name}";
            await LoadSavedMacrosAsync(imported.Id);
        }
        catch (Exception ex)
        {
            StatusText = $"Import failed: {ex.Message}";
        }
    }

    private async void ExportSelectedMacro()
    {
        if (SelectedSavedMacro is null)
        {
            return;
        }

        var defaultName = SanitizeFileName(SelectedSavedMacro.Name);
        var dialog = new SaveFileDialog
        {
            Filter = "Macro JSON (*.json)|*.json",
            FileName = string.IsNullOrWhiteSpace(defaultName) ? "macro" : defaultName,
            AddExtension = true,
            DefaultExt = ".json",
            OverwritePrompt = true
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            ApplyEditingChanges();

            var copy = new MouseMacro
            {
                Id = SelectedSavedMacro.Id,
                Name = SelectedSavedMacro.Name,
                DefaultIntervalMs = SelectedSavedMacro.DefaultIntervalMs,
                DefaultPlayMode = SelectedSavedMacro.DefaultPlayMode,
                HotkeyGesture = SelectedSavedMacro.HotkeyGesture,
                IsSaved = true,
                Events = SelectedSavedMacro.Events.Select(x => x.Clone()).ToList()
            };

            await using var stream = File.Create(dialog.FileName);
            await JsonSerializer.SerializeAsync(stream, copy, _jsonOptions);

            StatusText = $"Exported macro to {dialog.FileName}";
        }
        catch (Exception ex)
        {
            StatusText = $"Export failed: {ex.Message}";
        }
    }

    private static string SanitizeFileName(string name)
    {
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '_');
        }

        return name;
    }

    private async void SaveSelectedMacro()
    {
        if (SelectedSavedMacro is null)
        {
            return;
        }

        ApplyEditingChanges();
        SelectedSavedMacro.HotkeyGesture = HotkeyGestureInput;
        SelectedSavedMacro.DefaultPlayMode = SelectedHotkeyMode;

        await _macroRepository.SaveAsync(SelectedSavedMacro);
        StatusText = $"Saved selected macro: {SelectedSavedMacro.Name}";
        await LoadSavedMacrosAsync(SelectedSavedMacro.Id);
    }

    private async void DeleteSelectedMacro()
    {
        if (SelectedSavedMacro is null)
        {
            return;
        }

        var deleting = SelectedSavedMacro;
        StopPlayback();
        _hotkeyService.Unregister(deleting.Id);
        await _macroRepository.DeleteAsync(deleting.Id);

        if (_lastRecordedMacro?.Id == deleting.Id)
        {
            _lastRecordedMacro = null;
            SaveLastMacroCommand.RaiseCanExecuteChanged();
        }

        StatusText = $"Deleted macro: {deleting.Name}";
        await LoadSavedMacrosAsync();
    }

    private void RegisterSelectedHotkey()
    {
        if (SelectedSavedMacro is null)
        {
            return;
        }

        try
        {
            _hotkeyService.Register(SelectedSavedMacro.Id, HotkeyGestureInput, SelectedHotkeyMode);
            SelectedSavedMacro.HotkeyGesture = HotkeyGestureInput;
            SelectedSavedMacro.DefaultPlayMode = SelectedHotkeyMode;
            _ = _macroRepository.SaveAsync(SelectedSavedMacro);
            StatusText = $"Registered hotkey {HotkeyGestureInput} for {SelectedSavedMacro.Name}.";
        }
        catch (Exception ex)
        {
            StatusText = $"Hotkey register failed: {ex.Message}";
        }
    }

    private void UnregisterSelectedHotkey()
    {
        if (SelectedSavedMacro is null)
        {
            return;
        }

        _hotkeyService.Unregister(SelectedSavedMacro.Id);
        SelectedSavedMacro.HotkeyGesture = null;
        _ = _macroRepository.SaveAsync(SelectedSavedMacro);
        StatusText = $"Unregistered hotkey for {SelectedSavedMacro.Name}.";
    }

    private void PlaySelectedMacro(PlayMode mode)
    {
        if (SelectedSavedMacro is null)
        {
            return;
        }

        _ = PlayMacroAsync(SelectedSavedMacro, mode);
    }

    private async Task PlayMacroAsync(MouseMacro macro, PlayMode mode)
    {
        if (mode == PlayMode.Loop && IsPlaying && _playingMacroId == macro.Id)
        {
            StopPlayback();
            StatusText = "Loop playback stopped by toggle.";
            return;
        }

        if (IsPlaying)
        {
            StatusText = "A macro is already playing. Stop it first.";
            return;
        }

        _playbackCts = new CancellationTokenSource();
        _playingMacroId = macro.Id;
        IsPlaying = true;
        StatusText = $"Playing {macro.Name} ({mode}). Press Esc for emergency stop.";

        try
        {
            await _macroPlayer.PlayAsync(macro, mode, _playbackCts.Token);
            StatusText = mode == PlayMode.Once ? "Playback finished." : "Loop playback stopped.";
        }
        catch (OperationCanceledException)
        {
            StatusText = "Playback canceled.";
        }
        finally
        {
            _playbackCts?.Dispose();
            _playbackCts = null;
            _playingMacroId = null;
            IsPlaying = false;
        }
    }

    private void StopPlayback()
    {
        _playbackCts?.Cancel();
        _macroPlayer.Stop();
    }


    private void OnPlaybackEventPlayed(MouseEventItem item)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (!IsPlaying || !ShowAnimation)
            {
                return;
            }

            _overlayService.ShowBlueMarker(item.X, item.Y, $"#{item.Order}");
        });
    }
    private void OnEmergencyStopRequested()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (!IsPlaying)
            {
                return;
            }

            StopPlayback();
            StatusText = "Emergency stop triggered by Esc.";
        });
    }

    private async void OnHotkeyTriggered(Guid macroId, PlayMode mode)
    {
        var macro = SavedMacros.FirstOrDefault(x => x.Id == macroId);
        if (macro is null)
        {
            var loaded = await _macroRepository.LoadAllAsync();
            macro = loaded.FirstOrDefault(x => x.Id == macroId);
        }

        if (macro is null)
        {
            StatusText = "Hotkey triggered, but macro was not found.";
            return;
        }

        await PlayMacroAsync(macro, mode);
    }

    private async Task LoadSavedMacrosAsync(Guid? selectId = null)
    {
        var loaded = await _macroRepository.LoadAllAsync();

        SavedMacros.Clear();
        var hotkeyRestored = 0;

        foreach (var macro in loaded)
        {
            SavedMacros.Add(macro);
            if (!string.IsNullOrWhiteSpace(macro.HotkeyGesture))
            {
                try
                {
                    _hotkeyService.Register(macro.Id, macro.HotkeyGesture, macro.DefaultPlayMode);
                    hotkeyRestored++;
                }
                catch
                {
                    // ignore individual restore failures and keep loading
                }
            }
        }

        if (SavedMacros.Count == 0)
        {
            SelectedSavedMacro = null;
            StatusText = "No saved macros found.";
            return;
        }

        if (selectId.HasValue)
        {
            SelectedSavedMacro = SavedMacros.FirstOrDefault(x => x.Id == selectId.Value) ?? SavedMacros[0];
        }
        else
        {
            SelectedSavedMacro ??= SavedMacros[0];
        }

        StatusText = $"Loaded {SavedMacros.Count} saved macros. Restored {hotkeyRestored} hotkeys.";
    }

    private void OnMouseClicked(int x, int y, bool isRPressed)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (!IsRecording && !IsEditorMode)
            {
                return;
            }

            _overlayService.ShowBlueMarker(x, y, $"({x}, {y})");

            if (!isRPressed)
            {
                return;
            }

            if (IsRecording)
            {
                _macroRecorder.HandleClick(x, y, isRPressed: true);
                RefreshRecordedEvents();
                var order = CurrentRecordedEvents.Count;
                _overlayService.ShowRedMarker(x, y, order);
                StatusText = $"Captured event #{order} at ({x}, {y}).";
                return;
            }

            if (IsEditorMode)
            {
                EditingEvents.Add(new MouseEventItem
                {
                    Order = EditingEvents.Count + 1,
                    X = x,
                    Y = y,
                    DelayAfterMs = 200
                });

                if (IsEditorMode)
                {
                    _overlayService.ShowRedMarkers(EditingEvents);
                }
                else
                {
                    _overlayService.ClearAllMarkers();
                }
                StatusText = $"Editor added event #{EditingEvents.Count} from R+click.";
            }
        });
    }

    private void OnRKeyStateChanged(bool isPressed)
    {
        if (!IsRecording && !IsEditorMode)
        {
            return;
        }

        StatusText = isPressed ? "R is pressed. Click to add a red event." : "R released.";
    }

    private void RefreshRecordedEvents()
    {
        CurrentRecordedEvents.Clear();
        foreach (var item in _macroRecorder.CurrentEvents)
        {
            CurrentRecordedEvents.Add(item.Clone());
        }
    }

    private void ReplaceEditingEvents(IEnumerable<MouseEventItem> events)
    {
        EditingEvents.Clear();
        foreach (var item in events)
        {
            EditingEvents.Add(item.Clone());
        }

        Reindex(EditingEvents);
    }

    private static void Reindex(IList<MouseEventItem> events)
    {
        for (var i = 0; i < events.Count; i++)
        {
            events[i].Order = i + 1;
            if (events[i].DelayAfterMs < 0)
            {
                events[i].DelayAfterMs = 0;
            }
        }
    }

    public void Dispose()
    {
        StopPlayback();
        _inputHookService.MouseClicked -= OnMouseClicked;
        _inputHookService.RKeyStateChanged -= OnRKeyStateChanged;
        _inputHookService.EmergencyStopRequested -= OnEmergencyStopRequested;
        _hotkeyService.HotkeyTriggered -= OnHotkeyTriggered;
        _macroPlayer.EventPlayed -= OnPlaybackEventPlayed;

        if (_hotkeyService is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}








