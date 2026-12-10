using System.IO;
using Synopio.Core;
using Synopio.Engine.Documents;
using Synopio.Engine.Projects;
using Synopio.Engine.Text;
using Synopio.Localization;

namespace Synopio.ViewModels;

public sealed class DocumentSlotViewModel : ObservableObject
{
    // Fields
    private string? _filePath;
    private SourceDocument? _source;
    private SourceDocument? _textSource;
    private string _text = string.Empty;
    private bool _isEdited;
    private bool _hasEditsSinceProject;
    private bool _isApplyingText;
    private int? _firstPage;
    private int? _lastPage;
    private bool _removeHeadersAndFooters = true;
    private bool _repairLigatures = true;
    private int _preparationVersion;
    private int _busyCount;

    // Constructor
    public DocumentSlotViewModel(string headingKey)
    {
        HeadingKey = headingKey;
    }

    // Properties
    public string HeadingKey { get; }

    public string Heading => Localizer.Instance[HeadingKey];

    public DocumentSlotViewModel? Partner { get; set; }

    public string? FilePath
    {
        get => _filePath;
        private set
        {
            if (SetProperty(ref _filePath, value))
            {
                OnPropertyChanged(nameof(FileName));
                OnPropertyChanged(nameof(HasDocument));
            }
        }
    }

    public string FileName => FilePath == null ? Localizer.Instance["document.none"] : Path.GetFileName(FilePath);

    public bool HasDocument => FilePath != null;

    public SourceDocument? Source
    {
        get => _source;
        private set
        {
            if (SetProperty(ref _source, value))
            {
                OnPropertyChanged(nameof(PageInfo));
            }
        }
    }

    public string PageInfo => Source == null ? string.Empty : Localizer.Instance.Format("document.pageCount", Source.PageCount);

    public string Text
    {
        get => _text;
        set
        {
            if (SetProperty(ref _text, value) && !_isApplyingText)
            {
                IsEdited = true;
                _hasEditsSinceProject = true;
                if (_textSource == Source)
                {
                    // A running preparation of the same document would overwrite this edit without asking.
                    _preparationVersion++;
                }
            }
        }
    }

    public bool IsEdited
    {
        get => _isEdited;
        private set => SetProperty(ref _isEdited, value);
    }

    public bool HasUnsavedEdits => IsEdited && HasDocument && _hasEditsSinceProject;

    public bool IsBusy => _busyCount > 0;

    public int? FirstPage
    {
        get => _firstPage;
        set
        {
            if (SetProperty(ref _firstPage, value))
            {
                PreparationSettingChanged();
            }
        }
    }

    public int? LastPage
    {
        get => _lastPage;
        set
        {
            if (SetProperty(ref _lastPage, value))
            {
                PreparationSettingChanged();
            }
        }
    }

    public bool RemoveHeadersAndFooters
    {
        get => _removeHeadersAndFooters;
        set
        {
            if (SetProperty(ref _removeHeadersAndFooters, value))
            {
                PreparationSettingChanged();
            }
        }
    }

    public bool RepairLigatures
    {
        get => _repairLigatures;
        set
        {
            if (SetProperty(ref _repairLigatures, value))
            {
                PreparationSettingChanged();
            }
        }
    }

    // Methods
    public void BeginBusy()
    {
        // Loading, reading and overlapping preparations each hold the slot; it is ready only when the last of them ends.
        if (_busyCount++ == 0)
        {
            OnPropertyChanged(nameof(IsBusy));
        }
    }

    public void EndBusy()
    {
        if (--_busyCount == 0)
        {
            OnPropertyChanged(nameof(IsBusy));
        }
    }

    public async Task LoadAsync(string path)
    {
        BeginBusy();
        try
        {
            var source = await Task.Run(() => DocumentLoader.Load(path));
            FilePath = path;
            Source = source;
            _firstPage = null;
            _lastPage = null;
            OnPropertyChanged(nameof(FirstPage));
            OnPropertyChanged(nameof(LastPage));
            await RegenerateTextAsync();
        }
        finally
        {
            EndBusy();
        }
    }

    public async Task<SourceDocument> ReadAsync(string path)
    {
        BeginBusy();
        try
        {
            return await Task.Run(() => DocumentLoader.Load(path));
        }
        finally
        {
            EndBusy();
        }
    }

    public void ApplyProject(ProjectDocument document, SourceDocument source)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(source);

        _preparationVersion++;
        FilePath = document.Path;
        Source = source;
        _firstPage = document.FirstPage;
        _lastPage = document.LastPage;
        _removeHeadersAndFooters = document.RemoveHeadersAndFooters;
        _repairLigatures = document.RepairLigatures;
        OnPropertyChanged(nameof(FirstPage));
        OnPropertyChanged(nameof(LastPage));
        OnPropertyChanged(nameof(RemoveHeadersAndFooters));
        OnPropertyChanged(nameof(RepairLigatures));

        if (document.EditedText != null)
        {
            Text = document.EditedText;
            _textSource = source;
        }

        IsEdited = document.EditedText != null;
        _hasEditsSinceProject = false;
    }

    public void MarkEditsSaved() => _hasEditsSinceProject = false;

    public void Clear()
    {
        _preparationVersion++;
        FilePath = null;
        Source = null;
        _textSource = null;
        _firstPage = null;
        _lastPage = null;
        OnPropertyChanged(nameof(FirstPage));
        OnPropertyChanged(nameof(LastPage));

        _isApplyingText = true;
        Text = string.Empty;
        _isApplyingText = false;
        IsEdited = false;
    }

    public ProjectDocument? ToProjectDocument() =>
        FilePath == null || Source == null
            ? null
            : new ProjectDocument
            {
                Path = FilePath,
                Sha256 = Source.Sha256,
                FirstPage = FirstPage,
                LastPage = LastPage,
                RemoveHeadersAndFooters = RemoveHeadersAndFooters,
                RepairLigatures = RepairLigatures,
                EditedText = IsEdited ? Text : null,
            };

    public IReadOnlyList<Paragraph> GetParagraphs() => PreparedText.Parse(Text);

    public async Task RegenerateTextAsync()
    {
        if (Source is not { } source)
        {
            return;
        }

        var version = ++_preparationVersion;
        var options = new PreparationOptions
        {
            FirstPage = FirstPage,
            LastPage = LastPage,
            RemoveHeadersAndFooters = RemoveHeadersAndFooters,
            RepairLigatures = RepairLigatures,
        };
        var reference = Partner?.Source;

        BeginBusy();
        try
        {
            var text = await Task.Run(() => PreparedText.Format(TextPreparer.Prepare(source, options, reference)));
            if (version != _preparationVersion)
            {
                return;
            }

            _isApplyingText = true;
            Text = text;
            _isApplyingText = false;
            IsEdited = false;
            _textSource = source;
        }
        finally
        {
            EndBusy();
        }
    }

    public void RefreshLocalizedProperties()
    {
        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(PageInfo));
    }

    private async void PreparationSettingChanged()
    {
        if (!IsEdited)
        {
            await RegenerateTextAsync();
        }
    }
}
