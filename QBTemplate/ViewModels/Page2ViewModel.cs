using System.Collections.ObjectModel;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using QBTemplate.Class;
using QBTemplate.Class.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels
{
    // 一覧コントロールの使い方を示すサンプルページ
    [DIPage<Page2>(CacheMode = PageCacheMode.Enabled)]
    public partial class Page2ViewModel : ViewModelBase
    {
        #region Local Class

        // 一覧に表示するサンプルデータ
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

        // サンプルデータのグループ名
        private static readonly string[] Categories = { "Group A", "Group B", "Group C" };

        // 次に追加する項目のID
        private int _nextId = 1;

        // 名前によるフィルター文字列
        [ObservableProperty]
        private string filterText = string.Empty;

        // 選択中の項目
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        private SampleItem selectedItem;

        // 全グループの展開／折りたたみ要求。DataGridGroupExpandBehaviorへバインドする
        [ObservableProperty]
        private GroupExpandRequest groupExpandRequest;

        #endregion

        #region Properties

        // 元データ
        public ObservableCollection<SampleItem> Items { get; } = new();

        // フィルターとグループ化を適用した表示用ビュー
        public DataGridCollectionView ItemsView { get; }

        #endregion

        #region ctor

        public Page2ViewModel(IDIContainer diContainer)
            : base(diContainer)
        {
            foreach (var category in Categories)
            {
                for (var i = 1; i <= 4; i++)
                {
                    AddItem(category, $"Item {_nextId}");
                }
            }

            ItemsView = new DataGridCollectionView(Items);
            ItemsView.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(SampleItem.Category)));
            ItemsView.Filter = FilterItem;
        }

        #endregion

        #region Methods

        #region Property Change Handler

        partial void OnFilterTextChanged(string value)
        {
            ItemsView.Refresh();
        }

        #endregion

        #region Command

        // 選択中のグループへ項目を追加する。未選択の場合は先頭のグループへ追加する
        [RelayCommand]
        private void Add()
        {
            var category = SelectedItem?.Category ?? Categories[0];
            AddItem(category, $"Item {_nextId}");
        }

        // 選択中の項目を削除する。未選択の場合は実行できない
        [RelayCommand(CanExecute = nameof(CanDelete))]
        private void Delete()
        {
            if (SelectedItem == null)
            {
                return;
            }

            Items.Remove(SelectedItem);
        }

        private bool CanDelete()
        {
            return SelectedItem != null;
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
}
