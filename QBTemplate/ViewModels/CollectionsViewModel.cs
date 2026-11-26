using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using QBTemplate.Behaviors;
using QBTemplate.Contracts.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIPage<Collections>(CacheMode = PageCacheMode.Enabled)]
public partial class CollectionsViewModel : ViewModelBase
{
    #region Local Class

    public partial class SampleItem : ObservableObject
    {
        public int Id { get; init; }

        public string Category { get; init; } = string.Empty;

        [ObservableProperty]
        private string name = string.Empty;

        [ObservableProperty]
        private bool isActive;
    }

    #endregion

    #region Fields

    private static readonly string[] Categories = { "Group A", "Group B", "Group C" };

    private int _nextId = 1;

    [ObservableProperty]
    private string filterText = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private SampleItem selectedItem;

    [ObservableProperty]
    private SampleItem selectedListItem;

    [ObservableProperty]
    private GroupExpandRequest groupExpandRequest;

    [ObservableProperty]
    private bool isEditing;

    [ObservableProperty]
    private bool isSorted;

    #endregion

    #region Properties

    public ObservableCollection<SampleItem> Items { get; } = new();

    public ObservableCollection<SampleItem> SelectedItems { get; } = new();

    public DataGridCollectionView ItemsView { get; }

    #endregion

    #region ctor

    public CollectionsViewModel()
    {
        SelectedItems.CollectionChanged += OnSelectedItemsChanged;

        foreach (var category in Categories)
        {
            for (var i = 1; i <= 4; i++)
            {
                AddItem(category, $"Item {_nextId}");
            }
        }

        ItemsView = new DataGridCollectionView(Items);
        ItemsView.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(SampleItem.Category)));
    }

    #endregion

    #region Methods

    #region Property Change Handler

    partial void OnFilterTextChanged(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            ItemsView.Filter = null;
        }
        else if (ItemsView.Filter == null)
        {
            ItemsView.Filter = FilterItem;
        }
        else
        {
            ItemsView.Refresh();
        }
    }

    #endregion

    #region EventHandler

    private void OnSelectedItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        DeleteCommand.NotifyCanExecuteChanged();
    }

    #endregion

    #region Command

    [RelayCommand]
    private void Add()
    {
        var category = SelectedItem?.Category ?? SelectedItems.FirstOrDefault()?.Category ?? Categories[0];
        AddItem(category, $"Item {_nextId}");
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void Delete()
    {
        var targets = SelectedItems.Count > 0
            ? SelectedItems.ToArray()
            : (SelectedItem != null ? new[] { SelectedItem } : Array.Empty<SampleItem>());
        if (targets.Length == 0)
        {
            return;
        }

        foreach (var item in targets)
        {
            Items.Remove(item);
        }
    }

    private bool CanDelete()
    {
        return SelectedItems.Count > 0 || SelectedItem != null;
    }

    [RelayCommand]
    private void ExpandAll()
    {
        GroupExpandRequest = new GroupExpandRequest(true);
    }

    [RelayCommand]
    private void ShrinkAll()
    {
        GroupExpandRequest = new GroupExpandRequest(false);
    }

    #endregion

    #region General

    private void AddItem(string category, string name)
    {
        Items.Add(new SampleItem
        {
            Id = _nextId++,
            Category = category,
            Name = name,
            IsActive = true
        });
    }

    private bool FilterItem(object obj)
    {
        if (string.IsNullOrEmpty(FilterText))
        {
            return true;
        }

        return obj is SampleItem item
            && item.Name.Contains(FilterText, StringComparison.OrdinalIgnoreCase);
    }

    #endregion

    #endregion
}
